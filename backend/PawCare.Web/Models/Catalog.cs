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

    public int? DurationMinutes { get; set; } // Chỉ dịch vụ: thời lượng một lượt, dùng để tính giờ kết thúc (F08)
    public int? Stock { get; set; }            // Chỉ sản phẩm: tồn kho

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
