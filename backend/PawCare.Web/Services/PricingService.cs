using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface IPricingService
{
    Task<List<QuoteServiceOption>> GetActiveServicesForQuoteAsync();
    Task<QuoteBreakdownResult> CalculateServiceQuoteAsync(
        int serviceId, PetSpecies species, decimal weightKg, CoatLength coat, DateTime? asOf = null);
}

public class PricingService(ApplicationDbContext db) : IPricingService
{
    public async Task<List<QuoteServiceOption>> GetActiveServicesForQuoteAsync()
    {
        var now = PawCare.Web.Services.BookingRules.Now();
        var services = await db.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .Where(p => p.Type == ItemType.DichVu && p.IsActive)
            .OrderBy(p => p.Category.SortOrder)
            .ThenBy(p => p.Sku)
            .ToListAsync();

        return services.Select(s => new QuoteServiceOption
        {
            Id = s.Id,
            Sku = s.Sku,
            Name = s.Name,
            CategoryName = s.Category?.Name ?? "Dịch vụ",
            Species = s.Species,
            OriginalPrice = s.Price,
            AppliedPrice = s.CurrentPrice(now),
            IsOnSale = s.IsOnSale(now),
            DiscountPercent = s.DiscountPercent(now),
            SurchargeMultiplier = s.SurchargeMultiplier,
            DurationMinutes = s.DurationMinutes
        }).ToList();
    }

    public async Task<QuoteBreakdownResult> CalculateServiceQuoteAsync(
        int serviceId, PetSpecies species, decimal weightKg, CoatLength coat, DateTime? asOf = null)
    {
        if (weightKg < 1m || weightKg > 70m)
        {
            return new QuoteBreakdownResult
            {
                Success = false,
                ErrorMessage = "Cân nặng phải nằm trong khoảng từ 1 đến 70 kg."
            };
        }

        if (!Enum.IsDefined(typeof(PetSpecies), species) || !Enum.IsDefined(typeof(CoatLength), coat))
        {
            return new QuoteBreakdownResult
            {
                Success = false,
                ErrorMessage = "Loài hoặc độ dài lông không hợp lệ."
            };
        }

        var service = await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == serviceId && p.Type == ItemType.DichVu && p.IsActive);

        if (service == null)
        {
            return new QuoteBreakdownResult
            {
                Success = false,
                ErrorMessage = "Dịch vụ không tồn tại hoặc hiện đang tạm ngưng."
            };
        }

        // Kiểm tra dịch vụ có giới hạn riêng cho một loài hay không (ví dụ dịch vụ chỉ dành cho Chó hoặc chỉ cho Mèo)
        if (service.Species.HasValue && service.Species.Value != species)
        {
            string targetSpecies = service.Species.Value == PetSpecies.Cho ? "Chó" : "Mèo";
            return new QuoteBreakdownResult
            {
                Success = false,
                ErrorMessage = $"Dịch vụ '{service.Name}' chỉ áp dụng cho {targetSpecies}."
            };
        }

        var now = asOf ?? PawCare.Web.Services.BookingRules.Now();
        decimal appliedServicePrice = service.CurrentPrice(now);

        var result = new QuoteBreakdownResult
        {
            Success = true,
            ServiceId = service.Id,
            ServiceName = service.Name,
            DurationMinutes = service.DurationMinutes,
            OriginalPrice = service.Price,
            AppliedServicePrice = appliedServicePrice,
            IsOnSale = service.IsOnSale(now),
            DiscountPercent = service.DiscountPercent(now),
            SurchargeMultiplier = service.SurchargeMultiplier
        };

        // Dịch vụ giá cố định (SurchargeMultiplier <= 0): không cộng phụ thu
        if (service.SurchargeMultiplier <= 0)
        {
            result.TotalPrice = appliedServicePrice;
            return result;
        }

        var rules = await db.SurchargeRules.AsNoTracking().ToListAsync();
        if (!rules.Any())
        {
            return new QuoteBreakdownResult
            {
                Success = false,
                ErrorMessage = "Hệ thống chưa cấu hình bảng quy tắc phụ thu trong cơ sở dữ liệu."
            };
        }

        // 1. Tìm quy tắc phụ thu theo cân nặng & độ dài lông (Species == null, MinKg <= weightKg < MaxKg)
        // Ưu tiên rule khớp chính xác Coat trước; nếu không có thì dùng rule Coat == null (áp dụng chung cho mọi độ dài lông)
        var weightCandidates = rules
            .Where(r => !r.Species.HasValue
                        && (!r.MinKg.HasValue || weightKg >= r.MinKg.Value)
                        && (!r.MaxKg.HasValue || weightKg < r.MaxKg.Value)
                        && (!r.Coat.HasValue || r.Coat.Value == coat))
            .OrderByDescending(r => r.Coat.HasValue) // Ưu tiên rule đặc thù theo lông
            .ThenByDescending(r => r.MinKg ?? 0m)
            .ToList();

        var matchedWeightRule = weightCandidates.FirstOrDefault();
        if (matchedWeightRule == null)
        {
            return new QuoteBreakdownResult
            {
                Success = false,
                ErrorMessage = $"Chưa có quy tắc phụ thu phù hợp cho mức cân nặng {weightKg:0.##} kg."
            };
        }

        result.WeightCoatSurcharge = matchedWeightRule.Amount * service.SurchargeMultiplier;
        string coatText = matchedWeightRule.Coat.HasValue
            ? (matchedWeightRule.Coat.Value == CoatLength.Dai ? "lông dài" : "lông ngắn")
            : "mọi loại lông";
        string rangeText = matchedWeightRule.MaxKg.HasValue
            ? $"{matchedWeightRule.MinKg ?? 0:0.#}–dưới {matchedWeightRule.MaxKg.Value:0.#} kg"
            : $"từ {matchedWeightRule.MinKg ?? 0:0.#} kg trở lên";
        result.WeightCoatRuleLabel = $"{rangeText}, {coatText}";

        // 2. Phụ thu mèo (quy tắc nhóm đã chốt): cộng CỐ ĐỊNH speciesRule.Amount (50.000đ) vào từng dịch vụ có
        //    SurchargeMultiplier > 0, KHÔNG nhân theo hệ số. Dịch vụ hệ số 0 đã trả về ở trên nên không cộng.
        //    Chỉ áp dụng cho dịch vụ dùng chung (service.Species == null).
        if (!service.Species.HasValue && species == PetSpecies.Meo)
        {
            var speciesRule = rules.FirstOrDefault(r =>
                r.Species == species && !r.MinKg.HasValue && !r.MaxKg.HasValue);

            if (speciesRule != null)
            {
                result.CatSurcharge = speciesRule.Amount;
            }
        }

        result.TotalPrice = appliedServicePrice + result.WeightCoatSurcharge + result.CatSurcharge;
        return result;
    }
}