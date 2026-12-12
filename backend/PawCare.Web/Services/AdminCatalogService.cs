using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface IAdminCatalogService
{
    Task<AdminProductListViewModel> GetListAsync(ItemType? type, string keyword, string status);
    Task<AdminProductFormViewModel> BuildFormAsync(int? id, ItemType? defaultType = null);
    Task<(bool Success, string ErrorField, string Message)> SaveAsync(AdminProductFormViewModel model);
    Task<(bool Success, string Message)> ToggleActiveAsync(int id);
    Task<(bool Success, string Message)> DeleteAsync(int id);
}

public class AdminCatalogService(ApplicationDbContext db, IWebHostEnvironment env) : IAdminCatalogService
{
    private const long MaxImageBytes = 2 * 1024 * 1024; // Tối đa 2 MB
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    // Lấy danh sách dịch vụ & sản phẩm kèm bộ lọc và thống kê nhanh
    public async Task<AdminProductListViewModel> GetListAsync(ItemType? type, string keyword, string status)
    {
        var now = PawCare.Web.Services.BookingRules.Now();
        var allItems = await db.Products
            .Include(p => p.Category)
            .AsNoTracking()
            .ToListAsync();

        // Kiểm tra các mặt hàng đã có lịch sử giao dịch/đánh giá để quyết định cho phép Xóa hay chỉ Ẩn
        var orderProductIds = await db.OrderItems.Select(o => o.ProductId).Distinct().ToListAsync();
        var appointmentServiceIds = await db.Appointments.Select(a => a.ServiceId).Distinct().ToListAsync();
        var reviewProductIds = await db.Reviews.Select(r => r.ProductId).Distinct().ToListAsync();
        var usedIds = orderProductIds.Concat(appointmentServiceIds).Concat(reviewProductIds).ToHashSet();

        var query = allItems.AsEnumerable();

        if (type.HasValue)
            query = query.Where(p => p.Type == type.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(p =>
                p.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(kw, StringComparison.OrdinalIgnoreCase));
        }

        status = string.IsNullOrWhiteSpace(status) ? "all" : status.Trim().ToLowerInvariant();
        query = status switch
        {
            "active" => query.Where(p => p.IsActive),
            "hidden" => query.Where(p => !p.IsActive),
            "lowstock" => query.Where(p => p.IsLowStock || (p.Type == ItemType.SanPham && (p.Stock ?? 0) == 0)),
            _ => query
        };

        var rows = query
            .OrderByDescending(p => p.CreatedAt)
            .ThenBy(p => p.Sku)
            .Select(p => new AdminProductRowViewModel
            {
                Id = p.Id,
                Sku = p.Sku,
                Name = p.Name,
                Type = p.Type,
                CategoryName = p.Category != null ? p.Category.Name : "—",
                Species = p.Species,
                Price = p.Price,
                CurrentPrice = p.CurrentPrice(now),
                IsOnSale = p.IsOnSale(now),
                DiscountPercent = p.DiscountPercent(now),
                IsPriceFrom = p.IsPriceFrom,
                SurchargeMultiplier = p.SurchargeMultiplier,
                DurationMinutes = p.DurationMinutes,
                Stock = p.Stock,
                LowStockThreshold = p.LowStockThreshold,
                IsLowStock = p.IsLowStock,
                ImageUrl = p.ImageUrl,
                IsActive = p.IsActive,
                HasHistory = usedIds.Contains(p.Id)
            })
            .ToList();

        return new AdminProductListViewModel
        {
            Type = type,
            Keyword = keyword,
            Status = status,
            TotalCount = allItems.Count,
            ServiceCount = allItems.Count(p => p.Type == ItemType.DichVu),
            ProductCount = allItems.Count(p => p.Type == ItemType.SanPham),
            LowStockCount = allItems.Count(p => p.IsLowStock),
            ScopeActiveCount = allItems.Count(p => (!type.HasValue || p.Type == type.Value) && p.IsActive),
            ScopeHiddenCount = allItems.Count(p => (!type.HasValue || p.Type == type.Value) && !p.IsActive),
            ScopeLowStockCount = allItems.Count(p => (!type.HasValue || p.Type == type.Value) && (p.IsLowStock || (p.Type == ItemType.SanPham && (p.Stock ?? 0) == 0))),
            Items = rows
        };
    }

    // Chuẩn bị dữ liệu cho form Thêm mới / Chỉnh sửa
    public async Task<AdminProductFormViewModel> BuildFormAsync(int? id, ItemType? defaultType = null)
    {
        var categories = await db.Categories
            .Include(c => c.Parent)
            .OrderBy(c => c.Type)
            .ThenBy(c => c.SortOrder)
            .Select(c => new CategoryOptionItem
            {
                Id = c.Id,
                Name = c.Parent != null ? $"{c.Parent.Name} — {c.Name}" : c.Name,
                Type = c.Type
            })
            .ToListAsync();

        var surchargeRules = await db.SurchargeRules
            .OrderBy(r => r.Species)
            .ThenBy(r => r.MinKg)
            .ThenBy(r => r.Coat)
            .ToListAsync();

        if (!id.HasValue)
        {
            var initialType = defaultType ?? ItemType.DichVu;
            return new AdminProductFormViewModel
            {
                Type = initialType,
                DurationMinutes = initialType == ItemType.DichVu ? 60 : null,
                SurchargeMultiplier = initialType == ItemType.DichVu ? 1 : 0,
                Stock = initialType == ItemType.SanPham ? 20 : null,
                LowStockThreshold = 10,
                IsActive = true,
                Categories = categories,
                SurchargeRules = surchargeRules
            };
        }

        var entity = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id.Value);
        if (entity == null) return null;

        return new AdminProductFormViewModel
        {
            Id = entity.Id,
            Sku = entity.Sku,
            Name = entity.Name,
            Type = entity.Type,
            CategoryId = entity.CategoryId,
            Species = entity.Species,
            Price = entity.Price,
            IsPriceFrom = entity.IsPriceFrom,
            SalePrice = entity.SalePrice,
            SaleStartAt = entity.SaleStartAt,
            SaleEndAt = entity.SaleEndAt,
            DurationMinutes = entity.DurationMinutes,
            SurchargeMultiplier = entity.SurchargeMultiplier,
            Stock = entity.Stock,
            LowStockThreshold = entity.LowStockThreshold,
            Description = entity.Description,
            IsFeatured = entity.IsFeatured,
            IsActive = entity.IsActive,
            ExistingImageUrl = entity.ImageUrl,
            Categories = categories,
            SurchargeRules = surchargeRules
        };
    }

    // Lưu mới hoặc cập nhật mặt hàng kèm đầy đủ validation phía máy chủ
    public async Task<(bool Success, string ErrorField, string Message)> SaveAsync(AdminProductFormViewModel model)
    {
        var sku = (model.Sku ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(sku))
            return (false, nameof(model.Sku), "Mã SKU không được để trống.");

        // 1. Kiểm tra trùng SKU (không phân biệt hoa/thường)
        var duplicateSku = await db.Products.AnyAsync(p =>
            p.Sku.ToLower() == sku.ToLower() && (!model.Id.HasValue || p.Id != model.Id.Value));
        if (duplicateSku)
            return (false, nameof(model.Sku), $"Mã SKU '{sku}' đã tồn tại trong hệ thống.");

        // 2. Kiểm tra danh mục tồn tại và đúng nhóm Dịch vụ / Sản phẩm
        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == model.CategoryId);
        if (category == null)
            return (false, nameof(model.CategoryId), "Danh mục không hợp lệ.");

        if (category.Type != model.Type)
        {
            var expectedLabel = model.Type == ItemType.DichVu ? "Dịch vụ" : "Sản phẩm";
            return (false, nameof(model.CategoryId), $"Danh mục '{category.Name}' không thuộc nhóm {expectedLabel}.");
        }

        // 3. Kiểm tra giá gốc & khuyến mãi
        if (model.Price < 0)
            return (false, nameof(model.Price), "Giá gốc không được âm.");

        if (model.SalePrice.HasValue)
        {
            if (model.SalePrice.Value < 0)
                return (false, nameof(model.SalePrice), "Giá khuyến mãi không được âm.");
            if (model.SalePrice.Value >= model.Price)
                return (false, nameof(model.SalePrice), "Giá khuyến mãi phải nhỏ hơn giá gốc.");
        }

        if (model.SaleStartAt.HasValue && model.SaleEndAt.HasValue && model.SaleEndAt.Value <= model.SaleStartAt.Value)
            return (false, nameof(model.SaleEndAt), "Thời gian kết thúc khuyến mãi phải sau thời gian bắt đầu.");

        // 4. Kiểm tra nghiệp vụ riêng của Dịch vụ hoặc Sản phẩm
        if (model.Type == ItemType.DichVu)
        {
            if (!model.DurationMinutes.HasValue || model.DurationMinutes.Value <= 0 || model.DurationMinutes.Value % 15 != 0)
                return (false, nameof(model.DurationMinutes), "Thời lượng dịch vụ phải lớn hơn 0 và là bội số của 15 phút (ví dụ: 15, 30, 45, 60...).");

            if (model.SurchargeMultiplier is < 0 or > 2)
                return (false, nameof(model.SurchargeMultiplier), "Quy tắc tính giá dịch vụ không hợp lệ (chỉ nhận 0, 1 hoặc 2).");
        }
        else
        {
            if (!model.Stock.HasValue || model.Stock.Value < 0)
                return (false, nameof(model.Stock), "Số lượng tồn kho sản phẩm không được âm.");

            if (model.LowStockThreshold < 0)
                return (false, nameof(model.LowStockThreshold), "Ngưỡng báo sắp hết hàng không được âm.");
        }

        // 5. Kiểm tra và lưu ảnh đại diện (bắt buộc khi thêm mới)
        Product entity;
        if (model.Id.HasValue)
        {
            entity = await db.Products.FirstOrDefaultAsync(p => p.Id == model.Id.Value);
            if (entity == null)
                return (false, string.Empty, "Không tìm thấy mặt hàng cần cập nhật.");
        }
        else
        {
            if (model.ImageFile == null || model.ImageFile.Length == 0)
                return (false, nameof(model.ImageFile), "Vui lòng tải lên ảnh đại diện khi thêm mặt hàng mới.");

            entity = new Product { CreatedAt = PawCare.Web.Services.BookingRules.Now() };
            db.Products.Add(entity);
        }

        string oldImageUrl = entity.ImageUrl;
        string newImageUrl = null;

        if (model.ImageFile != null && model.ImageFile.Length > 0)
        {
            var uploadResult = await SaveValidatedImageAsync(model.ImageFile);
            if (!uploadResult.Success)
                return (false, nameof(model.ImageFile), uploadResult.Message);

            newImageUrl = uploadResult.Url;
        }

        // 6. Gán dữ liệu đã chuẩn hóa
        entity.Sku = sku;
        entity.Name = model.Name.Trim();
        entity.Type = model.Type;
        entity.CategoryId = model.CategoryId;
        entity.Species = model.Species;
        entity.Price = model.Price;
        entity.IsPriceFrom = model.Type == ItemType.DichVu && model.IsPriceFrom;
        entity.SalePrice = model.SalePrice;
        entity.SaleStartAt = model.SalePrice.HasValue ? model.SaleStartAt : null;
        entity.SaleEndAt = model.SalePrice.HasValue ? model.SaleEndAt : null;
        entity.Description = model.Description?.Trim();
        entity.IsFeatured = model.IsFeatured;
        entity.IsActive = model.IsActive;

        if (model.Type == ItemType.DichVu)
        {
            entity.DurationMinutes = model.DurationMinutes;
            entity.SurchargeMultiplier = model.SurchargeMultiplier;
            entity.Stock = null;
        }
        else
        {
            entity.DurationMinutes = null;
            entity.SurchargeMultiplier = 0;
            entity.Stock = model.Stock;
            entity.LowStockThreshold = model.LowStockThreshold;
        }

        if (!string.IsNullOrEmpty(newImageUrl))
            entity.ImageUrl = newImageUrl;

        await db.SaveChangesAsync();

        // Xóa file ảnh cũ an toàn nếu nằm trong thư mục uploads/products và không còn mặt hàng nào dùng chung
        if (!string.IsNullOrEmpty(newImageUrl) && !string.IsNullOrEmpty(oldImageUrl) && oldImageUrl != newImageUrl)
            await TryDeleteUnusedUploadedFileAsync(oldImageUrl);

        return (true, string.Empty, model.Id.HasValue ? "Đã cập nhật mặt hàng thành công." : "Đã thêm mặt hàng mới thành công.");
    }

    // Ẩn / Hiện mặt hàng (Soft toggle qua IsActive, giữ nguyên lịch sử)
    public async Task<(bool Success, string Message)> ToggleActiveAsync(int id)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product == null)
            return (false, "Không tìm thấy mặt hàng.");

        product.IsActive = !product.IsActive;
        await db.SaveChangesAsync();

        var stateText = product.IsActive ? "đã được hiển thị lại" : "đã được ẩn khỏi trang khách hàng";
        return (true, $"Mặt hàng '{product.Name}' ({product.Sku}) {stateText}.");
    }

    // Xóa có điều kiện: chỉ xóa khi chưa có đơn hàng, lịch hẹn hoặc đánh giá; ngược lại yêu cầu dùng nút Ẩn
    public async Task<(bool Success, string Message)> DeleteAsync(int id)
    {
        var product = await db.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
            return (false, "Không tìm thấy mặt hàng.");

        var hasOrders = await db.OrderItems.AnyAsync(o => o.ProductId == id);
        var hasAppointments = await db.Appointments.AnyAsync(a => a.ServiceId == id);
        var hasReviews = await db.Reviews.AnyAsync(r => r.ProductId == id);

        if (hasOrders || hasAppointments || hasReviews)
        {
            return (false,
                $"Không thể xóa '{product.Name}' ({product.Sku}) vì đã phát sinh đơn hàng, lịch hẹn hoặc đánh giá. Vui lòng dùng nút 'Ẩn' để ngừng kinh doanh mà vẫn giữ lịch sử.");
        }

        // Xóa các liên kết phụ trợ không phải lịch sử giao dịch (do DeleteBehavior.Restrict)
        var groomerLinks = await db.GroomerServices.Where(gs => gs.ProductId == id).ToListAsync();
        var wishlists = await db.WishlistItems.Where(w => w.ProductId == id).ToListAsync();
        var views = await db.ProductViews.Where(v => v.ProductId == id).ToListAsync();
        var cartItems = await db.CartItems.Where(c => c.ProductId == id).ToListAsync();

        db.GroomerServices.RemoveRange(groomerLinks);
        db.WishlistItems.RemoveRange(wishlists);
        db.ProductViews.RemoveRange(views);
        db.CartItems.RemoveRange(cartItems);
        db.ProductImages.RemoveRange(product.Images);

        var imageUrl = product.ImageUrl;
        db.Products.Remove(product);
        await db.SaveChangesAsync();

        if (!string.IsNullOrEmpty(imageUrl))
            await TryDeleteUnusedUploadedFileAsync(imageUrl);

        return (true, $"Đã xóa vĩnh viễn mặt hàng '{product.Name}' ({product.Sku}) chưa có giao dịch.");
    }

    // Kiểm tra phần mở rộng, dung lượng <= 2MB và chữ ký byte (magic bytes) thực tế của file ảnh
    private async Task<(bool Success, string Url, string Message)> SaveValidatedImageAsync(IFormFile file)
    {
        if (file.Length > MaxImageBytes)
            return (false, null, "Dung lượng ảnh vượt quá giới hạn 2 MB.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            return (false, null, "Chỉ chấp nhận định dạng ảnh JPG, PNG hoặc WEBP.");

        // Đọc 12 byte đầu để kiểm tra magic bytes (chống đổi đuôi file giả ảnh)
        byte[] header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            int bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (bytesRead < 4 || !HasValidImageSignature(header, bytesRead, ext))
                return (false, null, "Nội dung file không khớp định dạng ảnh hợp lệ (JPG, PNG, WEBP).");
        }

        var normalizedExt = ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ? ".jpg" : ext.ToLowerInvariant();
        var uploadFolder = Path.Combine(env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(uploadFolder);

        var uniqueFileName = $"{Guid.NewGuid():N}{normalizedExt}";
        var fullPath = Path.Combine(uploadFolder, uniqueFileName);

        await using (var output = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(output);
        }

        return (true, $"/uploads/products/{uniqueFileName}", null);
    }

    private static bool HasValidImageSignature(byte[] b, int length, string ext)
    {
        // JPEG: FF D8 FF
        bool isJpeg = length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        bool isPng = length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47
                     && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A;
        // WEBP: "RIFF" (0..3) + "WEBP" (8..11)
        bool isWebp = length >= 12
                      && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46
                      && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50;

        if (ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            return isJpeg;
        if (ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
            return isPng;
        if (ext.Equals(".webp", StringComparison.OrdinalIgnoreCase))
            return isWebp;

        return false;
    }

    private async Task TryDeleteUnusedUploadedFileAsync(string relativeUrl)
    {
        // Chỉ xóa file nằm trong /uploads/products/ (không đụng vào ảnh seed /images/...)
        if (!relativeUrl.StartsWith("/uploads/products/", StringComparison.OrdinalIgnoreCase))
            return;

        bool stillReferenced = await db.Products.AnyAsync(p => p.ImageUrl == relativeUrl);
        if (stillReferenced) return;

        var fileName = Path.GetFileName(relativeUrl);
        var fullPath = Path.Combine(env.WebRootPath, "uploads", "products", fileName);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }
}