using System.ComponentModel.DataAnnotations;

namespace PawCare.Web.Models;

// Dòng hiển thị trong danh sách Groomer (/Admin/Groomers)
public class AdminGroomerListItemDto
{
    public int Id { get; set; }
    public string Code => $"GRM-{Id:D3}";
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; }
    public string Bio { get; set; }
    public string AvatarUrl { get; set; }
    public bool IsActive { get; set; }
    public List<string> ServiceNames { get; set; } = new();
    public int WorkingDaysCount { get; set; }
    public int UpcomingAppointmentsCount { get; set; }
}

// Form Thêm / Sửa thông tin Groomer & Phân công dịch vụ
public class AdminGroomerFormViewModel
{
    public int Id { get; set; }
    public bool IsEdit => Id > 0;

    [Required(ErrorMessage = "Vui lòng nhập họ tên Groomer.")]
    [StringLength(100, ErrorMessage = "Họ tên không được vượt quá 100 ký tự.")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(15, ErrorMessage = "Số điện thoại không được vượt quá 15 ký tự.")]
    [RegularExpression(@"^(0|\+84)[0-9]{8,11}$", ErrorMessage = "Số điện thoại không đúng định dạng Việt Nam.")]
    public string Phone { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả chuyên môn không được vượt quá 500 ký tự.")]
    public string Bio { get; set; }

    public string AvatarUrl { get; set; }
    public bool IsActive { get; set; } = true;

    // Danh sách ID các dịch vụ Groomer có thể thực hiện
    public List<int> SelectedServiceIds { get; set; } = new();
    public List<ServiceCheckboxDto> AvailableServices { get; set; } = new();
}

public class ServiceCheckboxDto
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public bool IsSelected { get; set; }
}

// Form thêm / cập nhật 1 ca làm việc theo thứ trong tuần
public class GroomerShiftInputDto
{
    public int GroomerId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu ca.")]
    public TimeOnly StartTime { get; set; } = new(8, 0);

    [Required(ErrorMessage = "Vui lòng chọn giờ kết thúc ca.")]
    public TimeOnly EndTime { get; set; } = new(17, 0);

    public TimeOnly? BreakStart { get; set; }
    public TimeOnly? BreakEnd { get; set; }
}

// Form thêm ngày nghỉ riêng
public class GroomerDayOffInputDto
{
    public int GroomerId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày nghỉ.")]
    public DateOnly OffDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [StringLength(200, ErrorMessage = "Lý do nghỉ không được vượt quá 200 ký tự.")]
    public string Reason { get; set; }
}

// ViewModel màn hình Quản lý Lịch làm việc & Ngày nghỉ của 1 Groomer (/Admin/Groomers/LichLamViec/{id})
public class GroomerSchedulePageViewModel
{
    public int GroomerId { get; set; }
    public string GroomerCode => $"GRM-{GroomerId:D3}";
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; }
    public bool IsActive { get; set; }
    public List<string> AssignedServices { get; set; } = new();

    public List<WeeklyShiftDisplayDto> WeeklyShifts { get; set; } = new();
    public List<DayOffDisplayDto> DayOffs { get; set; } = new();
    public List<UpcomingAppointmentSummaryDto> UpcomingAppointments { get; set; } = new();

    public GroomerShiftInputDto ShiftInput { get; set; } = new();
    public GroomerDayOffInputDto DayOffInput { get; set; } = new();
}

public class WeeklyShiftDisplayDto
{
    public DayOfWeek DayOfWeek { get; set; }
    public string DayLabel { get; set; } = string.Empty;
    public int? ScheduleId { get; set; }
    public bool HasShift => ScheduleId.HasValue;
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public TimeOnly? BreakStart { get; set; }
    public TimeOnly? BreakEnd { get; set; }
}

public class DayOffDisplayDto
{
    public int Id { get; set; }
    public DateOnly OffDate { get; set; }
    public string Reason { get; set; }
}

public class UpcomingAppointmentSummaryDto
{
    public int Id { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
}

// DTO chuẩn hóa cung cấp dữ liệu lịch làm việc & khung giờ trống cho F08 (/Booking)
public class GroomerAvailabilityDto
{
    public int GroomerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Bio { get; set; }
    public string AvatarUrl { get; set; }
    public DateOnly Date { get; set; }
    public bool IsWorkingDay { get; set; }
    public string UnavailableReason { get; set; }
    public TimeOnly? ShiftStart { get; set; }
    public TimeOnly? ShiftEnd { get; set; }
    public TimeOnly? BreakStart { get; set; }
    public TimeOnly? BreakEnd { get; set; }
    public List<TimeOnly> AvailableSlots { get; set; } = new();
}