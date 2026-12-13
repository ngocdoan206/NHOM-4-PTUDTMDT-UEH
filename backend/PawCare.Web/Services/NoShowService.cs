namespace PawCare.Web.Services;

// Mỗi phút: bé nào quá giờ hẹn 15 phút mà chưa check-in thì chuyển Không đến, nhả khung giờ và xử lý cọc như hủy dưới 2 giờ.
public class NoShowService(IServiceScopeFactory scopes, ILogger<NoShowService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var huy = scope.ServiceProvider.GetRequiredService<HuyLichService>();
                var n = await huy.TuDongKhongDenAsync(BookingRules.Now());
                if (n > 0) logger.LogInformation("Đã chuyển {Count} lịch quá 15 phút chưa check-in sang Không đến.", n);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Không xử lý được lịch quá giờ hẹn.");
            }
        }
    }
}
