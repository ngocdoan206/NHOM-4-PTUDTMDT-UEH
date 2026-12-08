using System.ComponentModel.DataAnnotations;
using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Form Admin tạo mã giảm giá (F16). Mã được chuẩn hóa (bỏ khoảng trắng, viết hoa) ở VoucherService trước khi kiểm tra trùng.
public class VoucherForm : IValidatableObject
{
    [Required(ErrorMessage = "Vui lòng nhập mã."), StringLength(30, ErrorMessage = "Mã tối đa 30 ký tự.")]
    [RegularExpression(@"^\s*[A-Za-z0-9_-]{3,30}\s*$", ErrorMessage = "Mã gồm 3–30 ký tự chữ không dấu, số, dấu - hoặc _.")]
    public string Code { get; set; }

    public DiscountType DiscountType { get; set; } = DiscountType.PhanTram;

    [Range(1, 1_000_000_000, ErrorMessage = "Mức giảm phải lớn hơn 0.")]
    public decimal Value { get; set; }

    [Range(1, 1_000_000_000, ErrorMessage = "Mức giảm tối đa phải lớn hơn 0.")]
    public decimal? MaxDiscount { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Đơn tối thiểu không được âm.")]
    public decimal MinOrder { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "Tổng lượt dùng phải lớn hơn 0 (để trống = không giới hạn).")]
    public int? UsageLimit { get; set; }

    [Range(1, 1_000, ErrorMessage = "Lượt mỗi khách phải lớn hơn 0 (để trống = không giới hạn).")]
    public int? PerUserLimit { get; set; } = 1;

    public VoucherAudience Audience { get; set; } = VoucherAudience.TatCa;

    [Required(ErrorMessage = "Vui lòng chọn ngày bắt đầu.")]
    public DateOnly StartDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày kết thúc.")]
    public DateOnly EndDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (DiscountType == DiscountType.PhanTram && Value > 100)
            yield return new ValidationResult("Giảm theo % không được vượt 100%.", new[] { nameof(Value) });
        if (EndDate < StartDate)
            yield return new ValidationResult("Ngày kết thúc phải từ ngày bắt đầu trở đi.", new[] { nameof(EndDate) });
    }
}

// Trang Admin quản lý mã giảm giá: danh sách và form tạo mã
public class VoucherAdminViewModel
{
    public List<Voucher> Vouchers { get; set; } = new();
    public VoucherForm Form { get; set; } = new();
    public DateTime Now { get; set; }
}
