namespace PawCare.Web.Services;

// Tác vụ nền của chương trình thân thiết: cứ mỗi giờ trừ điểm hết hạn, xét xuống hạng và tặng quà hạng Vàng
public class LoyaltyBackgroundService(IServiceScopeFactory scopes, ILogger<LoyaltyBackgroundService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);   // Chờ ứng dụng khởi động xong (migration, dữ liệu mẫu)
            do
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<LoyaltyService>().ChayDinhKyAsync(ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.LogError(ex, "Lỗi khi chạy tác vụ khách hàng thân thiết");
                }
            } while (await timer.WaitForNextTickAsync(ct));
        }
        catch (OperationCanceledException) { /* tắt ứng dụng */ }
    }
}
