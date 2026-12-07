using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Lộ trình chăm sóc cá nhân hóa (F22). Chu kỳ chỉ lấy từ bảng BreedCareCycle, không tự đặt chu kỳ.
public class CareService(ApplicationDbContext db)
{
    public const int HorizonDays = 90;               // Chỉ hiện mốc trong 90 ngày tới
    private const string BathSku = "SPA-001";        // Tắm sấy
    private const string GroomingSku = "SPA-006";    // Combo Tắm sấy + Cắt tỉa

    public async Task<CareResultViewModel> BuildAsync(CareForm f, DateOnly today)
    {
        var vm = new CareResultViewModel { Submitted = true, LastDate = f.LastDate ?? today };

        // ---- Kiểm tra dữ liệu nhập ----
        if (string.IsNullOrWhiteSpace(f.Breed)) vm.Errors.Add("Vui lòng nhập giống.");
        if (!TryParseWeight(f.WeightText, out var kg) || kg < 0.1m || kg > 100m)
            vm.Errors.Add("Cân nặng phải từ 0,1 đến 100 kg.");
        if (f.LastDate > today) vm.Errors.Add("Ngày làm đẹp gần nhất không được ở tương lai.");
        if (vm.Errors.Count > 0) return vm;

        // ---- Tìm chu kỳ theo loài + giống (không phân biệt hoa thường, dấu) ----
        var key = Normalize(f.Breed);
        var cycles = await db.BreedCareCycles.Where(c => c.Species == f.Species).ToListAsync();
        vm.Cycle = cycles.FirstOrDefault(c => Normalize(c.Breed) == key);
        if (vm.Cycle == null || vm.Cycle.GroomingCycleDays <= 0) { vm.Cycle = null; return vm; }

        // ---- Lấy dịch vụ và quy tắc phụ thu ----
        var services = await db.Products
            .Where(p => p.IsActive && p.Type == ItemType.DichVu && (p.Sku == BathSku || p.Sku == GroomingSku))
            .ToListAsync();
        var bath = services.FirstOrDefault(s => s.Sku == BathSku);
        var groom = services.FirstOrDefault(s => s.Sku == GroomingSku);
        if (bath == null || groom == null)
        {
            vm.Errors.Add("Chưa có dịch vụ Tắm sấy hoặc Combo Tắm sấy + Cắt tỉa để tính giá.");
            return vm;
        }
        var rules = await db.SurchargeRules.ToListAsync();
        var now = DateTime.Now;

        // ---- Sinh các mốc ----
        var g = vm.Cycle.GroomingCycleDays;
        var b = vm.Cycle.BathCycleDays;
        var end = today.AddDays(HorizonDays);
        var list = new List<(DateOnly Date, bool Grooming, bool Overdue)>();

        // Mốc cắt tỉa đầu tiên = lần gần nhất + chu kỳ; quá hạn thì dời về hôm nay
        var firstCutOriginal = vm.LastDate.AddDays(g);
        var cutOverdue = firstCutOriginal < today;
        var firstCut = cutOverdue ? today : firstCutOriginal;

        var cuts = new List<DateOnly>();
        for (var c = firstCut; c <= end; c = c.AddDays(g)) cuts.Add(c);
        for (var i = 0; i < cuts.Count; i++) list.Add((cuts[i], true, i == 0 && cutOverdue));

        // Mốc tắm nằm giữa hai lần cắt (chỉ khi chu kỳ tắm ngắn hơn chu kỳ cắt)
        if (b > 0 && b < g)
        {
            // Chu kỳ đầu tính từ lần làm gần nhất; cắt đã quá hạn thì bỏ các mốc tắm cũ
            DateOnly? lateBath = null;
            for (var d = vm.LastDate.AddDays(b); d < firstCutOriginal; d = d.AddDays(b))
            {
                if (d > end) break;
                if (d >= today) list.Add((d, false, false));
                else if (!cutOverdue) lateBath = d;   // giữ mốc tắm quá hạn gần nhất
            }
            if (lateBath != null) list.Add((today, false, true));

            // Các chu kỳ sau tính từ từng mốc cắt tỉa
            foreach (var c in cuts)
                for (var d = c.AddDays(b); d < c.AddDays(g) && d <= end; d = d.AddDays(b))
                    list.Add((d, false, false));
        }

        // ---- Tính giá và dựng mốc ----
        foreach (var (date, grooming, overdue) in list.OrderBy(x => x.Date).ThenByDescending(x => x.Grooming))
        {
            var svc = grooming ? groom : bath;
            vm.Milestones.Add(new CareMilestone
            {
                Date = date,
                IsGrooming = grooming,
                Title = grooming ? "Cắt tỉa + tắm" : "Tắm",
                ServiceId = svc.Id,
                ServiceName = svc.Name,
                Price = Price(svc, f.Species, kg, f.Coat, rules, now),
                Overdue = overdue,
                BookUrl = $"/Booking?serviceId={svc.Id}&date={date:yyyy-MM-dd}"
            });
        }

        // ---- Chi phí dự kiến theo tháng ----
        vm.Months = vm.Milestones
            .GroupBy(m => new { m.Date.Year, m.Date.Month })
            .OrderBy(x => x.Key.Year).ThenBy(x => x.Key.Month)
            .Select(x => new CareMonthTotal
            {
                Label = $"Tháng {x.Key.Month}/{x.Key.Year}",
                Count = x.Count(),
                Total = x.Sum(m => m.Price)
            }).ToList();

        return vm;
    }

    // Giá dự kiến, cùng cách tính với trang Báo giá (F07):
    // giá đang áp dụng + phụ thu cân nặng/lông × hệ số dịch vụ + phụ thu theo loài (mèo). Dịch vụ giá cố định không phụ thu.
    private static decimal Price(Product s, PetSpecies species, decimal kg, CoatLength coat,
                                 List<SurchargeRule> rules, DateTime now)
    {
        var price = s.CurrentPrice(now);               // Dùng hàm có sẵn trong Model
        if (s.SurchargeMultiplier <= 0) return price;

        var weightRule = rules.FirstOrDefault(r =>
            r.Species == null && r.Coat == coat
            && kg >= (r.MinKg ?? 0) && (r.MaxKg == null || kg < r.MaxKg));
        var speciesRule = rules.FirstOrDefault(r =>
            r.Species == species && r.MinKg == null && r.MaxKg == null && r.Coat == null);

        return price + (weightRule?.Amount ?? 0) * s.SurchargeMultiplier + (speciesRule?.Amount ?? 0);
    }

    // Đọc "6.5" hoặc "6,5" như nhau
    private static bool TryParseWeight(string text, out decimal kg) =>
        decimal.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out kg);

    // Bỏ dấu, hạ chữ thường, gộp khoảng trắng: "  Poođle " và "poodle" so sánh được với nhau
    private static string Normalize(string s)
    {
        var d = (s ?? "").Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
