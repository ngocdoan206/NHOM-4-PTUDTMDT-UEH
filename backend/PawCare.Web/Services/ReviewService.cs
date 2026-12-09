using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Đánh giá dịch vụ và sản phẩm (F18).
// Khách chỉ được đánh giá một mặt hàng khi có đơn Hoàn tất chứa mặt hàng đó:
// - Sản phẩm: đơn có Status = HoanTat và có dòng OrderItem của sản phẩm.
// - Dịch vụ: đơn có lịch hẹn của dịch vụ với Status = HoanTat (xét theo trạng thái lịch hẹn).
// Mỗi đơn chỉ đánh giá mỗi mặt hàng một lần (chỉ mục duy nhất UserId + ProductId + OrderId).
public class ReviewService(ApplicationDbContext db)
{
    public const int CommentMaxLength = 1000;
    public const int LatestLimit = 10;

    public record ReviewResult(bool Ok, string Message);

    public record PendingOrder(int Id, string Code);

    // Các đơn hoàn tất của khách có chứa mặt hàng (chưa xét đã đánh giá hay chưa)
    private IQueryable<Order> CompletedOrdersWith(string userId, int productId) =>
        db.Orders.Where(o => o.UserId == userId
            && ((o.Status == OrderStatus.HoanTat && o.Items.Any(i => i.ProductId == productId))
                || o.Appointments.Any(a => a.ServiceId == productId && a.Status == OrderStatus.HoanTat)));

    // Các đơn còn được đánh giá mặt hàng: hoàn tất, chứa mặt hàng và chưa có đánh giá của khách cho đơn đó
    private IQueryable<Order> PendingOrdersFor(string userId, int productId) =>
        CompletedOrdersWith(userId, productId)
            .Where(o => !db.Reviews.Any(r => r.UserId == userId && r.ProductId == productId && r.OrderId == o.Id));

    // Danh sách đơn còn được đánh giá, đơn cũ nhất trước
    public async Task<List<PendingOrder>> GetPendingOrdersAsync(string userId, int productId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId)) return [];
        return await PendingOrdersFor(userId, productId).AsNoTracking()
            .OrderBy(o => o.CreatedAt).ThenBy(o => o.Id)
            .Select(o => new PendingOrder(o.Id, o.Code))
            .ToListAsync(cancellationToken);
    }

    // Dữ liệu khối "Đánh giá" trên trang chi tiết: 10 đánh giá mới nhất và trạng thái form của người đang xem.
    // preferredOrderId (từ nút "★ Đánh giá" ở trang đơn): chỉ dùng khi đơn đó còn được đánh giá, không thì chọn đơn cũ nhất.
    public async Task<ProductReviewSectionViewModel> GetSectionAsync(string userId, int productId, int? preferredOrderId = null, CancellationToken cancellationToken = default)
    {
        var latest = await db.Reviews.AsNoTracking()
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Take(LatestLimit)
            .Select(r => new { r.User.FullName, r.Rating, r.Comment, r.CreatedAt })
            .ToListAsync(cancellationToken);
        var reviews = latest.Select(r => new ReviewItemViewModel
        {
            CustomerName = TextHelper.ShortenName(r.FullName),
            Rating = r.Rating,
            Comment = string.IsNullOrWhiteSpace(r.Comment) ? null : r.Comment.Trim(),
            CreatedAt = r.CreatedAt
        }).ToList();

        if (string.IsNullOrEmpty(userId))
        {
            return new ProductReviewSectionViewModel { Reviews = reviews, Eligibility = ReviewEligibility.ChuaDangNhap };
        }

        var pending = await GetPendingOrdersAsync(userId, productId, cancellationToken);
        if (pending.Count > 0)
        {
            var chosen = pending.FirstOrDefault(o => o.Id == preferredOrderId) ?? pending[0];
            return new ProductReviewSectionViewModel
            {
                Reviews = reviews,
                Eligibility = ReviewEligibility.DuocDanhGia,
                OrderId = chosen.Id,
                OrderCode = chosen.Code
            };
        }

        var hasCompleted = await CompletedOrdersWith(userId, productId).AnyAsync(cancellationToken);
        return new ProductReviewSectionViewModel
        {
            Reviews = reviews,
            Eligibility = hasCompleted ? ReviewEligibility.DaDanhGiaHet : ReviewEligibility.ChuaCoDonHoanTat
        };
    }

    // Mã các mặt hàng khách đã đánh giá cho một đơn (trang chi tiết đơn dùng để hiện "Đã đánh giá")
    public async Task<HashSet<int>> GetReviewedProductIdsAsync(string userId, int orderId, CancellationToken cancellationToken = default)
    {
        var ids = await db.Reviews.AsNoTracking()
            .Where(r => r.UserId == userId && r.OrderId == orderId)
            .Select(r => r.ProductId)
            .ToListAsync(cancellationToken);
        return ids.ToHashSet();
    }

    // Gửi đánh giá: kiểm tra lại mọi điều kiện ở máy chủ, không tin dữ liệu form
    public async Task<ReviewResult> SubmitAsync(string userId, ReviewForm form, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(userId)) return new(false, "Vui lòng đăng nhập để đánh giá.");
        if (form == null || form.Rating is < 1 or > 5) return new(false, "Vui lòng chọn từ 1 đến 5 sao.");

        var comment = form.Comment?.Trim();
        if (string.IsNullOrEmpty(comment)) comment = null;
        if (comment?.Length > CommentMaxLength) return new(false, $"Nhận xét tối đa {CommentMaxLength} ký tự.");

        var productExists = await db.Products.AnyAsync(p => p.Id == form.ProductId && p.IsActive, cancellationToken);
        if (!productExists) return new(false, "Không tìm thấy mặt hàng cần đánh giá.");

        var isCompleted = await CompletedOrdersWith(userId, form.ProductId)
            .AnyAsync(o => o.Id == form.OrderId, cancellationToken);
        if (!isCompleted) return new(false, "Bạn chỉ đánh giá được mặt hàng có trong đơn đã hoàn tất của mình.");

        var alreadyReviewed = await db.Reviews.AnyAsync(
            r => r.UserId == userId && r.ProductId == form.ProductId && r.OrderId == form.OrderId, cancellationToken);
        if (alreadyReviewed) return new(false, "Bạn đã đánh giá mặt hàng này cho đơn đó rồi.");

        db.Reviews.Add(new Review
        {
            UserId = userId,
            ProductId = form.ProductId,
            OrderId = form.OrderId,
            Rating = form.Rating,
            Comment = comment,
            CreatedAt = BookingRules.Now()
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Hai lần gửi cùng lúc: lần sau vấp chỉ mục duy nhất UserId + ProductId + OrderId
            return new(false, "Bạn đã đánh giá mặt hàng này cho đơn đó rồi.");
        }

        return new(true, "Cảm ơn bạn đã đánh giá!");
    }
}
