using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface ICatalogService
{
    Task<HomeViewModel> GetHomeAsync(CancellationToken cancellationToken = default);
    Task<CatalogIndexViewModel> SearchAsync(CatalogFilterViewModel filter, CancellationToken cancellationToken = default);
    Task<List<Product>> SuggestAsync(string q, CancellationToken cancellationToken = default);
    Task<ProductDetailsViewModel> GetDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<List<ProductCardViewModel>> GetCardsByIdsAsync(IEnumerable<int> ids, IReadOnlySet<int> favoriteIds = null, CancellationToken cancellationToken = default);
}

public class CatalogService(ApplicationDbContext db) : ICatalogService
{
    public static readonly string[] ValidPriceRanges = ["0-100000", "100000-200000", "200000-300000", "300000-400000", "400000+"];
    public static readonly string[] ValidSortOptions = ["name-asc", "name-desc", "price-asc", "price-desc", "rating-asc", "rating-desc"];

    // Số thẻ tối đa của từng khối trang chủ
    private const int HomeBannerLimit = 6;
    private const int HomeFlashSaleLimit = 8;
    private const int HomeCardLimit = 4;
    private const int HomeReviewLimit = 10;   // khối đánh giá chạy ngang

    // Trạng thái không được tính là lượt đặt/mua thật: đã hủy, không đến, đang giữ chỗ chưa thanh toán
    private static readonly OrderStatus[] NotCountedStatuses = [OrderStatus.DaHuy, OrderStatus.KhongDen, OrderStatus.ChoThanhToan];

    // Trang chủ (F19). Mỗi khối chỉ lấy mã mặt hàng với Take giới hạn, rồi mới nạp đầy đủ đúng các mặt hàng cần hiển thị.
    public async Task<HomeViewModel> GetHomeAsync(CancellationToken cancellationToken = default)
    {
        var now = BookingRules.Now();

        // Banner đang bật và trong thời gian hiển thị; để trống ngày bắt đầu/kết thúc = không giới hạn
        var banners = await db.Banners.AsNoTracking()
            .Where(b => b.IsActive && (b.StartAt == null || b.StartAt <= now) && (b.EndAt == null || b.EndAt > now))
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Id)
            .Take(HomeBannerLimit)
            .ToListAsync(cancellationToken);

        // Flash sale: đang khuyến mãi và có ngày kết thúc; lọc sơ bộ trong SQL, kiểm tra lại bằng IsOnSale(now)
        var flashIds = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.SalePrice != null && p.SaleEndAt != null && p.SaleEndAt > now
                        && (p.SaleStartAt == null || p.SaleStartAt <= now))
            .OrderBy(p => p.SaleEndAt).ThenBy(p => p.Id)
            .Select(p => p.Id)
            .Take(HomeFlashSaleLimit)
            .ToListAsync(cancellationToken);

        // Dịch vụ hot: nhiều lượt đặt nhất (không tính lịch đã hủy, không đến, đang giữ chỗ)
        var hotServiceIds = await db.Appointments.AsNoTracking()
            .Where(a => !NotCountedStatuses.Contains(a.Status) && a.Service.IsActive && a.Service.Type == ItemType.DichVu
                        && !a.Order.Code.StartsWith(SeedData.DemoOrderPrefix))   // lịch hẹn mẫu không tính lượt đặt
            .GroupBy(a => a.ServiceId)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(HomeCardLimit)
            .ToListAsync(cancellationToken);
        hotServiceIds = await FillWithFeaturedAsync(hotServiceIds, ItemType.DichVu, cancellationToken);

        // Sản phẩm bán chạy: tổng số lượng đã bán (không tính đơn đã hủy, không đến, đang giữ hàng chờ thanh toán)
        var bestSellerIds = await db.OrderItems.AsNoTracking()
            .Where(i => !NotCountedStatuses.Contains(i.Order.Status) && i.Product.IsActive && i.Product.Type == ItemType.SanPham)
            .GroupBy(i => i.ProductId)
            .OrderByDescending(g => g.Sum(i => i.Quantity)).ThenBy(g => g.Key)
            .Select(g => g.Key)
            .Take(HomeCardLimit)
            .ToListAsync(cancellationToken);
        bestSellerIds = await FillWithFeaturedAsync(bestSellerIds, ItemType.SanPham, cancellationToken);

        // Nạp một lần đầy đủ các mặt hàng của 3 khối trên
        var allIds = flashIds.Concat(hotServiceIds).Concat(bestSellerIds).Distinct().ToList();
        var products = await LoadActiveProducts()
            .Where(p => allIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        List<ProductCardViewModel> CardsFor(IEnumerable<int> ids) =>
            ids.Where(products.ContainsKey).Select(id => ToCard(products[id], now)).ToList();

        var flashSales = flashIds
            .Where(id => products.TryGetValue(id, out var p) && p.IsOnSale(now))
            .Select(id => new FlashSaleItemViewModel { Card = ToCard(products[id], now), SaleEndAt = products[id].SaleEndAt.Value })
            .ToList();

        // Feedback: đánh giá 4–5 sao có bình luận, mới nhất trước
        var reviews = await db.Reviews.AsNoTracking()
            .Where(r => r.Rating >= 4 && r.Comment != null && r.Comment.Trim() != "")
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Take(HomeReviewLimit)
            .Select(r => new
            {
                r.Rating, r.Comment, r.ProductId, r.CreatedAt, ProductName = r.Product.Name, ProductSpecies = r.Product.Species,
                // Bé của đánh giá: lịch hẹn cùng dịch vụ trong đơn làm căn cứ (đánh giá sản phẩm thì không có)
                Be = r.Order.Appointments.Where(a => a.ServiceId == r.ProductId).OrderBy(a => a.StartAt)
                    .Select(a => new { a.PetName, a.PetSpecies, a.Pet.Breed }).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
        // Điểm trung bình và số lượng tính trên mọi đánh giá, không chỉ các thẻ đang hiện
        var diem = await db.Reviews.AsNoTracking().GroupBy(_ => 1)
            .Select(g => new { TrungBinh = g.Average(r => (double)r.Rating), SoLuong = g.Count() })
            .FirstOrDefaultAsync(cancellationToken);

        // Số liệu cho dải số liệu: bé khác nhau đã được chăm sóc xong (loại lịch hẹn mẫu, giống khối dịch vụ hot ở trên)
        var soBe = await db.Appointments.AsNoTracking()
            .Where(a => a.Status == OrderStatus.HoanTat && a.PetId != null && !a.Order.Code.StartsWith(SeedData.DemoOrderPrefix))
            .Select(a => a.PetId).Distinct().CountAsync(cancellationToken);
        var soDichVu = await db.Products.AsNoTracking().CountAsync(p => p.IsActive && p.Type == ItemType.DichVu, cancellationToken);
        var soGroomer = await db.Groomers.AsNoTracking().CountAsync(g => g.IsActive, cancellationToken);
        // Giống có dữ liệu lộ trình: đúng danh sách trang Lộ trình đang dùng (CareBreeds); bảng BreedCareCycles chỉ là dữ liệu tham khảo cũ, ít dòng
        var soGiong = CareBreeds.All.Count;

        var quoteServices = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Type == ItemType.DichVu)
            .OrderBy(p => p.Id)
            .Select(p => new QuoteServiceOptionViewModel { Id = p.Id, Name = p.Name })
            .ToListAsync(cancellationToken);

        return new HomeViewModel
        {
            Banners = banners,
            FlashSales = flashSales,
            HotServices = CardsFor(hotServiceIds),
            BestSellers = CardsFor(bestSellerIds).Select(c => { c.IsBestSeller = true; return c; }).ToList(),
            Reviews = reviews.Select(r => new HomeReviewViewModel
            {
                PetName = r.Be?.PetName,
                PetSpecies = r.Be?.PetSpecies ?? r.ProductSpecies,
                Breed = r.Be?.Breed,
                CreatedAt = r.CreatedAt,
                Rating = r.Rating,
                Comment = r.Comment.Trim(),
                ProductId = r.ProductId,
                ProductName = r.ProductName
            }).ToList(),
            QuoteServices = quoteServices,
            ReviewAverage = diem?.TrungBinh ?? 0,
            ReviewTotal = diem?.SoLuong ?? 0,
            SoBeDaChamSoc = soBe,
            SoDichVu = soDichVu,
            SoGroomer = soGroomer,
            SoGiong = soGiong
        };
    }

    // Bù cho đủ số thẻ bằng mặt hàng nổi bật (IsFeatured) cùng loại, chưa có trong danh sách
    private async Task<List<int>> FillWithFeaturedAsync(List<int> ids, ItemType type, CancellationToken cancellationToken)
    {
        if (ids.Count >= HomeCardLimit) return ids;
        var extra = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.IsFeatured && p.Type == type && !ids.Contains(p.Id))
            .OrderBy(p => p.Id)
            .Select(p => p.Id)
            .Take(HomeCardLimit - ids.Count)
            .ToListAsync(cancellationToken);
        return ids.Concat(extra).ToList();
    }

    public async Task<CatalogIndexViewModel> SearchAsync(CatalogFilterViewModel filter, CancellationToken cancellationToken = default)
    {
        filter ??= new CatalogFilterViewModel();
        var now = BookingRules.Now();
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

        // Danh mục cha không có mặt hàng gắn trực tiếp thì tick vào sẽ ra 0 kết quả, nên không đưa vào bộ lọc
        var categories = await db.Categories.AsNoTracking()
            .Where(c => db.Products.Any(p => p.CategoryId == c.Id && p.IsActive
                                             && (filter.Types.Count == 0 || filter.Types.Contains(p.Type))))
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync(cancellationToken);

        return new CatalogIndexViewModel { Filter = filter, Products = cards, Categories = categories };
    }

    // Gợi ý khi gõ ở ô tìm kiếm: cùng cách so tên như SearchAsync (không dấu, không phân biệt hoa thường),
    // tối đa 6 mặt hàng đang bán; tên bắt đầu bằng từ khóa xếp trước. Chỉ một truy vấn, không nạp bảng liên quan.
    public const int SuggestMinLength = 2;
    public const int SuggestMaxLength = 50;

    public async Task<List<Product>> SuggestAsync(string q, CancellationToken cancellationToken = default)
    {
        q = (q ?? string.Empty).Trim();
        if (q.Length > SuggestMaxLength) q = q[..SuggestMaxLength];
        var keyword = TextHelper.NormalizeVietnamese(q);
        if (keyword.Length < SuggestMinLength) return [];

        var products = await db.Products.AsNoTracking().Where(p => p.IsActive).ToListAsync(cancellationToken);
        return products
            .Select(p => (SanPham: p, Ten: TextHelper.NormalizeVietnamese(p.Name)))
            .Where(x => x.Ten.Contains(keyword))
            .OrderByDescending(x => x.Ten.StartsWith(keyword, StringComparison.Ordinal))
            .ThenBy(x => x.SanPham.Name)
            .Take(6)
            .Select(x => x.SanPham)
            .ToList();
    }

    public async Task<ProductDetailsViewModel> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await LoadActiveProducts().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product == null) return null;

        var now = BookingRules.Now();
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

    // F23: Lấy danh sách thẻ theo danh sách Id, giữ đúng thứ tự ids truyền vào
    public async Task<List<ProductCardViewModel>> GetCardsByIdsAsync(
        IEnumerable<int> ids,
        IReadOnlySet<int> favoriteIds = null,
        CancellationToken cancellationToken = default)
    {
        var orderedIds = ids.Distinct().ToList();
        if (orderedIds.Count == 0) return [];

        var now = BookingRules.Now();
        var products = await LoadActiveProducts()
            .Where(p => orderedIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var result = new List<ProductCardViewModel>(orderedIds.Count);
        foreach (var id in orderedIds)
        {
            if (!products.TryGetValue(id, out var product)) continue;
            var card = ToCard(product, now);
            card.IsFavorited = favoriteIds?.Contains(id) ?? false;
            result.Add(card);
        }

        return result;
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
            ReviewCount = reviews.Count,
            Stock = product.Type == ItemType.SanPham ? product.Stock ?? 0 : null,
            LowStockThreshold = product.LowStockThreshold,
            IsLowStock = product.IsLowStock,
            IsFlashSale = product.IsOnSale(now) && product.SaleEndAt != null,
            SaleEndAt = product.IsOnSale(now) ? product.SaleEndAt : null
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