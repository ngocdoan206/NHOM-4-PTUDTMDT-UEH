using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Web.Models;

// Mã giảm giá (F16)
public class Voucher
{
    public int Id { get; set; }

    [Required, StringLength(30)]
    public string Code { get; set; }

    public DiscountType DiscountType { get; set; }

    [Precision(18, 0)] public decimal Value { get; set; }        // Số % hoặc số tiền
    [Precision(18, 0)] public decimal? MaxDiscount { get; set; } // Mức giảm tối đa khi giảm theo %
    [Precision(18, 0)] public decimal MinOrder { get; set; }     // Giá trị đơn tối thiểu

    public int? UsageLimit { get; set; }      // Tổng số lượt dùng tối đa; để trống = không giới hạn
    public int UsedCount { get; set; }
    public int? PerUserLimit { get; set; }    // Số lượt tối đa cho mỗi tài khoản; để trống = không giới hạn
    public VoucherAudience Audience { get; set; } = VoucherAudience.TatCa;
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public bool IsActive { get; set; } = true;

    // Voucher đổi bằng điểm thân thiết: chỉ tài khoản này dùng được; để trống = mã chung
    [StringLength(450)]
    public string OwnerUserId { get; set; }
    public VoucherSource Source { get; set; } = VoucherSource.Admin;
}

// Khu vực giao hàng và phí cố định (F17): Nội thành, Ngoại thành TP.HCM
public class ShippingZone
{
    public int Id { get; set; }

    [Required, StringLength(50)]
    public string Name { get; set; }

    [Precision(18, 0)]
    public decimal Fee { get; set; }
}
