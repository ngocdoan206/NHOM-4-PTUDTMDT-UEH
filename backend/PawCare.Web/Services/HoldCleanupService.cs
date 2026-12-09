namespace PawCare.Web.Services;

// Mỗi phút hủy các đơn quá 10 phút giữ chỗ mà chưa thanh toán để khung giờ tự mở lại (F08).
// Dù tác vụ này chưa chạy kịp, các truy vấn giờ trống vẫn bỏ qua lịch quá hạn nên khách không thấy giờ bị khóa nhầm.
public class HoldCleanupService(IServiceScopeFactory scopes, ILogger<HoldCleanupService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var booking = scope.ServiceProvider.GetRequiredService<IBookingService>();
                var released = await booking.ReleaseExpiredHoldsAsync(BookingRules.Now());
                if (released > 0) logger.LogInformation("Đã mở lại giờ của {Count} đơn quá hạn giữ chỗ.", released);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Không dọn được các đơn quá hạn giữ chỗ.");
            }
        }
    }
}
