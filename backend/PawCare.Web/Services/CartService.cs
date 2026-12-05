using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public sealed record AddToCartResult(bool Succeeded, string Message);

public interface ICartService
{
    Task<CartViewModel> GetCartAsync(string userId, CancellationToken cancellationToken = default);
    Task<AddToCartResult> AddProductAsync(string userId, int productId, int quantity, CancellationToken cancellationToken = default);
    Task RemoveItemAsync(string userId, int cartItemId, CancellationToken cancellationToken = default);
}

public class CartService(ApplicationDbContext db, TimeProvider timeProvider) : ICartService
{
    public async Task<CartViewModel> GetCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetLocalNow().DateTime;
        var cartItems = await db.CartItems.AsNoTracking()
            .Include(item => item.Product)
            .Where(item => item.UserId == userId)
            .OrderBy(item => item.AddedAt)
            .ToListAsync(cancellationToken);

        var lines = cartItems.Select(item =>
        {
            var product = item.Product;
            var unitPrice = product.CurrentPrice(now);
            return new CartLineViewModel
            {
                CartItemId = item.Id,
                ProductId = product.Id,
                Name = product.Name,
                ImageUrl = product.ImageUrl,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                LineTotal = unitPrice * item.Quantity,
                IsAvailable = product.IsActive && product.Type == ItemType.SanPham && product.Stock.GetValueOrDefault() > 0
            };
        }).ToList();

        return new CartViewModel { Items = lines, Total = lines.Where(item => item.IsAvailable).Sum(item => item.LineTotal) };
    }

    public async Task<AddToCartResult> AddProductAsync(string userId, int productId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity is < 1 or > 99) return new(false, "Số lượng cần từ 1 đến 99.");

        var product = await db.Products.FirstOrDefaultAsync(item => item.Id == productId, cancellationToken);
        if (product == null || !product.IsActive || product.Type != ItemType.SanPham)
        {
            return new(false, "Sản phẩm không còn khả dụng.");
        }

        var stock = product.Stock.GetValueOrDefault();
        if (stock <= 0) return new(false, "Sản phẩm hiện đã hết hàng.");

        var cartItem = await db.CartItems.FirstOrDefaultAsync(
            item => item.UserId == userId && item.ProductId == productId, cancellationToken);
        var updatedQuantity = (cartItem?.Quantity ?? 0) + quantity;
        if (updatedQuantity > 99) return new(false, "Tổng số lượng sản phẩm trong giỏ không được vượt quá 99.");
        if (updatedQuantity > stock) return new(false, $"Tồn kho hiện còn {stock} sản phẩm.");

        if (cartItem == null)
        {
            db.CartItems.Add(new CartItem
            {
                UserId = userId,
                ProductId = productId,
                Quantity = quantity,
                AddedAt = timeProvider.GetLocalNow().DateTime
            });
        }
        else
        {
            cartItem.Quantity = updatedQuantity;
        }

        await db.SaveChangesAsync(cancellationToken);
        return new(true, "Đã thêm sản phẩm vào giỏ hàng.");
    }

    public async Task RemoveItemAsync(string userId, int cartItemId, CancellationToken cancellationToken = default)
    {
        var cartItem = await db.CartItems.FirstOrDefaultAsync(
            item => item.Id == cartItemId && item.UserId == userId, cancellationToken);
        if (cartItem == null) return;

        db.CartItems.Remove(cartItem);
        await db.SaveChangesAsync(cancellationToken);
    }
}
