using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

public interface IPricingService
{
    Task<QuoteResultDto> CalculateQuoteAsync(QuoteRequestDto request, string userId = null);
    Task<List<Product>> GetActiveServicesAsync();
    Task<List<PetQuickSelectDto>> GetUserPetsForQuoteAsync(string userId);
}

public class PricingService(ApplicationDbContext db) : IPricingService
{
    public async Task<List<Product>> GetActiveServicesAsync()
    {
        return await db.Products
            .AsNoTracking()
            .Where(p => p.Type == ItemType.DichVu && p.IsActive)
            .OrderBy(p => p.Category.SortOrder)
            .ThenBy(p => p.Id)
            .ToListAsync();
    }

    public async Task<List<PetQuickSelectDto>> GetUserPetsForQuoteAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<PetQuickSelectDto>();

        return await db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == userId && p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new PetQuickSelectDto
            {
                Id = p.Id,
                Name = p.Name,
                Species = p.Species,
                WeightKg = p.WeightKg,
                Coat = p.Coat
            })
            .ToListAsync();
    }

    public async Task<QuoteResultDto> CalculateQuoteAsync(QuoteRequestDto request, string userId = null)
    {
        if (request.WeightKg < 0.1m || request.WeightKg > 100m)
        {
            return new QuoteResultDto
            {
                Success = false,
                ErrorMessage = "Cân nặng thú cưng phải nằm trong khoảng từ 0,1 kg đến 100 kg."
            };
        }

        var service = await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.ServiceId && p.Type == ItemType.DichVu && p.IsActive);

        if (service == null)
        {
            return new QuoteResultDto
            {
                Success = false,
                ErrorMessage = "Dịch vụ được chọn không tồn tại hoặc đã ngừng cung cấp."
            };
        }

        var species = request.Species;
        var weightKg = request.WeightKg;
        var coat = request.Coat;
        int? verifiedPetId = null;
        string petName = null;

        if (request.PetId.HasValue && !string.IsNullOrWhiteSpace(userId))
        {
            var pet = await db.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PetId.Value && p.OwnerId == userId && p.IsActive);

            if (pet != null)
            {
                verifiedPetId = pet.Id;
                petName = pet.Name;
                species = pet.Species;
                weightKg = pet.WeightKg;
                coat = pet.Coat;
            }
        }

        if (service.Species.HasValue && service.Species.Value != species)
        {
            var requiredSpecies = service.Species.Value == PetSpecies.Cho ? "Chó" : "Mèo";
            return new QuoteResultDto
            {
                Success = false,
                ErrorMessage = $"Dịch vụ \"{service.Name}\" chỉ áp dụng cho {requiredSpecies}."
            };
        }

        var now = DateTime.Now;
        var basePrice = service.CurrentPrice(now);
        var isOnSale = service.IsOnSale(now);

        var breakdown = new List<QuoteLineItemDto>
        {
            new()
            {
                Label = $"Giá cơ bản – {service.Name}",
                Note = isOnSale ? $"Đang khuyến mãi (giá gốc {service.Price:N0} ₫)" : null,
                Amount = basePrice
            }
        };

        decimal surchargeTotal = 0m;

        if (service.SurchargeMultiplier > 0)
        {
            var rules = await db.SurchargeRules.AsNoTracking().ToListAsync();

            var weightCoatRule = rules.FirstOrDefault(r =>
                r.Species == null &&
                (r.MinKg == null || weightKg >= r.MinKg.Value) &&
                (r.MaxKg == null || weightKg < r.MaxKg.Value) &&
                (r.Coat == null || r.Coat == coat));

            if (weightCoatRule != null && weightCoatRule.Amount > 0)
            {
                var weightSurcharge = weightCoatRule.Amount * service.SurchargeMultiplier;
                surchargeTotal += weightSurcharge;

                var rangeText = weightCoatRule.MaxKg.HasValue
                    ? $"{weightCoatRule.MinKg:0.##}–dưới {weightCoatRule.MaxKg:0.##} kg"
                    : $"từ {weightCoatRule.MinKg:0.##} kg trở lên";
                var coatText = coat == CoatLength.Ngan ? "lông ngắn" : "lông dài";
                var multiplierText = service.SurchargeMultiplier > 1
                    ? $" × {service.SurchargeMultiplier} (gói combo)"
                    : string.Empty;

                breakdown.Add(new QuoteLineItemDto
                {
                    Label = $"Phụ thu cân nặng & độ dài lông ({rangeText}, {coatText}){multiplierText}",
                    Note = service.SurchargeMultiplier > 1
                        ? $"Đơn giá phụ thu {weightCoatRule.Amount:N0} ₫ × {service.SurchargeMultiplier}"
                        : null,
                    Amount = weightSurcharge
                });
            }

            var speciesRules = rules.Where(r =>
                r.Species == species &&
                (r.MinKg == null || weightKg >= r.MinKg.Value) &&
                (r.MaxKg == null || weightKg < r.MaxKg.Value) &&
                (r.Coat == null || r.Coat == coat));

            foreach (var spRule in speciesRules)
            {
                if (spRule.Amount > 0)
                {
                    surchargeTotal += spRule.Amount;
                    var spName = species == PetSpecies.Meo ? "Mèo" : "Chó";
                    breakdown.Add(new QuoteLineItemDto
                    {
                        Label = $"Phụ thu đặc thù theo loài ({spName})",
                        Amount = spRule.Amount
                    });
                }
            }
        }
        else
        {
            breakdown.Add(new QuoteLineItemDto
            {
                Label = "Phụ thu cân nặng / độ dài lông / loài",
                Note = "Dịch vụ giá cố định, không áp dụng phụ thu",
                Amount = 0m
            });
        }

        return new QuoteResultDto
        {
            Success = true,
            ServiceId = service.Id,
            ServiceName = service.Name,
            PetId = verifiedPetId,
            PetName = petName,
            Species = species,
            WeightKg = weightKg,
            Coat = coat,
            DurationMinutes = service.DurationMinutes ?? 60,
            BasePrice = basePrice,
            SurchargeTotal = surchargeTotal,
            TotalPrice = basePrice + surchargeTotal,
            Breakdown = breakdown
        };
    }
} 