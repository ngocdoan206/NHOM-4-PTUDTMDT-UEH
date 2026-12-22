using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Kết quả một thao tác trên giỏ: thành công hay không, kèm thông báo cho khách
public record CartResult(bool Ok, string Message);

// Giỏ hàng lưu trong bảng CartItems theo tài khoản, chỉ chứa sản phẩm (F09)
public class CartService(ApplicationDbContext db)
{
    public const int MaxQuantity = 99;
    public const int MaxSuggestions = 4;

    // Tổng số lượng các món trong giỏ, hiện trên header
    public Task<int> CountAsync(string userId) =>
        db.CartItems.Where(c => c.UserId == userId).SumAsync(c => c.Quantity);

    // Lấy giỏ hàng: giá, thành tiền và tạm tính đều tính ở máy chủ
    public async Task<CartViewModel> GetAsync(string userId)
    {
        var now = BookingRules.Now();
        var items = await db.CartItems
            .Include(c => c.Product)
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.AddedAt)
            .ToListAsync();

        var vm = new CartViewModel();
        foreach (var item in items)
        {
            var p = item.Product;
            var unavailable = !p.IsActive || p.Type != ItemType.SanPham;
            var stock = p.Stock ?? 0;
            vm.Lines.Add(new CartLineViewModel
            {
                ProductId = p.Id,
                Name = p.Name,
                ImageUrl = p.ImageUrl,
                UnitPrice = p.CurrentPrice(now),                 // Dùng hàm có sẵn trong Model
                OriginalPrice = p.IsOnSale(now) ? p.Price : null,
                Quantity = item.Quantity,
                Stock = stock,
                IsUnavailable = unavailable,
                IsOverStock = !unavailable && item.Quantity > stock
            });
        }
        vm.Subtotal = vm.Lines.Sum(l => l.LineTotal);
        vm.GoiY = await LoyaltyService.GoiYDonAsync(db, userId, vm.Subtotal);
        vm.MinShippingFee = await db.ShippingZones.MinAsync(z => (decimal?)z.Fee);
        vm.Suggestions = await GetSuggestionsAsync(items, now);
        return vm;
    }

    // Gợi ý tối đa 4 sản phẩm còn hàng, cùng loài (hoặc dùng chung) với các món trong giỏ và chưa có trong giỏ.
    // Giỏ trống thì gợi ý sản phẩm còn hàng bất kỳ để khách có chỗ bắt đầu.
    private async Task<List<CartSuggestionViewModel>> GetSuggestionsAsync(List<CartItem> items, DateTime now)
    {
        var inCartIds = items.Select(i => i.ProductId).ToList();
        var query = db.Products.Where(p =>
            p.IsActive && p.Type == ItemType.SanPham && p.Stock > 0 && !inCartIds.Contains(p.Id));

        var species = items.Select(i => i.Product.Species).Where(s => s != null).Distinct().ToList();
        if (items.Count > 0)
            query = query.Where(p => p.Species == null || species.Contains(p.Species));

        var products = await query
            .OrderByDescending(p => p.IsFeatured).ThenBy(p => p.Id)
            .Take(MaxSuggestions)
            .ToListAsync();

        return products.Select(p => new CartSuggestionViewModel
        {
            ProductId = p.Id,
            Name = p.Name,
            ImageUrl = p.ImageUrl,
            UnitPrice = p.CurrentPrice(now),
            OriginalPrice = p.IsOnSale(now) ? p.Price : null
        }).ToList();
    }

    // Thêm sản phẩm vào giỏ; đã có thì cộng dồn số lượng
    public async Task<CartResult> AddAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1 || quantity > MaxQuantity)
            return new(false, "Số lượng phải từ 1 đến 99.");

        var p = await db.Products.FindAsync(productId);
        if (p == null || !p.IsActive)
            return new(false, "Sản phẩm không tồn tại hoặc đã ngừng bán.");
        if (p.Type != ItemType.SanPham)
            return new(false, "Dịch vụ không thêm vào giỏ được, vui lòng dùng chức năng Đặt lịch.");

        var item = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
        var newQty = (item?.Quantity ?? 0) + quantity;
        if (newQty > MaxQuantity)
            return new(false, "Mỗi sản phẩm tối đa 99 trong giỏ.");
        if (newQty > (p.Stock ?? 0))
            return new(false, $"Chỉ còn {p.Stock ?? 0} sản phẩm trong kho.");

        if (item == null)
            db.CartItems.Add(new CartItem { UserId = userId, ProductId = productId, Quantity = newQty });
        else
            item.Quantity = newQty;

        await db.SaveChangesAsync();
        return new(true, $"Đã thêm \"{p.Name}\" vào giỏ hàng.");
    }

    // Đặt lại số lượng một dòng (0 xóa dòng, 1–99 và không vượt tồn kho)
    public async Task<CartResult> UpdateAsync(string userId, int productId, int quantity)
    {
        var item = await db.CartItems.Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
        if (item == null)
            return new(false, "Sản phẩm không có trong giỏ.");

        if (quantity < 0)
            return new(false, "Số lượng phải từ 1 đến 99.");

        if (quantity == 0)
        {
            db.CartItems.Remove(item);
            await db.SaveChangesAsync();
            return new(true, "Đã xóa sản phẩm khỏi giỏ.");
        }

        if (quantity > (item.Product.Stock ?? 0))
        {
            item.Quantity = 1;
            await db.SaveChangesAsync();
            var stock = item.Product.Stock ?? 0;
            return new(false, $"Quá số lượng tồn kho, còn {stock} sản phẩm.");
        }

        if (quantity > MaxQuantity)
            return new(false, "Mỗi sản phẩm tối đa 99 trong giỏ.");

        item.Quantity = quantity;
        await db.SaveChangesAsync();
        return new(true, "Đã cập nhật số lượng.");
    }

    // Xóa một dòng khỏi giỏ
    public async Task<CartResult> RemoveAsync(string userId, int productId)
    {
        var item = await db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
        if (item == null)
            return new(false, "Sản phẩm không có trong giỏ.");

        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        return new(true, "Đã xóa sản phẩm khỏi giỏ.");
    }
}
