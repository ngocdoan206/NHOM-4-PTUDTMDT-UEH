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

    public int? UsageLimit { get; set; }      // Để trống = không giới hạn số lượt
    public int UsedCount { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public bool IsActive { get; set; } = true;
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
