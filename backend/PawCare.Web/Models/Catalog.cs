using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Web.Models;

// Danh mục, ví dụ "Tắm & vệ sinh", "Thức ăn" (F04, F06)
public class Category
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; }

    public ItemType Type { get; set; }      // Danh mục thuộc nhóm Dịch vụ hay Sản phẩm
    public int SortOrder { get; set; }      // Thứ tự hiển thị trên menu và bộ lọc

    // Nhóm sản phẩm (Quy định V2 mục 6): danh mục con trỏ về danh mục cha, ví dụ "Thức ăn" thuộc nhóm "Cho chó"
    public int? ParentId { get; set; }
    public Category Parent { get; set; }
    public ICollection<Category> Children { get; set; } = new List<Category>();

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

// Mặt hàng: gộp dịch vụ và sản phẩm trong một bảng, giống products.js của bản frontend
public class Product
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Sku { get; set; }          // SPA-001 cho dịch vụ, PET-001 cho sản phẩm

    [Required, StringLength(150)]
    public string Name { get; set; }

    public ItemType Type { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; }

    public PetSpecies? Species { get; set; } // null = dùng cho cả chó và mèo

    [Precision(18, 0)]
    public decimal Price { get; set; }       // Giá niêm yết (với dịch vụ "giá từ" là giá thấp nhất)

    public bool IsPriceFrom { get; set; }    // true: hiển thị "Từ ... đ"
    public int SurchargeMultiplier { get; set; } // 0: giá cố định; 1: cộng phụ thu một lần; 2: combo cộng hai lần (F07)
    public ThanhPhanDichVu ThanhPhan { get; set; } // Chỉ dịch vụ: gồm Tắm, Cắt tỉa, Tai, Móng nào (Bước 2, chặn chọn trùng)

    // Giá khuyến mãi (Quy định V2 mục 7: card có giá, giá giảm và % giảm; flash sale)
    [Precision(18, 0)]
    public decimal? SalePrice { get; set; }   // Để trống = không giảm giá
    public DateTime? SaleStartAt { get; set; } // Để trống = áp dụng ngay
    public DateTime? SaleEndAt { get; set; }   // Có giá trị = flash sale, hiển thị đồng hồ đếm ngược

    public int? DurationMinutes { get; set; } // Chỉ dịch vụ: thời lượng một lượt, dùng để tính giờ kết thúc (F08)
    public int? Stock { get; set; }            // Chỉ sản phẩm: tồn kho
    public int LowStockThreshold { get; set; } = 10; // Tồn kho từ mức này trở xuống: hiện "Sắp hết hàng", báo Admin

    [StringLength(300)]
    public string ImageUrl { get; set; }

    [StringLength(2000)]
    public string Description { get; set; }

    public bool IsFeatured { get; set; }      // Hiện ở trang chủ (F19)
    public bool IsActive { get; set; } = true; // Ẩn/hiện mà không xóa (F13)
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<GroomerService> GroomerServices { get; set; } = new List<GroomerService>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    // ---- Các hàm tính toán dùng chung cho View và Service (không lưu vào CSDL) ----

    // Đang trong thời gian khuyến mãi hay không
    public bool IsOnSale(DateTime now) =>
        SalePrice.HasValue && SalePrice.Value < Price
        && (SaleStartAt == null || SaleStartAt <= now)
        && (SaleEndAt == null || now < SaleEndAt);

    // Giá đang áp dụng: giá khuyến mãi nếu còn hiệu lực, ngược lại là giá niêm yết
    public decimal CurrentPrice(DateTime now) => IsOnSale(now) ? SalePrice.Value : Price;

    // Phần trăm giảm, làm tròn đến số nguyên; 0 nếu không khuyến mãi
    public int DiscountPercent(DateTime now) =>
        IsOnSale(now) && Price > 0 ? (int)Math.Round((1 - SalePrice.Value / Price) * 100) : 0;

    // Sản phẩm còn hàng nhưng đã xuống mức cảnh báo
    public bool IsLowStock => Type == ItemType.SanPham && Stock.HasValue && Stock > 0 && Stock <= LowStockThreshold;
}

// Ảnh phụ của trang chi tiết (F05)
public class ProductImage
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; }

    [Required, StringLength(300)]
    public string Url { get; set; }

    public int SortOrder { get; set; }
}

// Quy tắc phụ thu cho dịch vụ có SurchargeMultiplier > 0 (F07, Admin chỉnh ở F13)
// - Quy tắc theo cân nặng: có MinKg, MaxKg, Coat; Species để trống
// - Quy tắc theo loài (ví dụ mèo +50.000 đ): chỉ có Species
public class SurchargeRule
{
    public int Id { get; set; }

    public PetSpecies? Species { get; set; }

    [Precision(5, 2)]
    public decimal? MinKg { get; set; }      // Từ (kg, tính cả mốc này)

    [Precision(5, 2)]
    public decimal? MaxKg { get; set; }      // Đến dưới (kg); để trống = không giới hạn trên

    public CoatLength? Coat { get; set; }

    [Precision(18, 0)]
    public decimal Amount { get; set; }      // Số tiền cộng thêm
}

// Banner, slider sự kiện và khuyến mãi trên trang chủ, Admin quản lý (Quy định V2 mục 7: Home)
public class Banner
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; }

    [StringLength(300)]
    public string Subtitle { get; set; }

    [Required, StringLength(300)]
    public string ImageUrl { get; set; }

    [StringLength(300)]
    public string LinkUrl { get; set; }       // Bấm vào banner thì đi đến đâu

    public DateTime? StartAt { get; set; }     // Tự hiện và tự ẩn theo thời gian, tránh banner sự kiện cũ còn sót
    public DateTime? EndAt { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

// Danh sách yêu thích của khách (Quy định V2 mục 7: wishlist)
public class WishlistItem
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.Now;
}

// Mặt hàng khách đã xem (Quy định V2 mục 7: sản phẩm đã xem); mỗi cặp khách - mặt hàng một dòng, cập nhật lần xem gần nhất
public class ProductView
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; }

    public DateTime ViewedAt { get; set; } = DateTime.Now;
}
