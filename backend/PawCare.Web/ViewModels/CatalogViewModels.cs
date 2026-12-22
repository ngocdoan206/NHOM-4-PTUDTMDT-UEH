using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

public class ProductCardViewModel
{
    public int Id { get; init; }
    public string Name { get; init; }
    public string ImageUrl { get; init; }
    public string CategoryName { get; init; }
    public ItemType Type { get; init; }
    public bool IsPriceFrom { get; init; }
    public decimal Price { get; init; }
    public decimal CurrentPrice { get; init; }
    public int DiscountPercent { get; init; }
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
    public bool IsFavorited { get; set; }

    // Tồn kho và flash sale cho thẻ sản phẩm (chỉ sản phẩm mới có tồn kho; dịch vụ để trống)
    public int? Stock { get; init; }
    public int LowStockThreshold { get; init; }
    public bool IsLowStock { get; init; }       // Còn hàng nhưng đã xuống mức cảnh báo (dùng Product.IsLowStock)
    public bool IsFlashSale { get; init; }      // Đang khuyến mãi và có ngày kết thúc
    public DateTime? SaleEndAt { get; init; }   // Thời điểm kết thúc flash sale, dùng để đếm ngược
    public bool IsBestSeller { get; set; }      // Đặt ở trang chủ cho các thẻ trong nhóm bán chạy
    public bool IsOutOfStock => Type == ItemType.SanPham && (Stock ?? 0) <= 0;
}

public class CatalogFilterViewModel
{
    public string Q { get; set; }
    public List<ItemType> Types { get; set; } = [];
    public List<int> CategoryIds { get; set; } = [];
    public List<string> PriceRanges { get; set; } = [];
    public List<PetSpecies> Species { get; set; } = [];
    public List<int> Ratings { get; set; } = [];
    public string Sort { get; set; } = "name-asc";
}

public class CatalogIndexViewModel
{
    public CatalogFilterViewModel Filter { get; init; } = new();
    public IReadOnlyList<ProductCardViewModel> Products { get; init; } = [];
    public IReadOnlyList<Category> Categories { get; init; } = [];
    public int ResultCount => Products.Count;
}

public class PriceReferenceRowViewModel
{
    public string Description { get; init; }
    public decimal Amount { get; init; }
}

public class ProductDetailsViewModel
{
    public ProductCardViewModel Card { get; init; }
    public string Description { get; init; }
    public string Sku { get; init; }
    public PetSpecies? Species { get; init; }
    public int? DurationMinutes { get; init; }
    public int? Stock { get; init; }
    public int LowStockThreshold { get; init; }
    public bool IsLowStock { get; init; }
    public IReadOnlyList<string> Images { get; init; } = [];
    public IReadOnlyList<PriceReferenceRowViewModel> PriceReferences { get; init; } = [];
    public IReadOnlyList<ProductCardViewModel> RelatedProducts { get; init; } = [];
    public IReadOnlyList<ProductCardViewModel> RecentlyViewed { get; set; } = [];
    public ProductReviewSectionViewModel ReviewSection { get; set; } = new();   // Khối "Đánh giá" (F18), controller điền
}

// Dữ liệu trang chủ (F19)
public class HomeViewModel
{
    public IReadOnlyList<Banner> Banners { get; init; } = [];
    public IReadOnlyList<FlashSaleItemViewModel> FlashSales { get; init; } = [];
    public IReadOnlyList<ProductCardViewModel> HotServices { get; init; } = [];     // Nhiều lượt đặt nhất, thiếu thì bù dịch vụ nổi bật
    public IReadOnlyList<ProductCardViewModel> BestSellers { get; init; } = [];     // Bán nhiều nhất, thiếu thì bù sản phẩm nổi bật
    public IReadOnlyList<HomeReviewViewModel> Reviews { get; init; } = [];
    public double ReviewAverage { get; init; }
    public int ReviewTotal { get; init; }
    public IReadOnlyList<QuoteServiceOptionViewModel> QuoteServices { get; init; } = [];
    public int SoBeDaChamSoc { get; init; }     // Số bé khác nhau có lịch hẹn hoàn tất, không tính lịch hẹn mẫu
    public int SoDichVu { get; init; }          // Số dịch vụ đang bán
    public int SoGroomer { get; init; }         // Số groomer đang hoạt động
    public int SoGiong { get; init; }           // Số giống có dữ liệu lộ trình (CareBreeds, danh sách trang Lộ trình dùng)
}

// Một thẻ flash sale: thẻ mặt hàng kèm thời điểm kết thúc khuyến mãi để đếm ngược
public class FlashSaleItemViewModel
{
    public ProductCardViewModel Card { get; init; }
    public DateTime SaleEndAt { get; init; }
}

// Một đánh giá hiển thị ở khối Feedback
public class HomeReviewViewModel
{
    // Không hiện tên người: chỉ hiện bé (nếu đánh giá gắn với một lịch hẹn)
    public string PetName { get; init; }
    public PetSpecies? PetSpecies { get; init; }
    public string Breed { get; init; }
    public DateTime CreatedAt { get; init; }
    public int Rating { get; init; }
    public string Comment { get; init; }
    public string ProductName { get; init; }
    public int ProductId { get; init; }
}

// Một dịch vụ trong ô chọn của form Báo giá nhanh
public class QuoteServiceOptionViewModel
{
    public int Id { get; init; }
    public string Name { get; init; }
}