using System.ComponentModel.DataAnnotations;
using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Dữ liệu khách nhập ở trang Đặt hàng. Không có trường giá nào: mọi khoản tiền do máy chủ tính.
public class CheckoutForm
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận."), StringLength(100)]
    public string ReceiverName { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."),
     RegularExpression(@"^(0|\+84)\d{9,10}$", ErrorMessage = "Số điện thoại không hợp lệ.")]
    public string ReceiverPhone { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng."), StringLength(300)]
    public string ShippingAddress { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khu vực giao hàng.")]
    public int ShippingZoneId { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;

    [StringLength(500)]
    public string Note { get; set; }

    // Mã giảm giá khách nhập (F16), không bắt buộc; máy chủ chuẩn hóa và kiểm tra lại khi đặt
    [StringLength(30)]
    public string VoucherCode { get; set; }
}

// Dữ liệu hiển thị trang Đặt hàng
public class CheckoutPageViewModel
{
    public CartViewModel Cart { get; set; } = new();
    public List<ShippingZone> Zones { get; set; } = new();
    public CheckoutForm Form { get; set; } = new();
    public decimal Discount { get; set; }      // Do VoucherService tính trên tạm tính (chưa gồm phí giao)
    public string VoucherMessage { get; set; } // Kết quả áp mã, hiện cạnh ô mã
    public bool VoucherOk { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total => Cart.Subtotal - Discount + ShippingFee;
}
