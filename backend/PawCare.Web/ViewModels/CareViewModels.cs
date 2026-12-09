using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Dữ liệu khách nhập ở trang Lộ trình (gửi bằng GET nên có thể lưu/chia sẻ đường dẫn)
public class CareForm
{
    public PetSpecies Species { get; set; } = PetSpecies.Cho;
    public string Breed { get; set; }
    public string WeightText { get; set; }     // Nhận cả "6.5" và "6,5" nên đọc dạng chuỗi
    public CoatLength Coat { get; set; } = CoatLength.Ngan;
    public DateOnly? LastDate { get; set; }    // Lần làm đẹp gần nhất; để trống = tính từ hôm nay
}

// Một mốc nhắc làm đẹp
public class CareMilestone
{
    public DateOnly Date { get; set; }
    public bool IsGrooming { get; set; }       // true: cắt tỉa + tắm, false: chỉ tắm
    public string Title { get; set; }
    public int ServiceId { get; set; }
    public string ServiceName { get; set; }
    public decimal Price { get; set; }         // Giá dự kiến, tính ở máy chủ
    public bool Overdue { get; set; }          // Đã quá hạn, mốc được dời về hôm nay
    public string BookUrl { get; set; }
}

public class CareMonthTotal
{
    public string Label { get; set; }
    public int Count { get; set; }
    public decimal Total { get; set; }
}

public class CareResultViewModel
{
    public bool Submitted { get; set; }
    public List<string> Errors { get; set; } = new();
    public BreedCareCycle Cycle { get; set; }  // null = chưa có dữ liệu cho giống này
    public DateOnly LastDate { get; set; }
    public List<CareMilestone> Milestones { get; set; } = new();
    public List<CareMonthTotal> Months { get; set; } = new();
}
