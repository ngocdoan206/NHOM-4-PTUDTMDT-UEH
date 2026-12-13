using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace PawCare.Web.Services;

// Trợ lý (B7): tối đa 30 yêu cầu mỗi phút cho một phiên. Đặt ở đây để không phải sửa Program.cs.
// Bộ đếm nằm trong bộ nhớ của một máy chủ, đủ cho đồ án chạy một tiến trình.
public sealed class TroLyGioiHanAttribute : ActionFilterAttribute
{
    public const int MoiPhut = 30;

    private static readonly PartitionedRateLimiter<string> GioiHan = PartitionedRateLimiter.Create<string, string>(
        phien => RateLimitPartition.GetFixedWindowLimiter(phien, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = MoiPhut,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var session = context.HttpContext.Session;
        session.SetString("TroLy", "1"); // Ghi một giá trị để mã phiên giữ nguyên giữa các lần gọi
        using var luot = GioiHan.AttemptAcquire(session.Id);
        if (!luot.IsAcquired)
            context.Result = new JsonResult(new { ok = false, message = "Bạn gửi hơi nhanh. Vui lòng thử lại sau một phút." })
            {
                StatusCode = StatusCodes.Status429TooManyRequests
            };
    }
}
