using System.Text.RegularExpressions;

namespace PawCare.Web;

// Một quy tắc số di động Việt Nam dùng chung cho mọi form (Đăng ký, Đặt hàng, Tạo lịch tại quầy...).
// Khách được gõ 0912 345 678, 0912.345.678, +84 912 345 678 hoặc 84912345678; CSDL luôn lưu dạng 0912345678.
public static partial class PhoneHelper
{
    // Bỏ khoảng trắng, dấu chấm, gạch ngang (và ngoặc); đầu +84 hoặc 84 đổi thành 0
    public static string Normalize(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return input?.Trim();
        var s = KyTuPhanCach().Replace(input.Trim(), "");
        if (s.StartsWith("+84")) s = "0" + s[3..];
        else if (s.StartsWith("84") && s.Length == 11) s = "0" + s[2..];
        return s;
    }

    // Hợp lệ khi sau chuẩn hóa có dạng 0(3|5|7|8|9) + 8 chữ số
    public static bool IsValid(string input) =>
        !string.IsNullOrWhiteSpace(input) && SoDiDong().IsMatch(Normalize(input));

    [GeneratedRegex(@"[\s.\-()]")]
    private static partial Regex KyTuPhanCach();

    [GeneratedRegex(@"^0(3|5|7|8|9)\d{8}$")]
    private static partial Regex SoDiDong();
}
