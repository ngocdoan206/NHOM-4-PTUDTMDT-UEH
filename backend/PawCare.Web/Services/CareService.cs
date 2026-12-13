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
    private const string BathSku = "SPA-001";        // Tắm sấy
    private const string GroomingSku = "SPA-006";    // Combo Tắm sấy + Cắt tỉa

    public async Task<CareResultViewModel> BuildAsync(CareForm f, DateOnly today)
    {
        var vm = new CareResultViewModel { Submitted = true };

        // ---- Kiểm tra dữ liệu nhập ----
        if (!TryParseWeight(f.WeightText, out var kg) || kg < 1m || kg > 70m) vm.Errors.Add("Cân nặng phải từ 1 đến 70 kg.");
        if (f.LastDate > today) vm.Errors.Add("Ngày làm đẹp gần nhất không được ở tương lai.");
        if (!Enum.IsDefined(f.Species) || !Enum.IsDefined(f.Coat)) vm.Errors.Add("Loài hoặc độ dài lông không hợp lệ.");
        if (vm.Errors.Count > 0) return vm;

        // ---- Nhóm lông: theo giống, không rõ giống thì theo loài và độ dài lông ----
        var breed = CareBreeds.Find(f.Species, f.Breed);
        vm.UnknownBreed = breed == null;
        vm.PetLabel = breed?.Name ?? (f.Species == PetSpecies.Meo ? "mèo" : "chó");
        vm.Group = breed?.Group ?? CareBreeds.GroupFor(f.Species, f.Coat);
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

        // Ngày cắt tỉa đã gồm tắm nên không lặp mốc tắm cùng ngày
        var dates = new SortedDictionary<DateOnly, bool>();
        for (var d = start.AddDays(vm.Restarted ? 0 : g.BathDays); d <= end.AddDays(g.BathDays); d = d.AddDays(g.BathDays))
            dates[d] = false;
        if (g.TrimDays > 0)
            for (var d = start.AddDays(g.TrimDays); d <= end.AddDays(g.TrimDays); d = d.AddDays(g.TrimDays))
                dates[d] = true;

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
                BookUrl = "/Booking?serviceIds=" + quote.ServiceId + "&species=" + f.Species
                          + "&weightKg=" + kg.ToString("0.##", CultureInfo.InvariantCulture)
                          + "&coat=" + f.Coat + "&ngay=" + date.ToString("yyyy-MM-dd")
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

    // Đọc "6.5" hoặc "6,5" như nhau
    private static bool TryParseWeight(string text, out decimal kg) =>
        decimal.TryParse(text?.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out kg);
}
