using System.ComponentModel.DataAnnotations;

namespace PawCare.Web;

// Kiểm tra số di động Việt Nam theo PhoneHelper. Ô trống không báo lỗi ở đây (dùng [Required] cho ô bắt buộc).
// Chỉ kiểm tra; việc đổi về dạng 0xxxxxxxxx làm ở Controller/Service trước khi lưu (PhoneHelper.Normalize).
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class SoDienThoaiVNAttribute : ValidationAttribute
{
    public const string ThongBao =
        "Số di động Việt Nam gồm 10 số, bắt đầu bằng 03, 05, 07, 08 hoặc 09. Bạn có thể gõ dạng 0912… hoặc +84 912…";

    public SoDienThoaiVNAttribute() : base(ThongBao) { }

    public override bool IsValid(object value)
    {
        var s = value as string;
        return string.IsNullOrWhiteSpace(s) || PhoneHelper.IsValid(s);
    }
}
