using System.Globalization;
using System.Text;

namespace PawCare.Web.Services;

public static class TextHelper
{
    // Bỏ dấu để tìm kiếm tiếng Việt không phụ thuộc người dùng có gõ dấu hay không.
    public static string NormalizeVietnamese(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            result.Append(character is 'đ' or 'Đ' ? 'd' : character);
        }

        return result.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }

    // Rút gọn họ tên khách để hiện công khai: "Nguyễn Văn An" -> "N. V. An"; để trống thì "Khách hàng".
    public static string ShortenName(string fullName)
    {
        var parts = (fullName ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "Khách hàng";
        if (parts.Length == 1) return parts[0];
        return string.Join(" ", parts[..^1].Select(p => char.ToUpper(p[0]) + ".")) + " " + parts[^1];
    }

    // Hiển thị tiền đồng theo định dạng thống nhất của website.
    public static string FormatCurrency(decimal amount) =>
        string.Concat(amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")), " ₫");
}
