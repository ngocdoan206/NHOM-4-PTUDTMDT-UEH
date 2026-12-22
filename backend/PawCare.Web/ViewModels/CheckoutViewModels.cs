using System.ComponentModel.DataAnnotations;
using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Dữ liệu khách nhập ở trang Đặt hàng. Không có trường giá nào: mọi khoản tiền do máy chủ tính.
public class CheckoutForm
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận."), StringLength(100, ErrorMessage = "{0} tối đa {1} ký tự.")]
    public string ReceiverName { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."),
     SoDienThoaiVN] // Quy tắc chung (Helpers/PhoneHelper); lưu dạng 0xxxxxxxxx
    public string ReceiverPhone { get; set; }

    // Cách nhận hàng. Lấy tại tiệm thì địa chỉ và khu vực dưới đây không cần (CheckoutController bỏ qua lỗi của hai ô này)
    public FulfillmentMethod FulfillmentMethod { get; set; } = FulfillmentMethod.GiaoTanNoi;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng."), StringLength(300, ErrorMessage = "{0} tối đa {1} ký tự.")]
    public string ShippingAddress { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khu vực giao hàng.")]
    public int ShippingZoneId { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;

    [StringLength(500, ErrorMessage = "{0} tối đa {1} ký tự.")]
    public string Note { get; set; }

    // Mã giảm giá khách nhập (F16), không bắt buộc; máy chủ chuẩn hóa và kiểm tra lại khi đặt
    [StringLength(30, ErrorMessage = "{0} tối đa {1} ký tự.")]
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
    public List<PawCare.Web.Services.VoucherOption> VoucherOptions { get; set; } = new(); // Danh sách "Chọn mã"
    public decimal ShippingFee { get; set; }
    public PawCare.Web.Services.GoiYDonHang GoiY { get; set; } = PawCare.Web.Services.GoiYDonHang.KhachChuaDangNhap;
    public decimal PhiGiaoGoc { get; set; }   // Phí giao trước ưu đãi hạng, để gạch giá khi được miễn phí
    public PawCare.Web.Services.ThongTinHang Hang { get; set; } = PawCare.Web.Services.LoyaltyRules.CacHang[0];   // Hạng thành viên, để ghi chú miễn phí giao
    public decimal Total => Cart.Subtotal - Discount + ShippingFee;
}
