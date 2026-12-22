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

    // Bước 2 – đặt lịch nhiều bé
    public const int MaxPetsPerOrder = 3;        // Một lần hẹn tối đa 3 bé
    public const int MaxServicesPerPet = 4;      // Mỗi bé tối đa 4 dịch vụ
    // Bước 3 – lỡ hẹn, cọc, hủy lịch
    public const int DepositPercent = 20;             // Cọc = 20% tổng giá trước giảm giá, không làm tròn
    public const int GraceMinutes = 15;               // Quá giờ hẹn chừng này mà chưa check-in thì tính Không đến
    public const int FullRefundHours = 24;            // Hủy từ 24 giờ trở lên: hoàn 100%
    public const int HalfRefundHours = 2;             // Hủy từ 2 đến dưới 24 giờ: hoàn 50%; dưới 2 giờ: không hoàn, tính lỡ hẹn
    public const int UndoNoShowHours = 24;            // Admin hoàn tác "Không đến" trong chừng này giờ
    public const int LockedAtNoShows = 3;             // Từ 3 lần không đến: khóa đặt online
    public const string ShopPhone = "0123456789";
    public static string LockedMessage => $"Tài khoản cần đặt lịch trực tiếp tại quầy. Gọi {ShopPhone}";

    // Hạn mức đặt online theo số lần không đến của tài khoản (thay cho hằng số MaxUpcomingOrders của Bước 2)
    public static HanMuc TinhHanMuc(int lanKhongDen) => lanKhongDen switch
    {
        <= 0 => new HanMuc(lanKhongDen, 2, false, false),
        1 => new HanMuc(lanKhongDen, 2, true, false),
        2 => new HanMuc(lanKhongDen, 1, true, false),
        _ => new HanMuc(lanKhongDen, 0, true, true)
    };

    // Cọc: 20% tổng giá trước giảm giá. Giá dịch vụ là số tròn nghìn nên 20% luôn là số nguyên đồng.
    public static decimal TinhCoc(decimal tongTruocGiam) => tongTruocGiam * DepositPercent / 100m;

    // Phần trăm hoàn theo thời gian còn lại đến giờ hẹn sớm nhất. Tiệm hủy: luôn 100%.
    public static int PhanTramHoan(DateTime gioHenSomNhat, DateTime now, bool tiemHuy)
    {
        if (tiemHuy) return 100;
        var gio = (gioHenSomNhat - now).TotalHours;
        if (gio >= FullRefundHours) return 100;
        if (gio >= HalfRefundHours) return 50;
        return 0;
    }

    // Hủy dưới 2 giờ trước giờ hẹn thì cộng 1 lần không đến (chỉ khi khách hủy)
    public static bool TinhLoiKhiHuy(DateTime gioHenSomNhat, DateTime now, bool tiemHuy) =>
        !tiemHuy && (gioHenSomNhat - now).TotalHours < HalfRefundHours;

    public static readonly TimeOnly OpenTime = new(8, 0);   // Giờ bắt đầu sớm nhất
    public static readonly TimeOnly CloseTime = new(19, 0); // Bé cuối cùng phải xong trước hoặc đúng giờ này

    private static readonly TimeZoneInfo VietnamZone = FindZone();

    // Giờ Việt Nam, không phụ thuộc múi giờ của máy chủ (Somee đặt ở nước ngoài).
    // Mọi chỗ so sánh HoldExpiresAt, giờ hẹn nên dùng hàm này thay cho DateTime.Now.
    public static DateTime Now() => ToVietnam(DateTime.UtcNow);

    // Đổi một thời điểm UTC sang giờ Việt Nam
    public static DateTime ToVietnam(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), VietnamZone);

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

// Hạn mức đặt online của một tài khoản: số lần hẹn chưa diễn ra tối đa, có phải cọc không, có bị khóa không
public record HanMuc(int LanKhongDen, int ToiDaLanHen, bool PhaiCoc, bool BiKhoa);
