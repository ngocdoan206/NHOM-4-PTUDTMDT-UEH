using System.ComponentModel.DataAnnotations;
using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Form Admin tạo/sửa banner trang chủ (F19). Việc kiểm tra file ảnh có thật trong wwwroot làm ở BannersController.
public class BannerForm : IValidatableObject
{
    public int Id { get; set; }   // 0 = tạo mới

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề."), StringLength(150, ErrorMessage = "Tiêu đề tối đa 150 ký tự.")]
    public string Title { get; set; }

    [StringLength(300, ErrorMessage = "Phụ đề tối đa 300 ký tự.")]
    public string Subtitle { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập đường dẫn ảnh."), StringLength(300, ErrorMessage = "{0} tối đa {1} ký tự.")]
    [RegularExpression(@"^/[^\s?#]+\.(jpg|jpeg|png|webp|gif)$", ErrorMessage = "Ảnh phải là đường dẫn trong wwwroot, bắt đầu bằng / và có đuôi .jpg, .jpeg, .png, .webp hoặc .gif.")]
    public string ImageUrl { get; set; }

    // Chỉ nhận đường dẫn nội bộ ("/..." nhưng không phải "//..."), tránh dẫn khách ra trang ngoài
    [StringLength(300, ErrorMessage = "{0} tối đa {1} ký tự.")]
    [RegularExpression(@"^/(?!/)\S*$", ErrorMessage = "Liên kết phải là đường dẫn trong website, bắt đầu bằng /, ví dụ /Booking.")]
    public string LinkUrl { get; set; }

    public DateTime? StartAt { get; set; }   // Để trống = hiện ngay
    public DateTime? EndAt { get; set; }     // Để trống = không tự ẩn

    [Range(0, 999, ErrorMessage = "Thứ tự từ 0 đến 999.")]
    public int SortOrder { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (StartAt != null && EndAt != null && EndAt <= StartAt)
            yield return new ValidationResult("Thời điểm kết thúc phải sau thời điểm bắt đầu.", new[] { nameof(EndAt) });
    }

    public static BannerForm From(Banner b) => new()
    {
        Id = b.Id, Title = b.Title, Subtitle = b.Subtitle, ImageUrl = b.ImageUrl, LinkUrl = b.LinkUrl,
        StartAt = b.StartAt, EndAt = b.EndAt, SortOrder = b.SortOrder
    };

    public void ApplyTo(Banner b)
    {
        b.Title = Title.Trim();
        b.Subtitle = string.IsNullOrWhiteSpace(Subtitle) ? null : Subtitle.Trim();
        b.ImageUrl = ImageUrl.Trim();
        b.LinkUrl = string.IsNullOrWhiteSpace(LinkUrl) ? null : LinkUrl.Trim();
        b.StartAt = StartAt;
        b.EndAt = EndAt;
        b.SortOrder = SortOrder;
    }
}

// Một dòng trong danh sách banner của Admin
public class BannerRowViewModel
{
    public Banner Banner { get; init; }
    public string StatusLabel { get; init; }   // Đang hiện / Đã tắt / Hết hạn / Chưa đến ngày
    public bool IsShowing { get; init; }
}
