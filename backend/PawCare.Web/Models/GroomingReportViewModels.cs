using System.ComponentModel.DataAnnotations;

namespace PawCare.Web.Models;

// Form lập phiếu kết quả grooming (F21)
public class GroomingReportForm
{
    public int AppointmentId { get; set; }

    [Display(Name = "Da")]
    [Required(ErrorMessage = "Vui lòng ghi tình trạng da."), StringLength(300, ErrorMessage = "Tình trạng da tối đa 300 ký tự.")]
    public string Skin { get; set; }

    [Display(Name = "Lông")]
    [Required(ErrorMessage = "Vui lòng ghi tình trạng lông."), StringLength(300, ErrorMessage = "Tình trạng lông tối đa 300 ký tự.")]
    public string Coat { get; set; }

    [Display(Name = "Tai")]
    [Required(ErrorMessage = "Vui lòng ghi tình trạng tai."), StringLength(300, ErrorMessage = "Tình trạng tai tối đa 300 ký tự.")]
    public string Ears { get; set; }

    [Display(Name = "Móng")]
    [Required(ErrorMessage = "Vui lòng ghi tình trạng móng."), StringLength(300, ErrorMessage = "Tình trạng móng tối đa 300 ký tự.")]
    public string Nails { get; set; }

    [Display(Name = "Răng")]
    [Required(ErrorMessage = "Vui lòng ghi tình trạng răng."), StringLength(300, ErrorMessage = "Tình trạng răng tối đa 300 ký tự.")]
    public string Teeth { get; set; }

    [Display(Name = "Ghi chú cho chủ")]
    [StringLength(1000, ErrorMessage = "Ghi chú tối đa 1000 ký tự.")]
    public string NoteForOwner { get; set; }
}

// Một buổi làm đẹp của bé trong lịch sử (các dịch vụ cùng một đơn gộp thành một buổi)
public class GroomingSessionItem
{
    public DateTime Date { get; set; }
    public string Services { get; set; }
    public string GroomerName { get; set; }
    public GroomingReport Report { get; set; }   // Null nếu salon chưa lập phiếu
}
