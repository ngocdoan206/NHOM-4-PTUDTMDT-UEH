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

    // Hiển thị tiền đồng theo định dạng thống nhất của website.
    public static string FormatCurrency(decimal amount) =>
        string.Concat(amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")), " ₫");
}
