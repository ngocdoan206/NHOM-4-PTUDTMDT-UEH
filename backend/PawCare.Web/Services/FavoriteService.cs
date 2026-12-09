#nullable enable
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services
{
    public class FavoriteService
    {
        private readonly ApplicationDbContext _db;

        public FavoriteService(ApplicationDbContext db)
        {
            _db = db;
        }

        // Trả về null nếu sản phẩm không tồn tại hoặc đã ngừng bán (IsActive = false)
        public async Task<bool?> ToggleFavoriteAsync(string userId, int productId)
        {
            var isActiveProduct = await _db.Products
                .AsNoTracking()
                .AnyAsync(p => p.Id == productId && p.IsActive);

            if (!isActiveProduct)
                return null;

            var existing = await _db.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);

            if (existing != null)
            {
                _db.WishlistItems.Remove(existing);
                await _db.SaveChangesAsync();
                return false;
            }

            _db.WishlistItems.Add(new WishlistItem
            {
                UserId = userId,
                ProductId = productId,
                AddedAt = BookingRules.Now()
            });
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<HashSet<int>> GetUserFavoriteIdsAsync(string? userId)
        {
            if (string.IsNullOrEmpty(userId)) return new HashSet<int>();

            var ids = await _db.WishlistItems
                .Where(w => w.UserId == userId)
                .Select(w => w.ProductId)
                .ToListAsync();

            return ids.ToHashSet();
        }

        // Mới thêm trước
        public async Task<List<int>> GetOrderedFavoriteProductIdsAsync(string userId)
        {
            return await _db.WishlistItems
                .Where(w => w.UserId == userId)
                .OrderByDescending(w => w.AddedAt)
                .Select(w => w.ProductId)
                .ToListAsync();
        }

        // Ghi lượt xem và giữ tối đa 30 lượt xem gần nhất cho mỗi khách
        public async Task RecordViewAsync(string? userId, int productId)
        {
            if (string.IsNullOrEmpty(userId)) return;

            var isActiveProduct = await _db.Products
                .AsNoTracking()
                .AnyAsync(p => p.Id == productId && p.IsActive);

            if (!isActiveProduct) return;

            var now = BookingRules.Now();
            var existing = await _db.ProductViews
                .FirstOrDefaultAsync(v => v.UserId == userId && v.ProductId == productId);

            if (existing != null)
            {
                existing.ViewedAt = now;
            }
            else
            {
                _db.ProductViews.Add(new ProductView
                {
                    UserId = userId,
                    ProductId = productId,
                    ViewedAt = now
                });
            }

            await _db.SaveChangesAsync();

            var overflowIds = await _db.ProductViews
                .Where(v => v.UserId == userId)
                .OrderByDescending(v => v.ViewedAt)
                .Skip(30)
                .Select(v => v.Id)
                .ToListAsync();

            if (overflowIds.Count > 0)
            {
                await _db.ProductViews
                    .Where(v => overflowIds.Contains(v.Id))
                    .ExecuteDeleteAsync();
            }
        }

        // Lấy tối đa 8 mặt hàng mới xem nhất
        public async Task<List<int>> GetRecentProductIdsAsync(string? userId, int? excludeProductId = null, int take = 8)
        {
            if (string.IsNullOrEmpty(userId)) return new List<int>();

            var query = _db.ProductViews
                .Where(v => v.UserId == userId);

            if (excludeProductId.HasValue)
                query = query.Where(v => v.ProductId != excludeProductId.Value);

            return await query
                .OrderByDescending(v => v.ViewedAt)
                .Take(take)
                .Select(v => v.ProductId)
                .ToListAsync();
        }
    }
}