using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Chữ tiếng Việt cho các trạng thái, dùng chung cho các trang đơn
public static class OrderText
{
    public static string Status(OrderStatus s) => s switch
    {
        OrderStatus.ChoThanhToan => "Chờ thanh toán",
        OrderStatus.DaXacNhan => "Đã xác nhận",
        OrderStatus.DaCheckIn => "Đã check-in",
        OrderStatus.DangThucHien => "Đang thực hiện",
        OrderStatus.SanSangDon => "Sẵn sàng đón",
        OrderStatus.HoanTat => "Hoàn tất",
        OrderStatus.DaHuy => "Đã hủy",
        _ => "Không đến"
    };

    public static string Delivery(DeliveryStatus? d) => d switch
    {
        DeliveryStatus.ChoLayHang => "Chờ lấy hàng",
        DeliveryStatus.DangGiao => "Đang giao",
        DeliveryStatus.DaGiao => "Đã giao",
        DeliveryStatus.GiaoThatBai => "Giao thất bại",
        _ => ""
    };

    // Đơn lấy tại tiệm dùng chung trạng thái giao hàng: Chờ lấy hàng = "Chờ lấy", Đã giao = "Đã lấy"
    public static string Delivery(DeliveryStatus? d, FulfillmentMethod method) =>
        method == FulfillmentMethod.LayTaiTiem
            ? d switch
            {
                DeliveryStatus.ChoLayHang => "Chờ lấy",
                DeliveryStatus.DaGiao => "Đã lấy",
                _ => Delivery(d)
            }
            : Delivery(d);

    public static string Pay(PaymentMethod m) => m switch
    {
        PaymentMethod.VNPay => "VNPay",
        PaymentMethod.COD => "Thanh toán khi nhận hàng (COD)",
        _ => "Trả tại tiệm"
    };
}

// Đơn có hủy được không; không hủy được thì kèm lý do hiện cho khách
public record CancelInfo(bool CanCancel, string Reason, PawCare.Web.Services.KetQuaHuyTinh Preview = null);

// Một dòng trong danh sách "Đơn của tôi"
public class OrderRowViewModel
{
    public string Code { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Kind { get; set; }              // Lịch hẹn, Sản phẩm hoặc cả hai
    public string Summary { get; set; }           // Tên dịch vụ, sản phẩm
    public DateTime? FirstAppointmentAt { get; set; }
    public OrderStatus Status { get; set; }
    public DeliveryStatus? DeliveryStatus { get; set; }
    public FulfillmentMethod FulfillmentMethod { get; set; }
    public decimal Total { get; set; }
}

public class OrdersPageViewModel
{
    public List<OrderRowViewModel> Rows { get; set; } = new();
    public OrderStatus? Filter { get; set; }
}

public class OrderDetailViewModel
{
    public Order Order { get; set; }
    public CancelInfo Cancel { get; set; }
    public bool PaidOnline { get; set; }          // Đã thanh toán VNPay thành công
    public IReadOnlySet<int> ReviewedProductIds { get; set; } = new HashSet<int>(); // Mặt hàng khách đã đánh giá cho đơn này (F18)
}
