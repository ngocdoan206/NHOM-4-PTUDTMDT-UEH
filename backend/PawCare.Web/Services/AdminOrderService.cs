using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

public interface IAdminOrderService
{
    Task<AdminOrderFilterViewModel> GetOrdersAsync(AdminOrderFilterViewModel filter);
    Task<AdminOrderDetailViewModel> GetOrderDetailAsync(int orderId);

    string NextFor(string currentStatus);
    string NextDeliveryStepFor(DeliveryStatus? currentDelivery);

    Task<(bool Success, string Message)> AdvanceAppointmentStatusAsync(int orderId, string targetStatus);
    Task<(bool Success, string Message)> AdvanceProductDeliveryAsync(int orderId, string targetStep);
    Task<(bool Success, string Message)> MarkNoShowAsync(int orderId);
    Task<(bool Success, string Message)> CancelOrderByAdminAsync(int orderId, string reason);
    Task<(bool Success, string Message)> ApplyOrProposeCheckInPriceAsync(CheckInPriceAdjustmentDto dto);
    Task<AdminScheduleBoardViewModel> GetScheduleBoardAsync(string viewMode, DateOnly date);
    Task<List<TimeOnly>> GetWalkInAvailableSlotsAsync(int serviceId, int? groomerId, DateOnly date);
    Task<(bool Success, string Message, int OrderId)> CreateWalkInAppointmentAsync(WalkInBookingViewModel vm);
}

public class AdminOrderService(ApplicationDbContext db) : IAdminOrderService
{
    // Trình tự bắt buộc lịch hẹn: DaXacNhan -> DaCheckIn -> DangThucHien -> SanSangDon -> HoanTat
    public string NextFor(string currentStatus) => currentStatus switch
    {
        "DaXacNhan" => "DaCheckIn",
        "DaCheckIn" => "DangThucHien",
        "DangThucHien" => "SanSangDon",
        "SanSangDon" => "HoanTat",
        _ => null
    };

    // Trình tự giao hàng đơn sản phẩm: ChoLayHang -> DangGiao -> DaGiao (HoanTat) | GiaoThatBai -> DangGiaoLai
    public string NextDeliveryStepFor(DeliveryStatus? currentDelivery) => currentDelivery switch
    {
        null or DeliveryStatus.ChoLayHang => "DangGiao",
        DeliveryStatus.DangGiao => "DaGiao",
        DeliveryStatus.GiaoThatBai => "DangGiaoLai",
        _ => null
    };

    public async Task<AdminOrderFilterViewModel> GetOrdersAsync(AdminOrderFilterViewModel filter)
    {
        filter.Page = Math.Max(1, filter.Page);
        filter.PageSize = Math.Clamp(filter.PageSize, 5, 50);

        var query = db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Appointments).ThenInclude(a => a.Groomer)
            .Include(o => o.Appointments).ThenInclude(a => a.Service)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var kw = filter.Search.Trim();
            query = query.Where(o =>
                o.Code.Contains(kw) ||
                (o.GuestName != null && o.GuestName.Contains(kw)) ||
                (o.GuestPhone != null && o.GuestPhone.Contains(kw)) ||
                (o.ReceiverName != null && o.ReceiverName.Contains(kw)) ||
                (o.ReceiverPhone != null && o.ReceiverPhone.Contains(kw)) ||
                (o.User != null && (
                    (o.User.FullName != null && o.User.FullName.Contains(kw)) ||
                    (o.User.PhoneNumber != null && o.User.PhoneNumber.Contains(kw)) ||
                    (o.User.Email != null && o.User.Email.Contains(kw)))));
        }

        if (filter.OrderType == "appointment")
            query = query.Where(o => o.Appointments.Any());
        else if (filter.OrderType == "product")
            query = query.Where(o => !o.Appointments.Any());

        if (!string.IsNullOrWhiteSpace(filter.Status) && filter.Status != "all")
        {
            query = query.Where(o =>
                (o.Appointments.Any() && o.Appointments.Any(a => a.Status.ToString() == filter.Status)) ||
                (!o.Appointments.Any() && (
                    o.Status.ToString() == filter.Status ||
                    (o.DeliveryStatus.HasValue && o.DeliveryStatus.Value.ToString() == filter.Status))));
        }

        if (filter.FromDate.HasValue)
            query = query.Where(o => o.CreatedAt >= filter.FromDate.Value.ToDateTime(TimeOnly.MinValue));

        if (filter.ToDate.HasValue)
            query = query.Where(o => o.CreatedAt < filter.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));

        filter.TotalItems = await query.CountAsync();

        var rows = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        filter.Orders = rows.Select(o =>
        {
            var appt = o.Appointments.OrderBy(a => a.StartAt).FirstOrDefault();
            bool isAppt = appt != null;

            string statusKey = isAppt
                ? appt.Status.ToString()
                : (o.Status == OrderStatus.HoanTat || o.Status == OrderStatus.DaHuy
                    ? o.Status.ToString()
                    : (o.DeliveryStatus?.ToString() ?? o.Status.ToString()));

            var (label, badge) = MapStatusDisplay(statusKey);

            string custName = o.User?.FullName ?? o.GuestName ?? o.ReceiverName ?? "Khách vãng lai";
            string custPhone = o.User?.PhoneNumber ?? o.GuestPhone ?? o.ReceiverPhone ?? "—";

            return new AdminOrderRowDto
            {
                OrderId = o.Id,
                OrderCode = o.Code,
                CustomerName = custName,
                CustomerPhone = custPhone,
                CustomerEmail = o.User?.Email,
                IsAppointment = isAppt,
                IsWalkIn = (appt != null && appt.IsWalkIn) || string.IsNullOrEmpty(o.UserId),
                CreatedAt = o.CreatedAt,
                ScheduledAt = appt?.StartAt,
                ServiceOrSummary = isAppt
                    ? (appt.Service?.Name ?? "Dịch vụ Grooming")
                    : $"{o.Items.Count} sản phẩm",
                GroomerName = appt?.Groomer?.Name,
                TotalAmount = o.Total,
                StatusKey = statusKey,
                StatusLabel = label,
                StatusBadgeClass = badge
            };
        }).ToList();

        return filter;
    }

    public async Task<AdminOrderDetailViewModel> GetOrderDetailAsync(int orderId)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Voucher)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Appointments).ThenInclude(a => a.Groomer)
            .Include(o => o.Appointments).ThenInclude(a => a.Service)
            .Include(o => o.Appointments).ThenInclude(a => a.Pet)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return null;

        var appt = order.Appointments.OrderBy(a => a.StartAt).FirstOrDefault();
        bool isAppt = appt != null;

        string statusKey = isAppt
            ? appt.Status.ToString()
            : (order.Status == OrderStatus.HoanTat || order.Status == OrderStatus.DaHuy
                ? order.Status.ToString()
                : (order.DeliveryStatus?.ToString() ?? order.Status.ToString()));

        var (statusLabel, _) = MapStatusDisplay(statusKey);
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        var vm = new AdminOrderDetailViewModel
        {
            OrderId = order.Id,
            OrderCode = order.Code,
            CustomerName = order.User?.FullName ?? order.GuestName ?? order.ReceiverName ?? "Khách vãng lai",
            CustomerPhone = order.User?.PhoneNumber ?? order.GuestPhone ?? order.ReceiverPhone ?? "—",
            CustomerEmail = order.User?.Email,
            IsAppointment = isAppt,
            IsWalkIn = (appt != null && appt.IsWalkIn) || string.IsNullOrEmpty(order.UserId),
            CreatedAt = order.CreatedAt,
            DeliveredAt = order.DeliveredAt,
            PaymentMethodLabel = order.PaymentMethod.ToString(),
            Note = order.Note,
            Subtotal = order.Subtotal,
            DiscountAmount = order.Discount,
            ShippingFee = order.ShippingFee,
            TotalAmount = order.Total,
            VoucherCode = order.Voucher?.Code,
            StatusKey = statusKey,
            StatusLabel = statusLabel,
            Items = order.Items.Select(i => new AdminOrderLineDto
            {
                ItemName = i.Product?.Name ?? $"Sản phẩm #{i.ProductId}",
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        if (isAppt)
        {
            vm.AppointmentId = appt.Id;
            vm.ScheduledAt = appt.StartAt;
            vm.DurationMinutes = (int)Math.Max(15, (appt.EndAt - appt.StartAt).TotalMinutes);
            vm.ServiceName = appt.Service?.Name ?? "Dịch vụ Grooming";
            vm.GroomerName = appt.Groomer?.Name ?? "Chưa phân công";

            var pName = appt.Pet?.Name ?? appt.PetName ?? "Thú cưng";
            var pSpecies = (appt.Pet?.Species ?? appt.PetSpecies) == PetSpecies.Cho ? "Chó" : "Mèo";
            var pWeight = appt.Pet?.WeightKg ?? appt.WeightKg;
            vm.PetSummary = $"{pName} ({pSpecies}, {pWeight:0.##} kg)";

            vm.Items.Insert(0, new AdminOrderLineDto
            {
                ItemName = vm.ServiceName,
                Quantity = 1,
                UnitPrice = appt.IsAdjustmentConfirmed && appt.AdjustedPrice.HasValue ? appt.AdjustedPrice.Value : appt.Price
            });

            vm.CanAdjustPrice = appt.Status == OrderStatus.DaCheckIn;
            vm.IsPendingPriceApproval = appt.AdjustedPrice.HasValue && !appt.IsAdjustmentConfirmed;
            vm.ProposedNewPrice = appt.AdjustedPrice;
            vm.PriceAdjustmentReason = appt.AdjustmentNote;

            var nextKey = NextFor(appt.Status.ToString());
            vm.NextStatusKey = nextKey;
            vm.NextStatusButtonLabel = nextKey switch
            {
                "DaCheckIn" => "Xác nhận Check-in",
                "DangThucHien" => "Bắt đầu thực hiện",
                "SanSangDon" => "Báo sẵn sàng đón",
                "HoanTat" => "Hoàn tất lịch hẹn",
                _ => null
            };

            if (nextKey != null)
            {
                var apptDate = DateOnly.FromDateTime(appt.StartAt);
                if (nextKey == "DaCheckIn" && apptDate != today)
                {
                    vm.CanExecuteNextStep = false;
                    vm.BlockedStepReason = $"Chỉ được check-in trong ngày hẹn ({appt.StartAt:dd/MM/yyyy}).";
                }
                else if (nextKey == "DangThucHien" && vm.IsPendingPriceApproval)
                {
                    vm.CanExecuteNextStep = false;
                    vm.BlockedStepReason = "Đang chờ khách hàng xác nhận đề nghị điều chỉnh giá trước khi thực hiện.";
                }
                else
                {
                    vm.CanExecuteNextStep = true;
                }
            }

            vm.CanMarkNoShow = appt.Status is OrderStatus.ChoThanhToan or OrderStatus.DaXacNhan && now > appt.StartAt;
            vm.CanCancel = appt.Status is not (OrderStatus.HoanTat or OrderStatus.DaHuy or OrderStatus.KhongDen);
            vm.CanCreateResultReport = appt.Status is OrderStatus.DangThucHien or OrderStatus.SanSangDon or OrderStatus.HoanTat;
        }
        else
        {
            if (order.Status is not (OrderStatus.HoanTat or OrderStatus.DaHuy))
            {
                var nextDelivery = NextDeliveryStepFor(order.DeliveryStatus);
                vm.NextStatusKey = nextDelivery;
                vm.NextStatusButtonLabel = nextDelivery switch
                {
                    "DangGiao" => "Bắt đầu giao hàng",
                    "DaGiao" => "Xác nhận đã giao (Hoàn tất)",
                    "DangGiaoLai" => "Đang giao lại",
                    _ => null
                };
                vm.CanExecuteNextStep = nextDelivery != null;
                vm.CanMarkDeliveryFailed = order.DeliveryStatus == DeliveryStatus.DangGiao;
            }
            vm.CanCancel = order.Status is not (OrderStatus.HoanTat or OrderStatus.DaHuy);
        }

        return vm;
    }

    public async Task<(bool Success, string Message)> AdvanceAppointmentStatusAsync(int orderId, string targetStatus)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var order = await db.Orders.Include(o => o.Appointments).FirstOrDefaultAsync(o => o.Id == orderId);
        var appt = order?.Appointments.FirstOrDefault();
        if (appt == null)
            return (false, "Không tìm thấy lịch hẹn.");

        var currentStatus = appt.Status.ToString();
        var expectedNext = NextFor(currentStatus);

        if (string.IsNullOrEmpty(expectedNext) || !string.Equals(expectedNext, targetStatus, StringComparison.Ordinal))
            return (false, $"Sai trình tự chuyển trạng thái (hiện tại: {currentStatus}, yêu cầu: {targetStatus}).");

        if (targetStatus == "DaCheckIn" && DateOnly.FromDateTime(appt.StartAt) != DateOnly.FromDateTime(DateTime.Today))
            return (false, $"Không thể check-in ngoài ngày hẹn ({appt.StartAt:dd/MM/yyyy}).");

        if (targetStatus == "DangThucHien" && appt.AdjustedPrice.HasValue && !appt.IsAdjustmentConfirmed)
            return (false, "Không thể chuyển sang Đang thực hiện khi khách chưa phản hồi đề nghị điều chỉnh giá.");

        var newEnum = Enum.Parse<OrderStatus>(targetStatus);
        var prevEnum = appt.Status;
        var now = DateTime.Now;

        int affected = await db.Appointments
            .Where(a => a.Id == appt.Id && a.Status == prevEnum)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Status, newEnum)
                .SetProperty(a => a.CheckedInAt, targetStatus == "DaCheckIn" ? now : appt.CheckedInAt)
                .SetProperty(a => a.CompletedAt, targetStatus == "HoanTat" ? now : appt.CompletedAt));

        if (affected == 0)
        {
            await tx.RollbackAsync();
            return (false, "Sai trình tự: Trạng thái lịch hẹn vừa được cập nhật ở phiên khác. Vui lòng tải lại trang.");
        }

        order.Status = newEnum;
        order.UpdatedAt = now;
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var (label, _) = MapStatusDisplay(targetStatus);
        return (true, $"Đã cập nhật lịch hẹn sang trạng thái \"{label}\".");
    }

    public async Task<(bool Success, string Message)> AdvanceProductDeliveryAsync(int orderId, string targetStep)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var order = await db.Orders.Include(o => o.Appointments).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null || order.Appointments.Any())
            return (false, "Không tìm thấy đơn sản phẩm.");

        if (order.Status is OrderStatus.HoanTat or OrderStatus.DaHuy)
            return (false, "Sai trình tự: Đơn hàng đã kết thúc.");

        var expectedNext = NextDeliveryStepFor(order.DeliveryStatus);
        bool isValid = targetStep == "GiaoThatBai"
            ? order.DeliveryStatus == DeliveryStatus.DangGiao
            : string.Equals(expectedNext, targetStep, StringComparison.Ordinal);

        if (!isValid)
            return (false, $"Sai trình tự giao hàng (yêu cầu không hợp lệ: {targetStep}).");

        var now = DateTime.Now;
        DeliveryStatus newDelivery = targetStep switch
        {
            "DangGiao" or "DangGiaoLai" => DeliveryStatus.DangGiao,
            "DaGiao" => DeliveryStatus.DaGiao,
            "GiaoThatBai" => DeliveryStatus.GiaoThatBai,
            _ => DeliveryStatus.ChoLayHang
        };

        var newOrderStatus = newDelivery == DeliveryStatus.DaGiao ? OrderStatus.HoanTat : OrderStatus.DaXacNhan;
        DateTime? deliveredAt = newDelivery == DeliveryStatus.DaGiao ? now : order.DeliveredAt;

        int affected = await db.Orders
            .Where(o => o.Id == orderId && o.DeliveryStatus == order.DeliveryStatus && o.Status == order.Status)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.DeliveryStatus, newDelivery)
                .SetProperty(o => o.Status, newOrderStatus)
                .SetProperty(o => o.DeliveredAt, deliveredAt)
                .SetProperty(o => o.UpdatedAt, now));

        if (affected == 0)
        {
            await tx.RollbackAsync();
            return (false, "Sai trình tự: Trạng thái giao hàng vừa được cập nhật ở phiên khác.");
        }

        await tx.CommitAsync();
        var (label, _) = MapStatusDisplay(targetStep);
        return (true, $"Đã cập nhật giao hàng sang \"{label}\".");
    }

    public async Task<(bool Success, string Message)> MarkNoShowAsync(int orderId)
    {
        var order = await db.Orders.Include(o => o.Appointments).FirstOrDefaultAsync(o => o.Id == orderId);
        var appt = order?.Appointments.FirstOrDefault();
        if (appt == null)
            return (false, "Không tìm thấy lịch hẹn.");

        if (appt.Status is not (OrderStatus.ChoThanhToan or OrderStatus.DaXacNhan))
            return (false, "Sai trình tự: Chỉ đánh dấu Không đến khi chưa check-in.");

        if (DateTime.Now <= appt.StartAt)
            return (false, "Chỉ được chuyển sang Không đến sau giờ hẹn.");

        appt.Status = OrderStatus.KhongDen;
        order.Status = OrderStatus.KhongDen;
        order.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync();
        return (true, "Đã cập nhật trạng thái Không đến và mở lại khung giờ.");
    }

    public async Task<(bool Success, string Message)> CancelOrderByAdminAsync(int orderId, string reason)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var order = await db.Orders
            .Include(o => o.Items)
            .Include(o => o.Appointments)
            .Include(o => o.Voucher)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null)
            return (false, "Không tìm thấy đơn hàng.");

        if (order.Status is OrderStatus.HoanTat or OrderStatus.DaHuy)
            return (false, "Không thể hủy đơn đã hoàn tất hoặc đã hủy trước đó.");

        foreach (var appt in order.Appointments)
        {
            if (appt.Status is OrderStatus.HoanTat or OrderStatus.DaHuy or OrderStatus.KhongDen)
                return (false, "Lịch hẹn đã kết thúc, không thể hủy.");
            appt.Status = OrderStatus.DaHuy;
        }

        foreach (var item in order.Items)
        {
            var prod = await db.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId);
            if (prod != null && prod.Stock.HasValue)
                prod.Stock += item.Quantity;
        }

        if (order.Voucher != null && order.Voucher.UsedCount > 0)
            order.Voucher.UsedCount -= 1;

        order.Status = OrderStatus.DaHuy;
        order.UpdatedAt = DateTime.Now;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            order.Note = string.IsNullOrWhiteSpace(order.Note)
                ? $"[Admin hủy: {reason.Trim()}]"
                : $"{order.Note} | [Admin hủy: {reason.Trim()}]";
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, $"Đã hủy đơn {order.Code}, mở lại khung giờ và hoàn trả tồn kho/voucher (nếu có).");
    }

    public async Task<(bool Success, string Message)> ApplyOrProposeCheckInPriceAsync(CheckInPriceAdjustmentDto dto)
    {
        if (dto.NewPrice < 0 || string.IsNullOrWhiteSpace(dto.Reason))
            return (false, "Giá mới phải >= 0 và bắt buộc có lý do điều chỉnh.");

        await using var tx = await db.Database.BeginTransactionAsync();
        var order = await db.Orders
            .Include(o => o.Items)
            .Include(o => o.Appointments)
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId);

        var appt = order?.Appointments.FirstOrDefault();
        if (appt == null || appt.Status != OrderStatus.DaCheckIn)
            return (false, "Chỉ được điều chỉnh giá khi lịch hẹn đang ở trạng thái Đã check-in.");

        appt.AdjustedPrice = dto.NewPrice;
        appt.AdjustmentNote = dto.Reason.Trim();

        if (dto.AgreedAtCounter)
        {
            appt.IsAdjustmentConfirmed = true;
            var itemsSum = order.Items.Sum(i => i.UnitPrice * i.Quantity);
            order.Subtotal = itemsSum + dto.NewPrice;
            order.Total = Math.Max(0, order.Subtotal - order.Discount + order.ShippingFee);
            order.UpdatedAt = DateTime.Now;

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, $"Đã cập nhật giá mới {dto.NewPrice:N0} ₫. Tổng đơn: {order.Total:N0} ₫.");
        }
        else
        {
            appt.IsAdjustmentConfirmed = false;
            order.UpdatedAt = DateTime.Now;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, "Đã gửi đề nghị điều chỉnh giá. Đơn tạm khóa chuyển bước cho đến khi khách phản hồi.");
        }
    }

    public async Task<AdminScheduleBoardViewModel> GetScheduleBoardAsync(string viewMode, DateOnly date)
    {
        viewMode = viewMode == "week" ? "week" : "day";
        int diffFromMonday = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var weekStart = date.AddDays(-diffFromMonday);

        var groomers = await db.Groomers
            .AsNoTracking()
            .Where(g => g.IsActive)
            .Include(g => g.Shifts)
            .Include(g => g.DaysOff)
            .OrderBy(g => g.Id)
            .ToListAsync();

        var vm = new AdminScheduleBoardViewModel
        {
            ViewMode = viewMode,
            SelectedDate = date,
            WeekStartDate = weekStart
        };

        if (viewMode == "day")
        {
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var appts = await db.Appointments
                .AsNoTracking()
                .Include(a => a.Order).ThenInclude(o => o.User)
                .Include(a => a.Service)
                .Where(a => a.StartAt >= dayStart && a.StartAt < dayEnd &&
                            a.Status != OrderStatus.DaHuy && a.Status != OrderStatus.KhongDen)
                .ToListAsync();

            foreach (var g in groomers)
            {
                var off = g.DaysOff.FirstOrDefault(o => o.Date == date);
                var shift = g.Shifts.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);

                var col = new GroomerDayColumnDto
                {
                    GroomerId = g.Id,
                    GroomerName = g.Name,
                    IsDayOff = off != null || shift == null,
                    DayOffReason = off != null ? (off.Reason ?? "Nghỉ phép") : (shift == null ? "Không có ca" : null),
                    ShiftStart = shift?.StartTime,
                    ShiftEnd = shift?.EndTime,
                    BreakStart = shift?.BreakStart,
                    BreakEnd = shift?.BreakEnd
                };

                foreach (var a in appts.Where(x => x.GroomerId == g.Id).OrderBy(x => x.StartAt))
                {
                    var st = TimeOnly.FromDateTime(a.StartAt);
                    var et = TimeOnly.FromDateTime(a.EndAt);
                    int dur = (int)Math.Max(15, (a.EndAt - a.StartAt).TotalMinutes);
                    var offsetMinutes = (st.ToTimeSpan() - vm.GridStart.ToTimeSpan()).TotalMinutes;
                    var (stLabel, _) = MapStatusDisplay(a.Status.ToString());

                    col.Blocks.Add(new ScheduleAppointmentBlockDto
                    {
                        OrderId = a.OrderId,
                        OrderCode = a.Order?.Code ?? $"#{a.OrderId}",
                        CustomerName = a.Order?.User?.FullName ?? a.Order?.GuestName ?? "Khách",
                        ServiceName = a.Service?.Name ?? "Dịch vụ",
                        StartTime = st,
                        EndTime = et,
                        DurationMinutes = dur,
                        StatusKey = a.Status.ToString(),
                        StatusLabel = stLabel,
                        TopPx = (int)Math.Max(0, Math.Round(offsetMinutes / 15.0 * vm.PixelsPer15Min)),
                        HeightPx = (int)Math.Max(20, Math.Round(dur / 15.0 * vm.PixelsPer15Min))
                    });
                }
                vm.DayColumns.Add(col);
            }
        }
        else
        {
            var weekStartDt = weekStart.ToDateTime(TimeOnly.MinValue);
            var weekEndDt = weekStart.AddDays(7).ToDateTime(TimeOnly.MinValue);

            var weekAppts = await db.Appointments
                .AsNoTracking()
                .Include(a => a.Order).ThenInclude(o => o.User)
                .Include(a => a.Service)
                .Where(a => a.StartAt >= weekStartDt && a.StartAt < weekEndDt &&
                            a.Status != OrderStatus.DaHuy && a.Status != OrderStatus.KhongDen)
                .OrderBy(a => a.StartAt)
                .ToListAsync();

            foreach (var g in groomers)
            {
                var row = new GroomerWeekRowDto { GroomerId = g.Id, GroomerName = g.Name };
                for (int i = 0; i < 7; i++)
                {
                    var d = weekStart.AddDays(i);
                    var off = g.DaysOff.FirstOrDefault(o => o.Date == d);
                    var shift = g.Shifts.FirstOrDefault(s => s.DayOfWeek == d.DayOfWeek);

                    var cell = new GroomerWeekCellDto
                    {
                        Date = d,
                        IsDayOff = off != null || shift == null,
                        ShiftText = off != null ? $"Nghỉ ({off.Reason ?? "phép"})"
                            : (shift != null ? $"{shift.StartTime:HH:mm}–{shift.EndTime:HH:mm}" : "Không có ca")
                    };

                    foreach (var a in weekAppts.Where(x => x.GroomerId == g.Id && DateOnly.FromDateTime(x.StartAt) == d))
                    {
                        var (stLabel, _) = MapStatusDisplay(a.Status.ToString());
                        cell.Appointments.Add(new ScheduleAppointmentBlockDto
                        {
                            OrderId = a.OrderId,
                            OrderCode = a.Order?.Code ?? $"#{a.OrderId}",
                            CustomerName = a.Order?.User?.FullName ?? a.Order?.GuestName ?? "Khách",
                            ServiceName = a.Service?.Name ?? "Dịch vụ",
                            StartTime = TimeOnly.FromDateTime(a.StartAt),
                            EndTime = TimeOnly.FromDateTime(a.EndAt),
                            StatusKey = a.Status.ToString(),
                            StatusLabel = stLabel
                        });
                    }
                    row.Days.Add(cell);
                }
                vm.WeekRows.Add(row);
            }
        }

        return vm;
    }

    public async Task<List<TimeOnly>> GetWalkInAvailableSlotsAsync(int serviceId, int? groomerId, DateOnly date)
    {
        var service = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == serviceId && p.Type == ItemType.DichVu && p.IsActive);
        if (service == null) return new List<TimeOnly>();

        int duration = service.DurationMinutes ?? 60;
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var now = DateTime.Now;

        var groomerQuery = db.Groomers
            .AsNoTracking()
            .Where(g => g.IsActive && g.Services.Any(gs => gs.ProductId == serviceId))
            .Include(g => g.Shifts.Where(s => s.DayOfWeek == date.DayOfWeek))
            .Include(g => g.DaysOff.Where(o => o.Date == date))
            .AsQueryable();

        if (groomerId.HasValue && groomerId.Value > 0)
            groomerQuery = groomerQuery.Where(g => g.Id == groomerId.Value);

        var groomers = await groomerQuery.ToListAsync();
        var appts = await db.Appointments.AsNoTracking()
            .Where(a => a.StartAt >= dayStart && a.StartAt < dayEnd &&
                        a.Status != OrderStatus.DaHuy && a.Status != OrderStatus.KhongDen)
            .ToListAsync();

        var slotSet = new SortedSet<TimeOnly>();
        foreach (var g in groomers)
        {
            if (g.DaysOff.Any()) continue;
            var shift = g.Shifts.FirstOrDefault();
            if (shift == null) continue;

            var gAppts = appts.Where(a => a.GroomerId == g.Id)
                .Select(a => (S: TimeOnly.FromDateTime(a.StartAt), E: TimeOnly.FromDateTime(a.EndAt)))
                .ToList();

            var cursor = shift.StartTime;
            while (cursor.AddMinutes(duration) <= shift.EndTime)
            {
                var slotEnd = cursor.AddMinutes(duration);
                bool past = date.ToDateTime(cursor) <= now;
                bool inBreak = shift.BreakStart.HasValue && shift.BreakEnd.HasValue &&
                               cursor < shift.BreakEnd.Value && slotEnd > shift.BreakStart.Value;
                bool busy = gAppts.Any(a => cursor < a.E && slotEnd > a.S);

                if (!past && !inBreak && !busy)
                    slotSet.Add(cursor);

                cursor = cursor.AddMinutes(15);
            }
        }

        return slotSet.ToList();
    }

    public async Task<(bool Success, string Message, int OrderId)> CreateWalkInAppointmentAsync(WalkInBookingViewModel vm)
    {
        var startAt = vm.Date.ToDateTime(vm.TimeSlot);
        if (startAt < DateTime.Now.AddMinutes(-5))
            return (false, "Không thể tạo lịch cho thời điểm trong quá khứ.", 0);

        var service = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == vm.ServiceId && p.Type == ItemType.DichVu && p.IsActive);
        if (service == null)
            return (false, "Dịch vụ không tồn tại.", 0);

        int duration = service.DurationMinutes ?? 60;
        var endAt = startAt.AddMinutes(duration);

        decimal totalPrice = service.CurrentPrice(DateTime.Now);
        if (service.SurchargeMultiplier > 0)
        {
            var rules = await db.SurchargeRules.AsNoTracking().ToListAsync();
            var wRule = rules.FirstOrDefault(r => r.Species == null &&
                (r.MinKg == null || vm.PetWeightKg >= r.MinKg) &&
                (r.MaxKg == null || vm.PetWeightKg < r.MaxKg) &&
                (r.Coat == null || r.Coat == vm.PetCoat));
            if (wRule != null) totalPrice += wRule.Amount * service.SurchargeMultiplier;

            var sRules = rules.Where(r => r.Species == vm.PetSpecies &&
                (r.MinKg == null || vm.PetWeightKg >= r.MinKg) &&
                (r.MaxKg == null || vm.PetWeightKg < r.MaxKg) &&
                (r.Coat == null || r.Coat == vm.PetCoat));
            totalPrice += sRules.Sum(r => r.Amount);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var candidateQuery = db.Groomers
                .Where(g => g.IsActive && g.Services.Any(gs => gs.ProductId == vm.ServiceId))
                .Include(g => g.Shifts.Where(s => s.DayOfWeek == vm.Date.DayOfWeek))
                .Include(g => g.DaysOff.Where(o => o.Date == vm.Date))
                .AsQueryable();

            if (vm.GroomerId.HasValue && vm.GroomerId.Value > 0)
                candidateQuery = candidateQuery.Where(g => g.Id == vm.GroomerId.Value);

            var candidates = await candidateQuery.OrderBy(g => g.Id).ToListAsync();
            int chosenGroomerId = 0;
            var slotEnd = vm.TimeSlot.AddMinutes(duration);

            foreach (var g in candidates)
            {
                if (g.DaysOff.Any()) continue;
                var shift = g.Shifts.FirstOrDefault();
                if (shift == null || vm.TimeSlot < shift.StartTime || slotEnd > shift.EndTime) continue;
                if (shift.BreakStart.HasValue && shift.BreakEnd.HasValue &&
                    vm.TimeSlot < shift.BreakEnd.Value && slotEnd > shift.BreakStart.Value) continue;

                var existing = await db.Appointments
                    .FromSqlRaw("SELECT * FROM Appointments WITH (UPDLOCK, HOLDLOCK) WHERE GroomerId = {0} AND Status <> {1} AND Status <> {2}",
                        g.Id, (int)OrderStatus.DaHuy, (int)OrderStatus.KhongDen)
                    .ToListAsync();

                bool overlap = existing.Any(a => startAt < a.EndAt && endAt > a.StartAt);
                if (!overlap)
                {
                    chosenGroomerId = g.Id;
                    break;
                }
            }

            if (chosenGroomerId == 0)
                return (false, "Khung giờ này không còn Groomer trống hoặc nằm ngoài ca làm. Vui lòng chọn giờ khác.", 0);

            var order = new Order
            {
                Code = $"WI{DateTime.Now:yyMMddHHmmss}",
                UserId = null,
                GuestName = vm.CustomerName.Trim(),
                GuestPhone = vm.CustomerPhone.Trim(),
                Subtotal = totalPrice,
                Discount = 0,
                ShippingFee = 0,
                Total = totalPrice,
                PaymentMethod = PaymentMethod.TraTaiTiem,
                Status = OrderStatus.DaXacNhan,
                Note = string.IsNullOrWhiteSpace(vm.Note) ? null : vm.Note.Trim(),
                CreatedAt = DateTime.Now
            };

            order.Appointments.Add(new Appointment
            {
                PetName = vm.PetName.Trim(),
                PetSpecies = vm.PetSpecies,
                WeightKg = vm.PetWeightKg,
                Coat = vm.PetCoat,
                ServiceId = service.Id,
                GroomerId = chosenGroomerId,
                StartAt = startAt,
                EndAt = endAt,
                Price = totalPrice,
                Status = OrderStatus.DaXacNhan,
                IsWalkIn = true
            });

            db.Orders.Add(order);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Đã tạo lịch tại quầy {order.Code} lúc {startAt:HH:mm dd/MM/yyyy}.", order.Id);
        }
        catch
        {
            await tx.RollbackAsync();
            return (false, "Lỗi hệ thống khi tạo lịch tại quầy.", 0);
        }
    }

    private static (string Label, string BadgeClass) MapStatusDisplay(string statusKey) => statusKey switch
    {
        "ChoThanhToan" => ("Chờ thanh toán", "bg-warning text-dark"),
        "DaXacNhan" => ("Đã xác nhận", "bg-primary"),
        "DaCheckIn" => ("Đã check-in", "bg-info text-dark"),
        "DangThucHien" => ("Đang thực hiện", "bg-warning text-dark"),
        "SanSangDon" => ("Sẵn sàng đón", "bg-success"),
        "ChoLayHang" => ("Chờ lấy hàng", "bg-warning text-dark"),
        "DangGiao" => ("Đang giao", "bg-info text-dark"),
        "DangGiaoLai" => ("Đang giao lại", "bg-warning text-dark"),
        "DaGiao" => ("Đã giao", "bg-success"),
        "GiaoThatBai" => ("Giao thất bại", "bg-danger"),
        "HoanTat" => ("Hoàn tất", "bg-success"),
        "KhongDen" => ("Không đến", "bg-dark"),
        "DaHuy" => ("Đã hủy", "bg-danger"),
        _ => (statusKey, "bg-secondary")
    };
}