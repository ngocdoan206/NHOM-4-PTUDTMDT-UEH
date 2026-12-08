using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Bộ lọc và dữ liệu trang danh sách Dịch vụ & Sản phẩm (F13)
public class AdminProductListViewModel
{
    public ItemType? Type { get; set; }
    public string Keyword { get; set; }
    public string Status { get; set; } // "all", "active", "hidden", "lowstock"

    public int TotalCount { get; set; }
    public int ServiceCount { get; set; }
    public int ProductCount { get; set; }
    public int LowStockCount { get; set; }

    public List<AdminProductRowViewModel> Items { get; set; } = new();
}

public class AdminProductRowViewModel
{
    public int Id { get; set; }
    public string Sku { get; set; }
    public string Name { get; set; }
    public ItemType Type { get; set; }
    public string CategoryName { get; set; }
    public PetSpecies? Species { get; set; }
    public decimal Price { get; set; }
    public decimal CurrentPrice { get; set; }
    public bool IsOnSale { get; set; }
    public int DiscountPercent { get; set; }
    public bool IsPriceFrom { get; set; }
    public int SurchargeMultiplier { get; set; }
    public int? DurationMinutes { get; set; }
    public int? Stock { get; set; }
    public int LowStockThreshold { get; set; }
    public bool IsLowStock { get; set; }
    public string ImageUrl { get; set; }
    public bool IsActive { get; set; }
    public bool HasHistory { get; set; } // Đã phát sinh đơn hàng, lịch hẹn hoặc đánh giá
}

// Form Thêm / Chỉnh sửa Dịch vụ & Sản phẩm (F13)
public class AdminProductFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã SKU.")]
    [StringLength(20, ErrorMessage = "SKU tối đa 20 ký tự.")]
    [Display(Name = "Mã SKU")]
    public string Sku { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên mặt hàng.")]
    [StringLength(150, ErrorMessage = "Tên tối đa 150 ký tự.")]
    [Display(Name = "Tên dịch vụ / sản phẩm")]
    public string Name { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn loại mặt hàng.")]
    [Display(Name = "Loại mặt hàng")]
    public ItemType Type { get; set; } = ItemType.DichVu;

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    [Display(Name = "Danh mục")]
    public int CategoryId { get; set; }

    [Display(Name = "Loài áp dụng")]
    public PetSpecies? Species { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá gốc.")]
    [Range(0, 1000000000, ErrorMessage = "Giá gốc không được âm.")]
    [Display(Name = "Giá gốc (VNĐ)")]
    public decimal Price { get; set; }

    [Display(Name = "Hiển thị nhãn 'Giá từ...'")]
    public bool IsPriceFrom { get; set; }

    [Range(0, 1000000000, ErrorMessage = "Giá khuyến mãi không được âm.")]
    [Display(Name = "Giá khuyến mãi (VNĐ)")]
    public decimal? SalePrice { get; set; }

    [Display(Name = "Bắt đầu khuyến mãi")]
    public DateTime? SaleStartAt { get; set; }

    [Display(Name = "Kết thúc khuyến mãi")]
    public DateTime? SaleEndAt { get; set; }

    // Dành riêng cho Dịch vụ
    [Display(Name = "Thời lượng (phút)")]
    public int? DurationMinutes { get; set; }

    [Display(Name = "Quy tắc tính giá dịch vụ")]
    public int SurchargeMultiplier { get; set; } // 0: Cố định, 1: + Phụ thu x1, 2: Combo x2

    // Dành riêng cho Sản phẩm
    [Display(Name = "Số lượng tồn kho")]
    public int? Stock { get; set; }

    [Range(0, 100000, ErrorMessage = "Ngưỡng báo sắp hết không được âm.")]
    [Display(Name = "Ngưỡng báo sắp hết")]
    public int LowStockThreshold { get; set; } = 10;

    [StringLength(2000, ErrorMessage = "Mô tả tối đa 2000 ký tự.")]
    [Display(Name = "Mô tả chi tiết")]
    public string Description { get; set; }

    [Display(Name = "Nổi bật trên trang chủ")]
    public bool IsFeatured { get; set; }

    [Display(Name = "Đang hiển thị cho khách")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Ảnh đại diện")]
    public IFormFile ImageFile { get; set; }

    public string ExistingImageUrl { get; set; }

    // Dữ liệu dropdown & tham chiếu phụ thu SurchargeRule từ DB
    public List<CategoryOptionItem> Categories { get; set; } = new();
    public List<SurchargeRule> SurchargeRules { get; set; } = new();
}

public class CategoryOptionItem
{
    public int Id { get; set; }
    public string Name { get; set; }
    public ItemType Type { get; set; }
}