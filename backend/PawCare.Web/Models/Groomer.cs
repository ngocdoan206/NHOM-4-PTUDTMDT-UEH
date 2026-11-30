using System.ComponentModel.DataAnnotations;

namespace PawCare.Web.Models;

// Nhân viên grooming (F14); không có tài khoản đăng nhập, do Admin quản lý
public class Groomer
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; }

    [StringLength(50)]
    public string Title { get; set; }         // Groomer trưởng, Groomer...

    public int ExperienceYears { get; set; }

    [StringLength(500)]
    public string Bio { get; set; }

    [StringLength(300)]
    public string PhotoUrl { get; set; }

    [StringLength(300)]
    public string Specialties { get; set; }   // Các thế mạnh, cách nhau bằng dấu phẩy

    public bool IsActive { get; set; } = true;

    public ICollection<GroomerService> Services { get; set; } = new List<GroomerService>();
    public ICollection<WorkShift> Shifts { get; set; } = new List<WorkShift>();
    public ICollection<GroomerDayOff> DaysOff { get; set; } = new List<GroomerDayOff>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}

// Groomer nào làm được dịch vụ nào (bảng nối nhiều-nhiều)
public class GroomerService
{
    public int GroomerId { get; set; }
    public Groomer Groomer { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; }
}

// Ca làm việc lặp lại hằng tuần; ngày không có ca = ngày nghỉ cố định (F14, đầu vào của F08)
public class WorkShift
{
    public int Id { get; set; }
    public int GroomerId { get; set; }
    public Groomer Groomer { get; set; }

    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public TimeOnly? BreakStart { get; set; } // Nghỉ trưa: không nhận lịch trong khoảng này
    public TimeOnly? BreakEnd { get; set; }
}

// Ngày nghỉ riêng của groomer (phép, ốm...)
public class GroomerDayOff
{
    public int Id { get; set; }
    public int GroomerId { get; set; }
    public Groomer Groomer { get; set; }
    public DateOnly Date { get; set; }

    [StringLength(200)]
    public string Reason { get; set; }
}
