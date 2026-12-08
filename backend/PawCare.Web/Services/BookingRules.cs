namespace PawCare.Web.Services;

// Quy tắc đặt lịch (F08). Các số này lấy theo bản frontend (frontend/js/services/booking.js) để hai bản khớp nhau.
public static class BookingRules
{
    public const int StepMinutes = 15;       // Khoảng cách giữa hai giờ bắt đầu
    public const int BufferMinutes = 5;      // Dọn dẹp giữa hai lượt của hai đơn khác nhau
    public const int HoldMinutes = 10;       // Giữ chỗ kể từ lúc khách bấm Đặt hàng
    public const int MinLeadMinutes = 60;    // Khách phải đặt trước giờ bắt đầu ít nhất chừng này
    public const int MaxAdvanceDays = 30;    // Đặt trước tối đa
    public const int MaxSuggestions = 3;     // Số giờ gợi ý khi giờ khách chọn vừa bị người khác giữ
    public const int DefaultDurationMinutes = 60; // Dịch vụ chưa nhập thời lượng thì tạm tính chừng này

    private static readonly TimeZoneInfo VietnamZone = FindZone();

    // Giờ Việt Nam, không phụ thuộc múi giờ của máy chủ (Somee đặt ở nước ngoài).
    // Mọi chỗ so sánh HoldExpiresAt, giờ hẹn nên dùng hàm này thay cho DateTime.Now.
    public static DateTime Now() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, VietnamZone);

    private static TimeZoneInfo FindZone()
    {
        foreach (var id in new[] { "SE Asia Standard Time", "Asia/Ho_Chi_Minh" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("VN", TimeSpan.FromHours(7), "VN", "VN");
    }
}
