using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Web.Models;

// Đơn hàng (F10): có thể chứa sản phẩm (OrderItem), lịch hẹn (Appointment) hoặc cả hai
public class Order
{
    public int Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; }          // Mã đơn duy nhất, ví dụ PC2612010001

    public string UserId { get; set; }        // Để trống với lịch tạo tại quầy cho khách vãng lai (F15)
    public ApplicationUser User { get; set; }

    [StringLength(100)] public string GuestName { get; set; }
    [StringLength(20)] public string GuestPhone { get; set; }

    // Thông tin giao hàng, chỉ cần khi đơn có sản phẩm cần giao
    [StringLength(100)] public string ReceiverName { get; set; }
    [StringLength(20)] public string ReceiverPhone { get; set; }
    [StringLength(300)] public string ShippingAddress { get; set; }
    public int? ShippingZoneId { get; set; }
    public ShippingZone ShippingZone { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.ChoThanhToan;
    public PaymentMethod PaymentMethod { get; set; }

    // Cách nhận hàng: đơn cũ và đơn chỉ có dịch vụ mặc định là giao tận nơi. Lấy tại tiệm thì không cần địa chỉ, khu vực, phí giao = 0
    public FulfillmentMethod FulfillmentMethod { get; set; } = FulfillmentMethod.GiaoTanNoi;

    // Hạn lấy hàng của đơn lấy tại tiệm = thời điểm đặt + 3 ngày; quá hạn chưa lấy thì Admin có thể hủy và trả hàng về kho
    public DateTime? PickupDueAt { get; set; }

    // Chỉ có giá trị khi đơn có sản phẩm cần giao; đơn chỉ có dịch vụ thì để trống (F17).
    // Đơn lấy tại tiệm dùng chung: ChoLayHang = "Chờ lấy", DaGiao = "Đã lấy"
    public DeliveryStatus? DeliveryStatus { get; set; }
    public DateTime? DeliveredAt { get; set; }

    // Các khoản tiền được tính ở server và lưu lại tại thời điểm đặt
    [Precision(18, 0)] public decimal Subtotal { get; set; }
    [Precision(18, 0)] public decimal Discount { get; set; }
    [Precision(18, 0)] public decimal ShippingFee { get; set; }
    [Precision(18, 0)] public decimal Total { get; set; }

    public int? VoucherId { get; set; }
    public Voucher Voucher { get; set; }

    public DateTime? HoldExpiresAt { get; set; } // Hết 10 phút giữ chỗ mà chưa thanh toán thì hủy (F08, F11)

    [StringLength(500)] public string Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

// Một dòng sản phẩm trong đơn
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; }

    [Precision(18, 0)]
    public decimal UnitPrice { get; set; }    // Lấy từ CSDL lúc đặt, không lấy từ trình duyệt
}

// Lịch hẹn dịch vụ (F08, F15)
public class Appointment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; }

    public int? PetId { get; set; }           // Để trống với khách vãng lai chưa có hồ sơ bé
    public Pet Pet { get; set; }

    // Thông tin bé tại thời điểm đặt, dùng để tính giá; giữ nguyên kể cả khi hồ sơ bé thay đổi sau này
    [StringLength(50)] public string PetName { get; set; }
    public PetSpecies PetSpecies { get; set; }
    [Precision(5, 2)] public decimal WeightKg { get; set; }
    public CoatLength Coat { get; set; }

    public int ServiceId { get; set; }
    public Product Service { get; set; }
    public int GroomerId { get; set; }
    public Groomer Groomer { get; set; }

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }       // = StartAt + thời lượng dịch vụ

    [Precision(18, 0)] public decimal Price { get; set; }          // Giá báo lúc đặt
    [Precision(18, 0)] public decimal? AdjustedPrice { get; set; } // Giá điều chỉnh khi bé thực tế khác khai báo (F15)
    [StringLength(300)] public string AdjustmentNote { get; set; }
    public bool IsAdjustmentConfirmed { get; set; }               // Khách đã đồng ý giá mới

    public OrderStatus Status { get; set; } = OrderStatus.ChoThanhToan;
    public bool IsWalkIn { get; set; }        // Tạo tại quầy (F15)
    public DateTime? CheckedInAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public GroomingReport Report { get; set; } // Phiếu kết quả (F21)
}

// Giỏ hàng lưu trên server, chỉ chứa sản phẩm (F09 theo quyết định của nhóm)
public class CartItem
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; }

    [Range(1, 99)]
    public int Quantity { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.Now;
}

// Một lần thanh toán qua cổng VNPay (F11)
public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; }

    [Required, StringLength(20)]
    public string Provider { get; set; } = "VNPay";

    [Required, StringLength(50)]
    public string TxnRef { get; set; }        // Mã giao dịch gửi sang VNPay (vnp_TxnRef)

    [Precision(18, 0)]
    public decimal Amount { get; set; }

    [StringLength(10)] public string ResponseCode { get; set; }   // vnp_ResponseCode, "00" = thành công
    [StringLength(50)] public string TransactionNo { get; set; }  // vnp_TransactionNo

    public PaymentStatus Status { get; set; } = PaymentStatus.ChoXuLy;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? PaidAt { get; set; }
}
