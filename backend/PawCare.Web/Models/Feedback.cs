using System.ComponentModel.DataAnnotations;

namespace PawCare.Web.Models;

// Đánh giá dịch vụ, sản phẩm (F18); chỉ khách có đơn Hoàn tất chứa mặt hàng đó mới được đánh giá
public class Review
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; }
    public ApplicationUser User { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; }
    public int OrderId { get; set; }          // Đơn làm căn cứ "đã mua/đã sử dụng"
    public Order Order { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(1000)]
    public string Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

// Phiếu kết quả sau mỗi lần grooming (F21), mỗi lịch hẹn có tối đa một phiếu
public class GroomingReport
{
    public int Id { get; set; }
    public int AppointmentId { get; set; }
    public Appointment Appointment { get; set; }

    [StringLength(300)] public string Skin { get; set; }
    [StringLength(300)] public string Coat { get; set; }
    [StringLength(300)] public string Ears { get; set; }
    [StringLength(300)] public string Nails { get; set; }
    [StringLength(300)] public string Teeth { get; set; }
    [StringLength(1000)] public string NoteForOwner { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
