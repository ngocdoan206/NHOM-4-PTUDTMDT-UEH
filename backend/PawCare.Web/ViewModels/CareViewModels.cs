using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.ViewModels;

// Dữ liệu khách nhập ở trang Lộ trình (gửi bằng GET nên có thể lưu/chia sẻ đường dẫn)
public class CareForm
{
    public PetSpecies Species { get; set; } = PetSpecies.Cho;
    public string Breed { get; set; }          // Bắt buộc, chọn trong danh sách CareBreeds (hoặc "Giống khác / giống lai")
    public string Group { get; set; }          // Khóa nhóm lông, chỉ dùng khi Breed là "Giống khác / giống lai"
    public int? PetId { get; set; }            // Bé lấy từ hồ sơ; controller chỉ giữ lại nếu bé thuộc tài khoản và khớp dữ liệu
    public string WeightText { get; set; }     // Nhận cả "6.5" và "6,5" nên đọc dạng chuỗi
    public CoatLength Coat { get; set; } = CoatLength.Ngan;
    public DateOnly? LastDate { get; set; }    // Lần làm đẹp gần nhất; để trống = tính từ hôm nay
}

// Một mốc làm đẹp trên dòng thời gian
public class CareMilestone
{
    public DateOnly Date { get; set; }
    public bool IsGrooming { get; set; }       // true: cắt tỉa + tắm, false: chỉ tắm
    public string Title { get; set; }
    public string ServiceName { get; set; }
    public decimal Price { get; set; }         // Giá dự kiến, tính ở máy chủ
    public bool Past { get; set; }             // Đã qua so với hôm nay
    public bool Next { get; set; }             // Mốc kế tiếp
    public bool Outside { get; set; }          // Nằm ngoài 90 ngày
    public string BookUrl { get; set; }
}

public class CareMonthTotal
{
    public string Label { get; set; }
    public decimal Total { get; set; }
}

public class CareResultViewModel
{
    public bool Submitted { get; set; }
    public List<string> Errors { get; set; } = new();
    public Dictionary<string, string> FieldErrors { get; set; } = new();   // Lỗi từng ô: Breed, Group, WeightText, LastDate
    public string PetLabel { get; set; }       // Tên giống, hoặc "chó" / "mèo" khi không rõ giống
    public bool UnknownBreed { get; set; }
    public decimal WeightKg { get; set; }
    public CoatGroup Group { get; set; }
    public DateOnly StartDate { get; set; }    // Ngày bắt đầu của khung 90 ngày
    public bool Restarted { get; set; }        // Lần làm gần nhất đã quá 90 ngày nên tính lại từ hôm nay
    public decimal Total { get; set; }         // Tổng các mốc trong 90 ngày
    public List<CareMilestone> Milestones { get; set; } = new();
    public List<CareMonthTotal> Months { get; set; } = new();
}
