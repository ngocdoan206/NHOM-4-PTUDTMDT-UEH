using System.ComponentModel.DataAnnotations;
using PawCare.Web.Models;


namespace PawCare.Web.ViewModels;


// Bộ lọc và dữ liệu trang danh sách Dịch vụ & Sản phẩm (F13)
public class AdminProductListViewModel
{
    public ItemType? Type { get; set; }
    public string Keyword { get; set; }
    public string Status { get; set; } // "all", "active", "hidden", "lowstock"


    public int TotalCount { get; set; }
    public int ServiceCount { get; set; }
    public int ProductCount { get; set; }
    public int LowStockCount { get; set; }


    // Số đếm cho các tab, tính theo loại đang xem (không phụ thuộc từ khóa)
    public int ScopeActiveCount { get; set; }
    public int ScopeHiddenCount { get; set; }
    public int ScopeLowStockCount { get; set; }


    public List<AdminProductRowViewModel> Items { get; set; } = new();
}


public class AdminProductRowViewModel
{
    public int Id { get; set; }
    public string Sku { get; set; }
    public string Name { get; set; }
    public ItemType Type { get; set; }
    public string CategoryName { get; set; }
    public PetSpecies? Species { get; set; }
    public decimal Price { get; set; }
    public decimal CurrentPrice { get; set; }
    public bool IsOnSale { get; set; }
    public int DiscountPercent { get; set; }
    public bool IsPriceFrom { get; set; }
    public int SurchargeMultiplier { get; set; }
    public int? DurationMinutes { get; set; }
    public int? Stock { get; set; }
    public int LowStockThreshold { get; set; }
    public bool IsLowStock { get; set; }
    public string ImageUrl { get; set; }
    public bool IsActive { get; set; }
    public bool HasHistory { get; set; } // Đã phát sinh đơn hàng, lịch hẹn hoặc đánh giá
}


// Form Thêm / Chỉnh sửa Dịch vụ & Sản phẩm (F13)
public class AdminProductFormViewModel
{
    public int? Id { get; set; }


    [Required(ErrorMessage = "Vui lòng nhập mã SKU.")]
    [StringLength(20, ErrorMessage = "SKU tối đa 20 ký tự.")]
    [Display(Name = "Mã SKU")]
    public string Sku { get; set; }


    [Required(ErrorMessage = "Vui lòng nhập tên mặt hàng.")]
    [StringLength(150, ErrorMessage = "Tên tối đa 150 ký tự.")]
    [Display(Name = "Tên dịch vụ / sản phẩm")]
    public string Name { get; set; }


    [Required(ErrorMessage = "Vui lòng chọn loại mặt hàng.")]
    [Display(Name = "Loại mặt hàng")]
    public ItemType Type { get; set; } = ItemType.DichVu;


    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    [Display(Name = "Danh mục")]
    public int CategoryId { get; set; }


    [Display(Name = "Loài áp dụng")]
    public PetSpecies? Species { get; set; }


    [Required(ErrorMessage = "Vui lòng nhập giá gốc.")]
    [Range(0, 1000000000, ErrorMessage = "Giá gốc không được âm.")]
    [Display(Name = "Giá gốc (VNĐ)")]
    public decimal Price { get; set; }


    [Display(Name = "Hiển thị nhãn 'Giá từ...'")]
    public bool IsPriceFrom { get; set; }


    [Range(0, 1000000000, ErrorMessage = "Giá khuyến mãi không được âm.")]
    [Display(Name = "Giá khuyến mãi (VNĐ)")]
    public decimal? SalePrice { get; set; }


    [Display(Name = "Bắt đầu khuyến mãi")]
    public DateTime? SaleStartAt { get; set; }


    [Display(Name = "Kết thúc khuyến mãi")]
    public DateTime? SaleEndAt { get; set; }


    // Dành riêng cho Dịch vụ
    [Display(Name = "Thời lượng (phút)")]
    public int? DurationMinutes { get; set; }


    [Display(Name = "Quy tắc tính giá dịch vụ")]
    public int SurchargeMultiplier { get; set; } // 0: Cố định, 1: + Phụ thu x1, 2: Combo x2


    // Dành riêng cho Sản phẩm
    [Display(Name = "Số lượng tồn kho")]
    public int? Stock { get; set; }


    [Range(0, 100000, ErrorMessage = "Ngưỡng báo sắp hết không được âm.")]
    [Display(Name = "Ngưỡng báo sắp hết")]
    public int LowStockThreshold { get; set; } = 10;


    [StringLength(2000, ErrorMessage = "Mô tả tối đa 2000 ký tự.")]
    [Display(Name = "Mô tả chi tiết")]
    public string Description { get; set; }


    [Display(Name = "Nổi bật trên trang chủ")]
    public bool IsFeatured { get; set; }


    [Display(Name = "Đang hiển thị cho khách")]
    public bool IsActive { get; set; } = true;


    [Display(Name = "Ảnh đại diện")]
    public IFormFile ImageFile { get; set; }


    public string ExistingImageUrl { get; set; }


    // Dữ liệu dropdown & tham chiếu phụ thu SurchargeRule từ DB
    public List<CategoryOptionItem> Categories { get; set; } = new();
    public List<SurchargeRule> SurchargeRules { get; set; } = new();
}


public class CategoryOptionItem
{
    public int Id { get; set; }
    public string Name { get; set; }
    public ItemType Type { get; set; }
}


// ==================== F14: QUẢN LÝ GROOMER & LỊCH LÀM VIỆC ====================


public class AdminGroomerListViewModel
{
    public string Keyword { get; set; }
    public string Status { get; set; } = "all"; // "all", "active", "inactive"
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
    public List<AdminGroomerRowViewModel> Items { get; set; } = new();
}


public class AdminGroomerRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Title { get; set; }
    public int ExperienceYears { get; set; }
    public string PhotoUrl { get; set; }
    public string Specialties { get; set; }
    public bool IsActive { get; set; }
    public List<string> ServiceNames { get; set; } = new();
    public string WeeklyShiftSummary { get; set; }
    public int UpcomingAppointmentCount { get; set; }
}


public class AdminGroomerFormViewModel
{
    public int? Id { get; set; }


    [Required(ErrorMessage = "Vui lòng nhập họ tên Groomer.")]
    [StringLength(100, ErrorMessage = "Tên tối đa 100 ký tự.")]
    [Display(Name = "Họ tên Groomer")]
    public string Name { get; set; }


    [StringLength(50, ErrorMessage = "Chức danh tối đa 50 ký tự.")]
    [Display(Name = "Chức danh")]
    public string Title { get; set; }


    [Range(0, 50, ErrorMessage = "Số năm kinh nghiệm từ 0 đến 50.")]
    [Display(Name = "Số năm kinh nghiệm")]
    public int ExperienceYears { get; set; }


    [StringLength(300, ErrorMessage = "Thế mạnh tối đa 300 ký tự.")]
    [Display(Name = "Thế mạnh (cách nhau bằng dấu phẩy)")]
    public string Specialties { get; set; }


    [StringLength(300, ErrorMessage = "Đường dẫn ảnh tối đa 300 ký tự.")]
    [Display(Name = "Ảnh đại diện (URL hoặc chọn tệp)")]
    public string PhotoUrl { get; set; }


    [Display(Name = "Tải ảnh đại diện mới")]
    public IFormFile PhotoFile { get; set; }


    [StringLength(500, ErrorMessage = "Giới thiệu tối đa 500 ký tự.")]
    [Display(Name = "Giới thiệu ngắn")]
    public string Bio { get; set; }


    [Display(Name = "Đang hoạt động (nhận lịch)")]
    public bool IsActive { get; set; } = true;


    [Display(Name = "Dịch vụ có thể thực hiện")]
    public List<int> SelectedServiceIds { get; set; } = new();


    public List<GroomerServiceOption> AvailableServices { get; set; } = new();
}


public class GroomerServiceOption
{
    public int Id { get; set; }
    public string Sku { get; set; }
    public string Name { get; set; }
    public int? DurationMinutes { get; set; }
    public bool IsActive { get; set; }
}


// Trang chi tiết & quản lý Ca làm hằng tuần + Ngày nghỉ của một Groomer
public class AdminGroomerScheduleViewModel
{
    public int GroomerId { get; set; }
    public string GroomerName { get; set; }
    public string GroomerTitle { get; set; }
    public string PhotoUrl { get; set; }
    public bool IsActive { get; set; }
    public List<string> ServiceNames { get; set; } = new();


    // 7 ngày trong tuần (Thứ 2 -> Chủ nhật)
    public List<WorkShiftDayInput> WeeklyShifts { get; set; } = new();


    // Danh sách ngày nghỉ riêng
    public List<GroomerDayOffItem> DaysOff { get; set; } = new();


    // Form thêm ngày nghỉ mới
    [Display(Name = "Ngày nghỉ")]
    public DateOnly NewDayOffDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));


    [StringLength(200, ErrorMessage = "Lý do tối đa 200 ký tự.")]
    [Display(Name = "Lý do nghỉ")]
    public string NewDayOffReason { get; set; }


    // Danh sách lịch hẹn sắp tới để Admin quan sát trực quan
    public List<UpcomingAppointmentItem> UpcomingAppointments { get; set; } = new();
}


public class WorkShiftDayInput
{
    public int? ShiftId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public string DayLabel { get; set; }
    public bool IsWorking { get; set; }
    public string StartTime { get; set; } = "08:00";
    public string EndTime { get; set; } = "17:00";
    public string BreakStart { get; set; } = "12:00";
    public string BreakEnd { get; set; } = "13:00";
}


public class GroomerDayOffItem
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public string Reason { get; set; }
}


public class UpcomingAppointmentItem
{
    public int Id { get; set; }
    public string OrderCode { get; set; }
    public string ServiceName { get; set; }
    public string PetName { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public OrderStatus Status { get; set; }
}

// ==================== F15: QUẢN LÝ ĐƠN & LỊCH HẸN ====================

public class AdminOrderListViewModel
{
    public OrderStatus? Status { get; set; }
    public string OrderType { get; set; } = "all"; // "all", "service", "product", "walkin"
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public string Keyword { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;
    public int TotalItems { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalItems / PageSize);

    // Số đơn hiện trên các tab (tính trên toàn bộ đơn, không phụ thuộc bộ lọc)
    public int CountAll { get; set; }
    public int CountService { get; set; }
    public int CountProduct { get; set; }
    public int CountWalkIn { get; set; }

    public List<AdminOrderRowViewModel> Items { get; set; } = new();
}

public class AdminOrderRowViewModel
{
    public int Id { get; set; }
    public string Code { get; set; }
    public string CustomerName { get; set; }
    public string CustomerPhone { get; set; }
    public string CustomerEmail { get; set; }
    public bool HasAppointments { get; set; }
    public bool HasProducts { get; set; }
    public bool IsWalkIn { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? FirstAppointmentAt { get; set; }
    public string SummaryText { get; set; }
    public decimal Total { get; set; }
    public OrderStatus Status { get; set; }
    public DeliveryStatus? DeliveryStatus { get; set; }
    public FulfillmentMethod FulfillmentMethod { get; set; }
    public DateTime? PickupDueAt { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
}

public class AdminOrderDetailViewModel
{
    public int Id { get; set; }
    public string Code { get; set; }
    public string UserId { get; set; }
    public string CustomerName { get; set; }
    public string CustomerPhone { get; set; }
    public string CustomerEmail { get; set; }
    public bool IsWalkIn { get; set; }

    public string ReceiverName { get; set; }
    public string ReceiverPhone { get; set; }
    public string ShippingAddress { get; set; }
    public string ShippingZoneName { get; set; }

    public OrderStatus Status { get; set; }
    public DeliveryStatus? DeliveryStatus { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public FulfillmentMethod FulfillmentMethod { get; set; }
    public DateTime? PickupDueAt { get; set; }   // Hạn lấy hàng của đơn lấy tại tiệm
    public PaymentMethod PaymentMethod { get; set; }
    public string VnPayDenMuonNhan { get; set; }  // Nhãn khi tiền VNPay về muộn; trống nếu không có
    public decimal VnPayDenMuon { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }
    public string VoucherCode { get; set; }
    public string Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public List<AdminOrderProductLine> Products { get; set; } = new();
    public List<AdminOrderAppointmentLine> Appointments { get; set; } = new();
    public AdminOrderDiem DiemThanhVien { get; set; }   // Điểm thành viên của đơn; null nếu đơn chưa được cộng điểm

    // Các hành động hợp lệ tiếp theo cho trạng thái đơn/lịch hẹn
    public bool CanCheckIn { get; set; }
    public bool CanStartWork { get; set; }
    public bool CanMarkReady { get; set; }
    public bool CanComplete { get; set; }
    public bool CanMarkNoShow { get; set; }
    public bool CanCancel { get; set; }
    public string BlockedReason { get; set; }

    // Bước 3: cọc, hoàn tiền, lỡ hẹn
    public decimal DepositAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public TrangThaiHoan RefundStatus { get; set; }
    public bool CoTinhLoi { get; set; }
    public bool CanCheckInPets { get; set; }      // Có thể check-in riêng từng bé
    public bool CanUndoNoShow { get; set; }       // Có lịch Không đến còn trong 24 giờ hoàn tác
    public decimal AdminCancelRefund { get; set; } // Số được hoàn nếu tiệm hủy lúc này (100% số đã trả)
    public int UserNoShowCount { get; set; }      // Số lần không đến hiện tại của tài khoản
}

public class AdminOrderProductLine
{
    public int ProductId { get; set; }
    public string Sku { get; set; }
    public string ProductName { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
}

public class AdminOrderAppointmentLine
{
    public int Id { get; set; }
    public string PetName { get; set; }
    public PetSpecies PetSpecies { get; set; }
    public decimal WeightKg { get; set; }
    public CoatLength Coat { get; set; }
    public string ServiceName { get; set; }
    public int DurationMinutes { get; set; }
    public string GroomerName { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public decimal Price { get; set; }
    public decimal? AdjustedPrice { get; set; }
    public string AdjustmentNote { get; set; }
    public bool IsAdjustmentConfirmed { get; set; }
    public OrderStatus Status { get; set; }
    public bool HasReport { get; set; }
}

// Lịch theo ngày & tuần (/Admin/Orders/Schedule)
public class AdminScheduleViewModel
{
    public string Mode { get; set; } = "day"; // "day" hoặc "week"
    public DateOnly SelectedDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly WeekStart { get; set; }
    public DateOnly WeekEnd { get; set; }
    public int? FilterGroomerId { get; set; }
    public OrderStatus? FilterStatus { get; set; }

    public List<GroomerFilterOption> AllGroomers { get; set; } = new();
    public List<DayScheduleGroomerColumn> DayColumns { get; set; } = new();
    public List<WeekScheduleGroomerRow> WeekRows { get; set; } = new();

    // Bước 3: danh sách chờ tại quầy (cột bên) và dịch vụ để chọn khi thêm khách chờ
    public List<PawCare.Web.Services.DongCho> Waitlist { get; set; } = new();
    public List<GroomerFilterOption> WaitServices { get; set; } = new();
}

public class GroomerFilterOption
{
    public int Id { get; set; }
    public string Name { get; set; }
}

public class DayScheduleGroomerColumn
{
    public int GroomerId { get; set; }
    public string GroomerName { get; set; }
    public bool IsDayOff { get; set; }
    public string DayOffReason { get; set; }
    public TimeOnly? ShiftStart { get; set; }
    public TimeOnly? ShiftEnd { get; set; }
    public TimeOnly? BreakStart { get; set; }
    public TimeOnly? BreakEnd { get; set; }
    public List<ScheduleAppointmentBlock> Blocks { get; set; } = new();
}

public class WeekScheduleGroomerRow
{
    public int GroomerId { get; set; }
    public string GroomerName { get; set; }
    public List<WeekScheduleDayCell> Days { get; set; } = new();
}

public class WeekScheduleDayCell
{
    public DateOnly Date { get; set; }
    public bool IsDayOff { get; set; }
    public string DayOffReason { get; set; }
    public string ShiftText { get; set; }
    public List<ScheduleAppointmentBlock> Blocks { get; set; } = new();
}

public class ScheduleAppointmentBlock
{
    public int AppointmentId { get; set; }
    public int OrderId { get; set; }
    public string OrderCode { get; set; }
    public string CustomerName { get; set; }
    public string PetName { get; set; }
    public string ServiceName { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public OrderStatus Status { get; set; }
    public bool IsWalkIn { get; set; }
}

// Tạo lịch nhanh tại quầy (/Admin/Orders/WalkIn)
public class AdminWalkInViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên khách hàng.")]
    [StringLength(100, ErrorMessage = "{0} tối đa {1} ký tự.")]
    [Display(Name = "Tên khách hàng")]
    public string GuestName { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại khách.")]
    [StringLength(20, ErrorMessage = "{0} tối đa {1} ký tự.")]
    [SoDienThoaiVN] // Quy tắc chung (Helpers/PhoneHelper); lưu dạng 0xxxxxxxxx
    [Display(Name = "Số điện thoại")]
    public string GuestPhone { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên thú cưng.")]
    [StringLength(50, ErrorMessage = "{0} tối đa {1} ký tự.")]
    [Display(Name = "Tên thú cưng")]
    public string PetName { get; set; }

    [Display(Name = "Loài")]
    public PetSpecies PetSpecies { get; set; } = PetSpecies.Cho;

    [Range(1, 70, ErrorMessage = "Cân nặng từ 1 đến 70 kg.")]
    [Display(Name = "Cân nặng (kg)")]
    public decimal WeightKg { get; set; } = 5;

    [Display(Name = "Độ dài lông")]
    public CoatLength Coat { get; set; } = CoatLength.Ngan;

    [Required(ErrorMessage = "Vui lòng chọn dịch vụ.")]
    [Display(Name = "Dịch vụ")]
    public int ServiceId { get; set; }

    [Display(Name = "Groomer thực hiện (để trống = Bất kỳ)")]
    public int? GroomerId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn ngày hẹn.")]
    [Display(Name = "Ngày hẹn")]
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Vui lòng chọn khung giờ trống.")]
    [Display(Name = "Giờ bắt đầu")]
    public string StartTime { get; set; }

    [StringLength(500, ErrorMessage = "{0} tối đa {1} ký tự.")]
    [Display(Name = "Ghi chú tại quầy")]
    public string Note { get; set; }

    public List<WalkInServiceOption> Services { get; set; } = new();
    public List<GroomerFilterOption> Groomers { get; set; } = new();
    public List<string> AvailableSlots { get; set; } = new();
    public decimal? EstimatedPrice { get; set; }
}

public class WalkInServiceOption
{
    public int Id { get; set; }
    public string Sku { get; set; }
    public string Name { get; set; }
    public decimal CurrentPrice { get; set; }
    public int DurationMinutes { get; set; }
    public int SurchargeMultiplier { get; set; }
}

public class AdminDashboardViewModel
{
    public string Period { get; set; } = "day"; // "day", "week", "month"
    public DateOnly AnchorDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly RangeStartDate { get; set; }
    public DateOnly RangeEndDate { get; set; }
    public string RangeLabel { get; set; } = string.Empty;

    // 1. Doanh thu: tổng tiền các đơn từ "Đã xác nhận" đến "Hoàn tất", không tính hủy và không đến
    public decimal TotalRevenue { get; set; }

    // 2. Số đơn, kèm số đơn lịch hẹn
    public int TotalOrders { get; set; }
    public int AppointmentOrders { get; set; }
    public int ProductOrders => Math.Max(0, TotalOrders - AppointmentOrders);

    // 3. Sản phẩm bán chạy nhất, kèm bảng Top 5
    public TopProductRowDto BestSellingProduct { get; set; }
    public List<TopProductRowDto> TopProducts { get; set; } = new();

    // 4. Sản phẩm chờ giao: số sản phẩm trong đơn Chờ lấy hàng / Đang giao (tính tại thời điểm hiện tại)
    public int PendingDeliveryProductQty { get; set; }
    public int AwaitingPickupQty { get; set; }
    public int ShippingQty { get; set; }

    // 5. Khách hàng có đơn trong kỳ, kèm số tài khoản mới
    public int ActiveCustomersCount { get; set; }
    public int NewCustomersCount { get; set; }

    // 6. Danh sách sản phẩm sắp hết hàng (tính tại thời điểm hiện tại)
    public List<LowStockProductRowDto> LowStockProducts { get; set; } = new();

    // 7. Dữ liệu biểu đồ cột doanh thu Chart.js + Xem dạng bảng
    public List<RevenueChartPointDto> RevenueSeries { get; set; } = new();
    public bool HasRevenueData => RevenueSeries.Any(x => x.Revenue > 0);

    // Dải "Cần xử lý" (chỉ đếm, không phụ thuộc bộ lọc kỳ)
    public int PendingPaymentCount { get; set; }      // Đơn chờ thanh toán còn hạn giữ chỗ
    public int AwaitingPickupOrderCount { get; set; } // Đơn sản phẩm chờ lấy hàng
    public int PriceToConfirmCount { get; set; }      // Lịch có giá điều chỉnh, khách chưa xác nhận
    public int LowStockCount => LowStockProducts.Count;
}

public class TopProductRowDto
{
    public int Rank { get; set; }
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

public class LowStockProductRowDto
{
    public int ProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Stock { get; set; }
    public int LowStockThreshold { get; set; }
}

public class RevenueChartPointDto
{
    public string Label { get; set; } = string.Empty;
    public string FullLabel { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
    public int OrderCount { get; set; }
}

// Các số đếm hiện trên menu trái và dải "Cần xử lý" của trang quản trị (chỉ đọc)
public class AdminAttentionCounts
{
    public int PendingPayment { get; set; }
    public int AwaitingPickupOrders { get; set; }
    public int PriceToConfirm { get; set; }
    public int LowStock { get; set; }
    public int TodayAppointments { get; set; }
}
