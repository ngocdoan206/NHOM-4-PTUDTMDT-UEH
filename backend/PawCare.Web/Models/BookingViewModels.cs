using System.ComponentModel.DataAnnotations;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Models;

// Dữ liệu cho trang chọn giờ (F08)
public class BookingPageViewModel
{
    public List<Product> AllServices { get; set; } = new();     // Bước 1: danh sách dịch vụ để chọn
    public List<Product> Selected { get; set; } = new();        // Các dịch vụ đã chọn, đúng thứ tự
    public List<Groomer> Groomers { get; set; } = new();        // Groomer làm được toàn bộ dịch vụ đã chọn
    public List<Pet> Pets { get; set; } = new();                // Hồ sơ bé của khách đang đăng nhập (F03)
    public int TotalMinutes { get; set; }
    public decimal EstimatedPrice { get; set; }                 // Giá tạm tính: theo bé nếu đã biết bé, không thì giá gốc
    // Giá từng dịch vụ theo thông tin bé (cùng cách tính với trang Báo giá F07). Rỗng khi chưa biết bé.
    public List<QuoteBreakdownResult> PriceLines { get; set; } = new();
    public string PriceError { get; set; }                      // Lỗi tính giá (ví dụ cân nặng ngoài 1–70 kg)
    public DateOnly MinDate { get; set; }
    public DateOnly MaxDate { get; set; }

    // Giữ lại lựa chọn khi giữ chỗ thất bại
    public DateOnly? SelectedDate { get; set; }
    public int GroomerId { get; set; }
    public string Error { get; set; }
    public List<SlotOption> Suggestions { get; set; } = new();
    public HoldForm Form { get; set; } = new();
}

// Dữ liệu khách gửi lên khi bấm giữ chỗ. Chỉ nhận lựa chọn, giá do máy chủ tự lấy từ CSDL.
public class HoldForm
{
    public List<int> ServiceIds { get; set; } = new();
    public int GroomerId { get; set; }                          // 0 = "Bất kỳ"
    public string StartAt { get; set; }                         // yyyy-MM-ddTHH:mm

    public int? PetId { get; set; }                             // Chọn từ hồ sơ bé...
    [StringLength(50, ErrorMessage = "{0} tối đa {1} ký tự.")] public string PetName { get; set; }      // ...hoặc nhập tay
    public PetSpecies? PetSpecies { get; set; }
    [Range(1, 70, ErrorMessage = "Cân nặng phải nằm trong khoảng từ 1 đến 70 kg.")] public decimal? WeightKg { get; set; }
    public CoatLength? Coat { get; set; }
}
