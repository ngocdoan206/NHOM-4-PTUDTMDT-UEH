using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PawCare.Web.Models;

// ViewModel màn hình quản lý danh sách Dịch vụ & Sản phẩm (F13)
public class AdminCatalogIndexViewModel
{
    public ItemType ActiveTab { get; set; } = ItemType.DichVu;
    public string Search { get; set; }
    public int? CategoryId { get; set; }
    public string StatusFilter { get; set; } // "all", "active", "hidden"

    public int ServiceCount { get; set; }
    public int ProductCount { get; set; }

    public List<SelectListItem> Categories { get; set; } = new();
    public List<AdminCatalogItemDto> Items { get; set; } = new();
}

// Dòng dữ liệu hiển thị trong bảng quản lý Admin
public class AdminCatalogItemDto
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public ItemType Type { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public PetSpecies? Species { get; set; }
    public string ImageUrl { get; set; }

    public decimal Price { get; set; }
    public bool IsPriceFrom { get; set; }
    public int SurchargeMultiplier { get; set; }
    public decimal? SalePrice { get; set; }
    public DateTime? SaleStartAt { get; set; }
    public DateTime? SaleEndAt { get; set; }
    public bool IsCurrentlyOnSale { get; set; }

    public int? DurationMinutes { get; set; }
    public int? Stock { get; set; }
    public int LowStockThreshold { get; set; }
    public bool IsLowStock { get; set; }

    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; }
}

// ViewModel biểu mẫu Thêm mới và Chỉnh sửa Dịch vụ / Sản phẩm (F13)
public class AdminCatalogFormViewModel
{
    public int Id { get; set; }
    public bool IsEdit => Id > 0;

    [Required(ErrorMessage = "Vui lòng chọn loại mặt hàng.")]
    public ItemType Type { get; set; } = ItemType.DichVu;

    [Required(ErrorMessage = "Vui lòng nhập mã SKU.")]
    [StringLength(20, ErrorMessage = "Mã SKU không được vượt quá 20 ký tự.")]
    public string Sku { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên dịch vụ hoặc sản phẩm.")]
    [StringLength(150, ErrorMessage = "Tên không được vượt quá 150 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục hợp lệ.")]
    public int CategoryId { get; set; }

    public PetSpecies? Species { get; set; }

    [StringLength(2000, ErrorMessage = "Mô tả không được vượt quá 2000 ký tự.")]
    public string Description { get; set; }

    // Đường dẫn ảnh hiện tại (giữ nguyên khi chỉnh sửa mà không chọn file mới)
    public string CurrentImageUrl { get; set; }

    // File ảnh đại diện tải lên từ máy
    public IFormFile ImageFile { get; set; }

    // Giá niêm yết (Sản phẩm) hoặc Giá cơ bản (Dịch vụ)
    [Required(ErrorMessage = "Vui lòng nhập giá bán / giá cơ bản.")]
    [Range(0, 100000000, ErrorMessage = "Giá phải lớn hơn hoặc bằng 0 ₫.")]
    public decimal Price { get; set; }

    // Khuyến mãi / Sale
    [Range(0, 100000000, ErrorMessage = "Giá giảm không được âm.")]
    public decimal? SalePrice { get; set; }
    public DateTime? SaleStartAt { get; set; }
    public DateTime? SaleEndAt { get; set; }

    // Quy tắc tính giá dành riêng cho Dịch vụ (tích hợp F07)
    public bool IsPriceFrom { get; set; }

    [Range(0, 5, ErrorMessage = "Hệ số phụ thu không hợp lệ.")]
    public int SurchargeMultiplier { get; set; } = 1;

    [Range(5, 600, ErrorMessage = "Thời lượng thực hiện phải từ 5 đến 600 phút.")]
    public int? DurationMinutes { get; set; } = 60;

    // Tồn kho dành riêng cho Sản phẩm
    [Range(0, 100000, ErrorMessage = "Số lượng tồn kho không được âm.")]
    public int? Stock { get; set; } = 20;

    [Range(0, 10000, ErrorMessage = "Ngưỡng cảnh báo tồn kho không được âm.")]
    public int LowStockThreshold { get; set; } = 10;

    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;

    public List<SelectListItem> ServiceCategories { get; set; } = new();
    public List<SelectListItem> ProductCategories { get; set; } = new();
}