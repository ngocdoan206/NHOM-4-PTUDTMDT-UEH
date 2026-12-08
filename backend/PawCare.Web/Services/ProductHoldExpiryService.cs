using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Job nền: cứ 20 giây hủy các đơn SẢN PHẨM chờ thanh toán VNPay đã hết 10 phút giữ chỗ và trả hàng về kho.
// Đơn lịch hẹn do F08 xử lý nên bỏ qua ở đây.
public class ProductHoldExpiryService(IServiceScopeFactory scopes, ILogger<ProductHoldExpiryService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(20));
        try
        {
            do
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    await CancelExpiredAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogError(ex, "Lỗi khi hủy đơn hết hạn giữ chỗ");
                }
            } while (await timer.WaitForNextTickAsync(ct));
        }
        catch (OperationCanceledException) { /* tắt ứng dụng */ }
    }

    private static async Task CancelExpiredAsync(ApplicationDbContext db, CancellationToken ct)
    {
        var now = BookingRules.Now();
        var ids = await db.Orders
            .Where(o => o.Status == OrderStatus.ChoThanhToan && o.HoldExpiresAt != null && o.HoldExpiresAt < now
                        && o.Items.Any() && !o.Appointments.Any())
            .Select(o => o.Id).ToListAsync(ct);

        foreach (var id in ids)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            // Đổi trạng thái có điều kiện: nếu khách vừa thanh toán xong thì không hủy nữa
            var rows = await db.Orders
                .Where(o => o.Id == id && o.Status == OrderStatus.ChoThanhToan)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.Status, OrderStatus.DaHuy)
                    .SetProperty(o => o.UpdatedAt, (DateTime?)now), ct);
            if (rows == 0) continue;

            var lines = await db.OrderItems.Where(i => i.OrderId == id)
                .Select(i => new { i.ProductId, i.Quantity }).ToListAsync(ct);
            foreach (var l in lines)
            {
                var pid = l.ProductId;
                var qty = l.Quantity;
                await db.Products.Where(p => p.Id == pid)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + qty), ct); // trả kho
            }

            // Trả lượt dùng voucher (F16), cùng transaction với việc hủy đơn
            var voucherId = await db.Orders.Where(o => o.Id == id).Select(o => o.VoucherId).FirstAsync(ct);
            if (voucherId != null)
            {
                var vid = voucherId.Value;
                await db.Vouchers.Where(v => v.Id == vid && v.UsedCount > 0)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, v => v.UsedCount - 1), ct);
            }
            await tx.CommitAsync(ct);
        }
    }
}
