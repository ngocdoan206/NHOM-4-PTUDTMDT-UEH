using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

public interface IAdminCatalogService
{
    Task<AdminCatalogIndexViewModel> GetCatalogListAsync(ItemType tab, string search, int? categoryId, string status);
    Task<AdminCatalogFormViewModel> GetCreateFormAsync(ItemType defaultType);
    Task<AdminCatalogFormViewModel> GetEditFormAsync(int id);
    Task PopulateCategoriesAsync(AdminCatalogFormViewModel vm);
    Task<(bool Success, string ErrorField, string Message, int ItemId)> SaveItemAsync(AdminCatalogFormViewModel vm);
    Task<(bool Success, string Message, bool NewStatus)> ToggleActiveStatusAsync(int id);
}

// Dịch vụ nghiệp vụ Quản lý Dịch vụ & Sản phẩm cho Admin (F13)
public class AdminCatalogService(ApplicationDbContext db, IWebHostEnvironment env) : IAdminCatalogService
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png", "image/webp"];
    private const long MaxImageBytes = 5 * 1024 * 1024; // Giới hạn 5MB

    public async Task<AdminCatalogIndexViewModel> GetCatalogListAsync(ItemType tab, string search, int? categoryId, string status)
    {
        var now = DateTime.Now;
        status = string.IsNullOrWhiteSpace(status) ? "all" : status.Trim().ToLowerInvariant();

        // Đếm tổng số lượng theo từng tab để hiển thị badge
        var serviceCount = await db.Products.CountAsync(p => p.Type == ItemType.DichVu);
        var productCount = await db.Products.CountAsync(p => p.Type == ItemType.SanPham);

        var query = db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.Type == tab);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var kw = search.Trim();
            query = query.Where(p => p.Name.Contains(kw) || p.Sku.Contains(kw));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (status == "active")
            query = query.Where(p => p.IsActive);
        else if (status == "hidden")
            query = query.Where(p => !p.IsActive);

        var rawItems = await query
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Category.SortOrder)
            .ThenByDescending(p => p.Id)
            .ToListAsync();

        var items = rawItems.Select(p => new AdminCatalogItemDto
        {
            Id = p.Id,
            Sku = p.Sku,
            Name = p.Name,
            Type = p.Type,
            CategoryName = p.Category?.Name ?? "Chưa phân loại",
            Species = p.Species,
            ImageUrl = p.ImageUrl,
            Price = p.Price,
            IsPriceFrom = p.IsPriceFrom,
            SurchargeMultiplier = p.SurchargeMultiplier,
            SalePrice = p.SalePrice,
            SaleStartAt = p.SaleStartAt,
            SaleEndAt = p.SaleEndAt,
            IsCurrentlyOnSale = p.IsOnSale(now),
            DurationMinutes = p.DurationMinutes,
            Stock = p.Stock,
            LowStockThreshold = p.LowStockThreshold,
            IsLowStock = p.IsLowStock,
            IsFeatured = p.IsFeatured,
            IsActive = p.IsActive
        }).ToList();

        var categories = await GetCategorySelectListAsync(tab, categoryId);

        return new AdminCatalogIndexViewModel
        {
            ActiveTab = tab,
            Search = search,
            CategoryId = categoryId,
            StatusFilter = status,
            ServiceCount = serviceCount,
            ProductCount = productCount,
            Categories = categories,
            Items = items
        };
    }

    public async Task<AdminCatalogFormViewModel> GetCreateFormAsync(ItemType defaultType)
    {
        var vm = new AdminCatalogFormViewModel
        {
            Type = defaultType,
            IsActive = true,
            SurchargeMultiplier = defaultType == ItemType.DichVu ? 1 : 0,
            IsPriceFrom = defaultType == ItemType.DichVu,
            DurationMinutes = defaultType == ItemType.DichVu ? 60 : null,
            Stock = defaultType == ItemType.SanPham ? 20 : null,
            LowStockThreshold = 10
        };

        await PopulateCategoriesAsync(vm);
        return vm;
    }

    public async Task<AdminCatalogFormViewModel> GetEditFormAsync(int id)
    {
        var entity = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null) return null;

        var vm = new AdminCatalogFormViewModel
        {
            Id = entity.Id,
            Type = entity.Type,
            Sku = entity.Sku,
            Name = entity.Name,
            CategoryId = entity.CategoryId,
            Species = entity.Species,
            Description = entity.Description,
            CurrentImageUrl = entity.ImageUrl,
            Price = entity.Price,
            SalePrice = entity.SalePrice,
            SaleStartAt = entity.SaleStartAt,
            SaleEndAt = entity.SaleEndAt,
            IsPriceFrom = entity.IsPriceFrom,
            SurchargeMultiplier = entity.SurchargeMultiplier,
            DurationMinutes = entity.DurationMinutes,
            Stock = entity.Stock,
            LowStockThreshold = entity.LowStockThreshold,
            IsFeatured = entity.IsFeatured,
            IsActive = entity.IsActive
        };

        await PopulateCategoriesAsync(vm);
        return vm;
    }

    public async Task PopulateCategoriesAsync(AdminCatalogFormViewModel vm)
    {
        vm.ServiceCategories = await GetCategorySelectListAsync(ItemType.DichVu, vm.Type == ItemType.DichVu ? vm.CategoryId : null);
        vm.ProductCategories = await GetCategorySelectListAsync(ItemType.SanPham, vm.Type == ItemType.SanPham ? vm.CategoryId : null);
    }

    public async Task<(bool Success, string ErrorField, string Message, int ItemId)> SaveItemAsync(AdminCatalogFormViewModel vm)
    {
        var normalizedSku = (vm.Sku ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedSku))
            return (false, nameof(vm.Sku), "Vui lòng nhập mã SKU.", 0);

        // 1. Kiểm tra trùng mã SKU (ràng buộc Unique trong CSDL)
        var duplicateSku = await db.Products.AnyAsync(p => p.Sku == normalizedSku && p.Id != vm.Id);
        if (duplicateSku)
            return (false, nameof(vm.Sku), $"Mã SKU \"{normalizedSku}\" đã tồn tại trong hệ thống.", 0);

        // 2. Kiểm tra danh mục có tồn tại và khớp loại (Dịch vụ / Sản phẩm) không
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == vm.CategoryId);
        if (category == null)
            return (false, nameof(vm.CategoryId), "Danh mục được chọn không tồn tại.", 0);

        if (category.Type != vm.Type)
            return (false, nameof(vm.CategoryId), "Danh mục không khớp với loại mặt hàng đã chọn.", 0);

        // 3. Kiểm tra quy tắc giá giảm & thời gian Sale
        if (vm.SalePrice.HasValue)
        {
            if (vm.SalePrice.Value < 0)
                return (false, nameof(vm.SalePrice), "Giá giảm không được là số âm.", 0);

            if (vm.SalePrice.Value >= vm.Price)
                return (false, nameof(vm.SalePrice), "Giá giảm phải nhỏ hơn giá niêm yết / giá cơ bản.", 0);
        }

        if (vm.SaleStartAt.HasValue && vm.SaleEndAt.HasValue && vm.SaleStartAt.Value >= vm.SaleEndAt.Value)
        {
            return (false, nameof(vm.SaleEndAt), "Thời gian kết thúc khuyến mãi phải sau thời gian bắt đầu.", 0);
        }

        // Nếu nhập ngày sale mà chưa nhập giá sale -> báo lỗi rõ ràng
        if ((vm.SaleStartAt.HasValue || vm.SaleEndAt.HasValue) && !vm.SalePrice.HasValue)
        {
            return (false, nameof(vm.SalePrice), "Vui lòng nhập giá giảm khi thiết lập thời gian khuyến mãi.", 0);
        }

        // 4. Kiểm tra thông số đặc thù theo loại mặt hàng
        if (vm.Type == ItemType.DichVu)
        {
            if (!vm.DurationMinutes.HasValue || vm.DurationMinutes.Value < 5)
                return (false, nameof(vm.DurationMinutes), "Vui lòng nhập thời lượng thực hiện dịch vụ (tối thiểu 5 phút).", 0);
        }
        else
        {
            if (!vm.Stock.HasValue || vm.Stock.Value < 0)
                return (false, nameof(vm.Stock), "Vui lòng nhập số lượng tồn kho hợp lệ (từ 0 trở lên).", 0);
        }

        // 5. Kiểm tra & lưu file ảnh đại diện (nếu Admin có chọn ảnh mới)
        string savedImageUrl = vm.CurrentImageUrl;
        if (vm.ImageFile != null && vm.ImageFile.Length > 0)
        {
            var uploadResult = await SaveUploadedImageAsync(vm.ImageFile, vm.Type, normalizedSku);
            if (!uploadResult.Success)
                return (false, nameof(vm.ImageFile), uploadResult.Message, 0);

            savedImageUrl = uploadResult.ImageUrl;
        }
        else if (!vm.IsEdit && string.IsNullOrWhiteSpace(savedImageUrl))
        {
            return (false, nameof(vm.ImageFile), "Vui lòng tải lên ảnh đại diện cho mặt hàng mới.", 0);
        }

        // 6. Lưu vào SQL Server (Thêm mới hoặc Cập nhật)
        Product entity;
        if (vm.IsEdit)
        {
            entity = await db.Products.FirstOrDefaultAsync(p => p.Id == vm.Id);
            if (entity == null)
                return (false, string.Empty, "Không tìm thấy dữ liệu cần chỉnh sửa.", 0);
        }
        else
        {
            entity = new Product
            {
                CreatedAt = DateTime.Now
            };
            db.Products.Add(entity);
        }

        entity.Sku = normalizedSku;
        entity.Name = vm.Name.Trim();
        entity.Type = vm.Type;
        entity.CategoryId = vm.CategoryId;
        entity.Species = vm.Species;
        entity.Description = vm.Description?.Trim();
        entity.ImageUrl = savedImageUrl;
        entity.Price = vm.Price;
        entity.SalePrice = vm.SalePrice;
        entity.SaleStartAt = vm.SalePrice.HasValue ? vm.SaleStartAt : null;
        entity.SaleEndAt = vm.SalePrice.HasValue ? vm.SaleEndAt : null;
        entity.IsFeatured = vm.IsFeatured;
        entity.IsActive = vm.IsActive;

        if (vm.Type == ItemType.DichVu)
        {
            // Thiết lập quy tắc tính giá cơ bản cho dịch vụ (tương thích F07)
            entity.IsPriceFrom = vm.SurchargeMultiplier > 0 && vm.IsPriceFrom;
            entity.SurchargeMultiplier = vm.SurchargeMultiplier;
            entity.DurationMinutes = vm.DurationMinutes;
            entity.Stock = null;
        }
        else
        {
            // Sản phẩm vật lý không áp dụng phụ thu grooming
            entity.IsPriceFrom = false;
            entity.SurchargeMultiplier = 0;
            entity.DurationMinutes = null;
            entity.Stock = vm.Stock ?? 0;
            entity.LowStockThreshold = vm.LowStockThreshold;
        }

        await db.SaveChangesAsync();

        var label = vm.Type == ItemType.DichVu ? "dịch vụ" : "sản phẩm";
        var actionText = vm.IsEdit ? "Cập nhật" : "Thêm mới";
        return (true, string.Empty, $"{actionText} {label} \"{entity.Name}\" thành công.", entity.Id);
    }

    public async Task<(bool Success, string Message, bool NewStatus)> ToggleActiveStatusAsync(int id)
    {
        var entity = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null)
            return (false, "Không tìm thấy dịch vụ hoặc sản phẩm.", false);

        // Xóa mềm / kích hoạt lại: chỉ cập nhật IsActive, tuyệt đối không DELETE bản ghi
        entity.IsActive = !entity.IsActive;
        await db.SaveChangesAsync();

        var stateText = entity.IsActive ? "đang hiển thị" : "đã ẩn";
        return (true, $"Đã chuyển \"{entity.Name}\" sang trạng thái {stateText}.", entity.IsActive);
    }

    private async Task<List<SelectListItem>> GetCategorySelectListAsync(ItemType type, int? selectedId)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .Include(c => c.Parent)
            .Where(c => c.Type == type)
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();

        return categories.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = c.Parent != null ? $"{c.Parent.Name} – {c.Name}" : c.Name,
            Selected = selectedId.HasValue && c.Id == selectedId.Value
        }).ToList();
    }

    // Lưu ảnh an toàn vào wwwroot/images/services hoặc wwwroot/images/products
    private async Task<(bool Success, string ImageUrl, string Message)> SaveUploadedImageAsync(IFormFile file, ItemType type, string sku)
    {
        if (file.Length > MaxImageBytes)
            return (false, null, "Dung lượng ảnh vượt quá giới hạn 5 MB.");

        var ext = Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            return (false, null, "Chỉ chấp nhận định dạng ảnh JPG, JPEG, PNG hoặc WEBP.");

        var contentType = file.ContentType?.ToLowerInvariant();
        if (string.IsNullOrEmpty(contentType) || !AllowedContentTypes.Contains(contentType))
            return (false, null, "Tệp tải lên không phải hình ảnh hợp lệ.");

        // Kiểm tra chữ ký byte đầu file (Magic Bytes) để chặn file giả mạo đuôi .jpg
        if (!await HasValidImageSignatureAsync(file))
            return (false, null, "Nội dung tệp ảnh không hợp lệ hoặc bị hỏng.");

        var subFolder = type == ItemType.DichVu ? "services" : "products";
        var uploadDir = Path.Combine(env.WebRootPath, "images", subFolder);
        Directory.CreateDirectory(uploadDir);

        // Tạo tên file an toàn, không trùng lặp với ảnh của sản phẩm/dịch vụ khác
        var safeSku = new string(sku.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c == '-').ToArray());
        if (string.IsNullOrEmpty(safeSku)) safeSku = "item";
        var fileName = $"{safeSku}-{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadDir, fileName);

        try
        {
            await using var stream = new FileStream(fullPath, FileMode.CreateNew);
            await file.CopyToAsync(stream);
        }
        catch
        {
            return (false, null, "Không thể lưu tệp ảnh lên máy chủ. Vui lòng thử lại.");
        }

        // Trả về đường dẫn chuẩn tương thích với F04, F05, F19 và seed data
        return (true, $"/images/{subFolder}/{fileName}", string.Empty);
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file)
    {
        if (file.Length < 12) return false;
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, 12));
        if (bytesRead < 12) return false;

        // JPEG: FF D8 FF
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return true;

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return true;

        // WEBP: "RIFF" .... "WEBP"
        if (header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
            header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            return true;

        return false;
    }
}