using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Lộ trình chăm sóc cá nhân hóa (F22). Chu kỳ tham khảo theo nhóm lông (CareBreeds), giá tính bằng PricingService.
public class CareService(ApplicationDbContext db, IPricingService pricing)
{
    public const int HorizonDays = 90;
    public const string BathSku = "SPA-001";         // Tắm sấy
    public const string GroomingSku = "SPA-006";     // Combo Tắm sấy + Cắt tỉa

    public async Task<CareResultViewModel> BuildAsync(CareForm f, DateOnly today)
    {
        var vm = new CareResultViewModel { Submitted = true };

        // ---- Kiểm tra dữ liệu nhập (máy chủ là chốt chặn; mỗi ô lỗi có thông báo riêng) ----
        var speciesOk = Enum.IsDefined(f.Species);
        if (!speciesOk || !Enum.IsDefined(f.Coat)) vm.Errors.Add("Loài hoặc độ dài lông không hợp lệ.");
        if (!TryParseWeight(f.WeightText, out var kg) || kg < 1m || kg > 70m)
            vm.FieldErrors["WeightText"] = "Nhập cân nặng từ 1 đến 70 kg.";
        if (f.LastDate > today) vm.FieldErrors["LastDate"] = "Ngày làm đẹp gần nhất không được ở tương lai.";

        // Giống bắt buộc và phải nằm trong danh sách; "Giống khác" thì bắt buộc chọn nhóm lông
        CoatGroup group = null;
        BreedInfo breed = null;
        if (speciesOk)
        {
            if (string.IsNullOrWhiteSpace(f.Breed) || (!CareBreeds.IsOtherBreed(f.Breed) && (breed = CareBreeds.Find(f.Species, f.Breed)) == null))
                vm.FieldErrors["Breed"] = string.IsNullOrWhiteSpace(f.Breed) ? "Chọn giống để xem lộ trình." : "Chọn giống trong danh sách.";
            else if (breed != null) group = breed.Group;
            else if ((group = CareBreeds.FindGroup(f.Species, f.Group)) == null)
                vm.FieldErrors["Group"] = "Chọn nhóm lông.";
        }
        if (vm.Errors.Count > 0 || vm.FieldErrors.Count > 0) return vm;

        vm.PetLabel = breed?.Name ?? (f.Species == PetSpecies.Meo ? "mèo" : "chó");
        vm.Group = group;
        vm.WeightKg = kg;

        // ---- Dịch vụ và giá (cùng cách tính với trang Báo giá) ----
        var ids = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Type == ItemType.DichVu && (p.Sku == BathSku || p.Sku == GroomingSku))
            .ToDictionaryAsync(p => p.Sku, p => p.Id);
        if (!ids.ContainsKey(BathSku) || !ids.ContainsKey(GroomingSku))
        {
            vm.Errors.Add("Chưa có dịch vụ Tắm sấy hoặc Combo Tắm sấy + Cắt tỉa để tính giá.");
            return vm;
        }
        var bath = await pricing.CalculateServiceQuoteAsync(ids[BathSku], f.Species, kg, f.Coat);
        var groom = await pricing.CalculateServiceQuoteAsync(ids[GroomingSku], f.Species, kg, f.Coat);
        if (!bath.Success || !groom.Success)
        {
            vm.Errors.Add(bath.ErrorMessage ?? groom.ErrorMessage);
            return vm;
        }

        // ---- Sinh các mốc ----
        var start = f.LastDate ?? today;
        // Lần làm gần nhất đã quá 90 ngày thì không còn mốc nào trong khung: tính lại từ hôm nay
        vm.Restarted = start.AddDays(HorizonDays) < today;
        if (vm.Restarted) start = today;
        vm.StartDate = start;
        var end = start.AddDays(HorizonDays);
        var g = vm.Group;

        var dates = SinhNgay(g, start, vm.Restarted);

        var daChonMocKe = false;
        foreach (var (date, grooming) in dates)
        {
            var quote = grooming ? groom : bath;
            var next = !daChonMocKe && date >= today;
            daChonMocKe |= next;
            vm.Milestones.Add(new CareMilestone
            {
                Date = date,
                IsGrooming = grooming,
                Title = grooming ? g.TrimTitle : "Tắm",
                ServiceName = quote.ServiceName,
                Price = quote.TotalPrice,
                Past = date < today,
                Next = next,
                Outside = date > end,
                BookUrl = DungUrlDatLich(f, quote.ServiceId, kg, date)
            });
            // Chỉ giữ thêm một mốc ngoài khung 90 ngày (nét đứt)
            if (date > end) break;
        }

        var trongKhung = vm.Milestones.Where(m => !m.Outside).ToList();
        vm.Total = trongKhung.Sum(m => m.Price);
        vm.Months = trongKhung
            .GroupBy(m => (m.Date.Year, m.Date.Month))
            .Select(x => new CareMonthTotal { Label = $"{x.Key.Month}/{x.Key.Year}", Total = x.Sum(m => m.Price) })
            .ToList();
        return vm;
    }

    // Đường dẫn sang Đặt lịch, mang đúng dịch vụ đã tính giá trên mốc.
    // Có petId (bé của hồ sơ, controller đã kiểm tra) thì chỉ cần petId; nhập tay thì mang loài, giống, cân nặng, lông.
    public static string DungUrlDatLich(CareForm f, int serviceId, decimal kg, DateOnly date)
    {
        var q = new List<string> { "serviceIds=" + serviceId };
        if (f.PetId != null) q.Add("petId=" + f.PetId);
        else
        {
            q.Add("species=" + (int)f.Species);
            q.Add("weightKg=" + kg.ToString("0.##", CultureInfo.InvariantCulture));
            q.Add("coat=" + (int)f.Coat);
            if (!string.IsNullOrWhiteSpace(f.Breed)) q.Add("breed=" + Uri.EscapeDataString(f.Breed.Trim()));
            if (CareBreeds.IsOtherBreed(f.Breed) && !string.IsNullOrEmpty(f.Group)) q.Add("group=" + Uri.EscapeDataString(f.Group));
        }
        q.Add("ngay=" + date.ToString("yyyy-MM-dd"));
        return "/Booking?" + string.Join("&", q);
    }

    // Ngày các mốc (true = cắt tỉa). Ngày cắt tỉa đã gồm tắm nên không lặp mốc tắm cùng ngày.
    // Tính lại từ hôm nay (restarted) thì mốc tắm đầu tiên là chính ngày bắt đầu.
    public static SortedDictionary<DateOnly, bool> SinhNgay(CoatGroup g, DateOnly start, bool restarted)
    {
        var end = start.AddDays(HorizonDays);
        var dates = new SortedDictionary<DateOnly, bool>();
        for (var d = start.AddDays(restarted ? 0 : g.BathDays); d <= end.AddDays(g.BathDays); d = d.AddDays(g.BathDays))
            dates[d] = false;
        if (g.TrimDays > 0)
            for (var d = start.AddDays(g.TrimDays); d <= end.AddDays(g.TrimDays); d = d.AddDays(g.TrimDays))
                dates[d] = true;
        return dates;
    }

    // Đọc "6.5" hoặc "6,5" như nhau
    public static bool TryParseWeight(string text, out decimal kg) =>
        decimal.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out kg);
}
