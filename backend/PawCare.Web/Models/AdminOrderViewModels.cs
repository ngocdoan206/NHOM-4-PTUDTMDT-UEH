using System.ComponentModel.DataAnnotations;

namespace PawCare.Web.Models;

public class AdminOrderFilterViewModel
{
    public string Search { get; set; }
    public string OrderType { get; set; } = "all"; // "all", "appointment", "product"
    public string Status { get; set; } = "all";
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;

    public int TotalItems { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalItems / PageSize));
    public List<AdminOrderRowDto> Orders { get; set; } = new();
}

public class AdminOrderRowDto
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerEmail { get; set; }
    public bool IsAppointment { get; set; }
    public bool IsWalkIn { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public string ServiceOrSummary { get; set; } = string.Empty;
    public string GroomerName { get; set; }
    public decimal TotalAmount { get; set; }
    public string StatusKey { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public string StatusBadgeClass { get; set; } = "bg-secondary";
}

public class AdminOrderDetailViewModel
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerEmail { get; set; }
    public bool IsAppointment { get; set; }
    public bool IsWalkIn { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string PaymentMethodLabel { get; set; } = string.Empty;
    public string Note { get; set; }

    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; }
    public string VoucherCode { get; set; }

    public string StatusKey { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;

    public int? AppointmentId { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string ServiceName { get; set; }
    public string GroomerName { get; set; }
    public string PetSummary { get; set; }

    public bool CanAdjustPrice { get; set; }
    public bool IsPendingPriceApproval { get; set; }
    public decimal? ProposedNewPrice { get; set; }
    public string PriceAdjustmentReason { get; set; }

    public string NextStatusKey { get; set; }
    public string NextStatusButtonLabel { get; set; }
    public bool CanExecuteNextStep { get; set; }
    public string BlockedStepReason { get; set; }

    public bool CanMarkNoShow { get; set; }
    public bool CanMarkDeliveryFailed { get; set; }
    public bool CanRetryDelivery { get; set; }
    public bool CanCancel { get; set; }
    public bool CanCreateResultReport { get; set; }

    public List<AdminOrderLineDto> Items { get; set; } = new();
}

public class AdminOrderLineDto
{
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}

public class CheckInPriceAdjustmentDto
{
    public int OrderId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá dịch vụ mới.")]
    [Range(0, 100000000, ErrorMessage = "Giá mới không được âm.")]
    public decimal NewPrice { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập lý do điều chỉnh giá.")]
    [StringLength(300, ErrorMessage = "Lý do không được vượt quá 300 ký tự.")]
    public string Reason { get; set; } = string.Empty;

    public bool AgreedAtCounter { get; set; }
}

public class AdminScheduleBoardViewModel
{
    public string ViewMode { get; set; } = "day";
    public DateOnly SelectedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly WeekStartDate { get; set; }
    public DateOnly WeekEndDate => WeekStartDate.AddDays(6);

    public TimeOnly GridStart { get; set; } = new(6, 0);
    public TimeOnly GridEnd { get; set; } = new(22, 0);
    public int PixelsPer15Min { get; set; } = 20;

    public List<GroomerDayColumnDto> DayColumns { get; set; } = new();
    public List<GroomerWeekRowDto> WeekRows { get; set; } = new();
}

public class GroomerDayColumnDto
{
    public int GroomerId { get; set; }
    public string GroomerName { get; set; } = string.Empty;
    public bool IsDayOff { get; set; }
    public string DayOffReason { get; set; }
    public TimeOnly? ShiftStart { get; set; }
    public TimeOnly? ShiftEnd { get; set; }
    public TimeOnly? BreakStart { get; set; }
    public TimeOnly? BreakEnd { get; set; }
    public List<ScheduleAppointmentBlockDto> Blocks { get; set; } = new();
}

public class ScheduleAppointmentBlockDto
{
    public int OrderId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public string StatusKey { get; set; } = string.Empty;
    public string StatusLabel { get; set; } = string.Empty;
    public int TopPx { get; set; }
    public int HeightPx { get; set; }
}

public class GroomerWeekRowDto
{
    public int GroomerId { get; set; }
    public string GroomerName { get; set; } = string.Empty;
    public List<GroomerWeekCellDto> Days { get; set; } = new();
}

public class GroomerWeekCellDto
{
    public DateOnly Date { get; set; }
    public bool IsDayOff { get; set; }
    public string ShiftText { get; set; } = "Nghỉ";
    public List<ScheduleAppointmentBlockDto> Appointments { get; set; } = new();
}

public class WalkInBookingViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên khách hàng.")]
    [StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [StringLength(20)]
    public string CustomerPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn dịch vụ.")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên thú cưng.")]
    [StringLength(50)]
    public string PetName { get; set; } = string.Empty;

    public PetSpecies PetSpecies { get; set; } = PetSpecies.Cho;
    public decimal PetWeightKg { get; set; } = 5.0m;
    public CoatLength PetCoat { get; set; } = CoatLength.Ngan;
    public int? GroomerId { get; set; }
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public TimeOnly TimeSlot { get; set; }
    public string Note { get; set; }
}