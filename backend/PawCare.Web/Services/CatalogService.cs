using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface ICatalogService
{
    Task<HomeViewModel> GetHomeAsync(CancellationToken cancellationToken = default);
    Task<CatalogIndexViewModel> SearchAsync(CatalogFilterViewModel filter, CancellationToken cancellationToken = default);
    Task<ProductDetailsViewModel> GetDetailsAsync(int id, CancellationToken cancellationToken = default);
}

public class CatalogService(ApplicationDbContext db, TimeProvider timeProvider) : ICatalogService
{
    public static readonly string[] ValidPriceRanges = ["0-100000", "100000-200000", "200000-300000", "300000-400000", "400000+"];
    public static readonly string[] ValidSortOptions = ["name-asc", "name-desc", "price-asc", "price-desc", "rating-asc", "rating-desc"];

    public async Task<HomeViewModel> GetHomeAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetLocalNow().DateTime;
        var banners = await db.Banners.AsNoTracking()
            .Where(b => b.IsActive && (b.StartAt == null || b.StartAt <= now) && (b.EndAt == null || b.EndAt > now))
            .OrderBy(b => b.SortOrder).ToListAsync(cancellationToken);
        var featured = await LoadActiveProducts()
            .Where(p => p.IsFeatured)
            .ToListAsync(cancellationToken);
        var cards = featured.Select(p => ToCard(p, now)).ToList();

        return new HomeViewModel
        {
            Banners = banners,
            FeaturedServices = cards.Where(p => p.Type == ItemType.DichVu).Take(4).ToList(),
            FeaturedProducts = cards.Where(p => p.Type == ItemType.SanPham).Take(4).ToList()
        };
    }

    public async Task<CatalogIndexViewModel> SearchAsync(CatalogFilterViewModel filter, CancellationToken cancellationToken = default)
    {
        filter ??= new CatalogFilterViewModel();
        var now = timeProvider.GetLocalNow().DateTime;
        var query = LoadActiveProducts();

        if (filter.Types.Count > 0) query = query.Where(p => filter.Types.Contains(p.Type));
        if (filter.CategoryIds.Count > 0) query = query.Where(p => filter.CategoryIds.Contains(p.CategoryId));
        if (filter.Species.Count > 0) query = query.Where(p => p.Species == null || filter.Species.Contains(p.Species.Value));
        var products = await query.ToListAsync(cancellationToken);
        var normalizedKeyword = TextHelper.NormalizeVietnamese(filter.Q);
        if (normalizedKeyword.Length > 0)
        {
            products = products.Where(p => TextHelper.NormalizeVietnamese(p.Name).Contains(normalizedKeyword)).ToList();
        }

        var cards = products.Select(p => ToCard(p, now)).ToList();
        if (filter.PriceRanges.Count > 0) cards = cards.Where(p => filter.PriceRanges.Any(range => IsInPriceRange(p.CurrentPrice, range))).ToList();
        if (filter.Ratings.Count > 0)
        {
            var minimumRating = filter.Ratings.Min();
            cards = cards.Where(p => p.AverageRating >= minimumRating).ToList();
        }

        cards = filter.Sort switch
        {
            "price-asc" => cards.OrderBy(p => p.CurrentPrice).ToList(),
            "price-desc" => cards.OrderByDescending(p => p.CurrentPrice).ToList(),
            "name-asc" => cards.OrderBy(p => p.Name).ToList(),
            "name-desc" => cards.OrderByDescending(p => p.Name).ToList(),
            "rating-asc" => cards.OrderBy(p => p.AverageRating).ToList(),
            "rating-desc" => cards.OrderByDescending(p => p.AverageRating).ToList(),
            _ => cards.OrderBy(p => p.Name).ToList()
        };

        var categories = await db.Categories.AsNoTracking()
            .Where(c => filter.Types.Count == 0 || filter.Types.Contains(c.Type))
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken);

        return new CatalogIndexViewModel { Filter = filter, Products = cards, Categories = categories };
    }

    public async Task<ProductDetailsViewModel> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await LoadActiveProducts().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null) return null;

        var now = timeProvider.GetLocalNow().DateTime;
        var related = await LoadActiveProducts()
            .Where(p => p.Id != product.Id && (p.CategoryId == product.CategoryId || p.Type == product.Type))
            .OrderByDescending(p => p.CategoryId == product.CategoryId)
            .ThenBy(p => p.Name)
            .Take(4).ToListAsync(cancellationToken);

        var surchargeRules = product.Type == ItemType.DichVu
            ? await db.SurchargeRules.AsNoTracking().OrderBy(r => r.Species).ThenBy(r => r.MinKg).ToListAsync(cancellationToken)
            : [];
        var references = surchargeRules.Select(rule => new PriceReferenceRowViewModel
        {
            Description = DescribeSurcharge(rule),
            Amount = rule.Amount
        }).ToList();

        var images = product.Images.OrderBy(i => i.SortOrder).Select(i => i.Url)
            .Prepend(product.ImageUrl).Where(url => !string.IsNullOrWhiteSpace(url)).Distinct().ToList();

        return new ProductDetailsViewModel
        {
            Card = ToCard(product, now),
            Description = product.Description,
            Sku = product.Sku,
            Species = product.Species,
            DurationMinutes = product.DurationMinutes,
            Stock = product.Stock,
            LowStockThreshold = product.LowStockThreshold,
            IsLowStock = product.IsLowStock,
            Images = images,
            PriceReferences = references,
            RelatedProducts = related.Select(p => ToCard(p, now)).ToList()
        };
    }

    private IQueryable<Product> LoadActiveProducts() => db.Products.AsNoTracking().AsSplitQuery()
        .Include(p => p.Category)
        .Include(p => p.Images)
        .Include(p => p.Reviews)
        .Where(p => p.IsActive);

    private static ProductCardViewModel ToCard(Product product, DateTime now)
    {
        var reviews = product.Reviews;
        return new ProductCardViewModel
        {
            Id = product.Id,
            Name = product.Name,
            ImageUrl = product.ImageUrl,
            CategoryName = product.Category?.Name,
            Type = product.Type,
            IsPriceFrom = product.IsPriceFrom,
            Price = product.Price,
            CurrentPrice = product.CurrentPrice(now),
            DiscountPercent = product.DiscountPercent(now),
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating),
            ReviewCount = reviews.Count
        };
    }

    private static string DescribeSurcharge(SurchargeRule rule)
    {
        if (rule.Species.HasValue)
        {
            return rule.Species == PetSpecies.Cho ? "Phụ thu thú cưng loài chó" : "Phụ thu thú cưng loài mèo";
        }

        var weight = rule.MinKg.HasValue
            ? $"{rule.MinKg:0.##} kg trở lên"
            : "Không giới hạn cân nặng tối thiểu";
        if (rule.MaxKg.HasValue) weight = $"{rule.MinKg:0.##}–dưới {rule.MaxKg:0.##} kg";

        var coat = rule.Coat == CoatLength.Dai ? "lông dài" : rule.Coat == CoatLength.Ngan ? "lông ngắn" : "mọi độ dài lông";
        return $"{weight}, {coat}";
    }

    private static bool IsInPriceRange(decimal price, string range) => range switch
    {
        "0-100000" => price is >= 0 and <= 100_000,
        "100000-200000" => price > 100_000 && price <= 200_000,
        "200000-300000" => price > 200_000 && price <= 300_000,
        "300000-400000" => price > 300_000 && price < 400_000,
        "400000+" => price >= 400_000,
        _ => false
    };
}
