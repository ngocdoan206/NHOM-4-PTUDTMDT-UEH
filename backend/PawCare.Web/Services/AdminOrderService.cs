using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface IAdminOrderService
{
    Task<AdminOrderListViewModel> GetOrdersAsync(
        OrderStatus? status, string orderType, DateOnly? fromDate, DateOnly? toDate, string keyword, int page = 1);

    Task<AdminOrderDetailViewModel> GetOrderDetailAsync(int orderId);

    Task<(bool Success, string Message)> AdvanceAppointmentStatusAsync(
        int orderId, OrderStatus expectedStatus, OrderStatus targetStatus);

    Task<(bool Success, string Message)> CancelOrderByAdminAsync(int orderId, OrderStatus expectedStatus);

    Task<(bool Success, string Message)> AdjustAppointmentPriceAsync(
        int orderId, int appointmentId, decimal newPrice, string note, bool confirmedAtCounter);

    Task<(bool Success, string Message)> RespondPriceAdjustmentByCustomerAsync(
        int orderId, int appointmentId, string userId, bool accept);

    Task<(bool Success, string Message)> AdvanceDeliveryStatusAsync(
        int orderId, DeliveryStatus? expectedDelivery, DeliveryStatus targetDelivery);

    Task<AdminScheduleViewModel> GetScheduleAsync(
        string mode, DateOnly date, int? groomerId, OrderStatus? statusFilter);

    Task<AdminWalkInViewModel> BuildWalkInFormAsync(AdminWalkInViewModel input = null);

    // Dịch vụ đang bán (id, tên) cho form thêm khách chờ
    Task<List<GroomerFilterOption>> ListServiceOptionsAsync();

    Task<(bool Success, string ErrorField, string Message, int? CreatedOrderId)> CreateWalkInAsync(
        AdminWalkInViewModel model);
}

public class AdminOrderService(ApplicationDbContext db, IGroomerAdminService groomerService, IPricingService pricing) : IAdminOrderService
{
    private const int CleanupBufferMinutes = 5;

    // 1. Danh sách đơn hàng & lịch hẹn có phân trang và bộ lọc kết hợp trên DB
    public async Task<AdminOrderListViewModel> GetOrdersAsync(
        OrderStatus? status, string orderType, DateOnly? fromDate, DateOnly? toDate, string keyword, int page = 1)
    {
        page = Math.Max(1, page);
        const int pageSize = 15;
        orderType = string.IsNullOrWhiteSpace(orderType) ? "all" : orderType.Trim().ToLowerInvariant();

        var query = db.Orders
            .Include(o => o.User)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Appointments).ThenInclude(a => a.Service)
            .AsNoTracking()
            .AsQueryable();

        // Khi chưa lọc gì thì ẩn đơn mẫu; lọc hoặc tìm kiếm vẫn ra, kèm nhãn "Dữ liệu mẫu"
        if (!status.HasValue && !fromDate.HasValue && !toDate.HasValue && string.IsNullOrWhiteSpace(keyword))
            query = query.Where(o => !o.Code.StartsWith(SeedData.DemoOrderPrefix));

        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (fromDate.HasValue)
        {
            var startDt = fromDate.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(o => o.CreatedAt >= startDt);
        }

        if (toDate.HasValue)
        {
            var endDt = toDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(o => o.CreatedAt < endDt);
        }

        query = orderType switch
        {
            "service" => query.Where(o => o.Appointments.Any()),
            "product" => query.Where(o => o.Items.Any()),
            "walkin" => query.Where(o => o.Appointments.Any(a => a.IsWalkIn)),
            _ => query
        };

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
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

        int totalItems = await query.CountAsync();

        // Số đơn trên các tab (chỉ đọc)
        var realOrders = db.Orders.AsNoTracking().Where(o => !o.Code.StartsWith(SeedData.DemoOrderPrefix));
        int countAll = await realOrders.CountAsync();
        int countService = await realOrders.CountAsync(o => o.Appointments.Any());
        int countProduct = await realOrders.CountAsync(o => o.Items.Any());
        int countWalkIn = await realOrders.CountAsync(o => o.Appointments.Any(a => a.IsWalkIn));

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var rows = orders.Select(o =>
        {
            var custName = !string.IsNullOrWhiteSpace(o.GuestName)
                ? o.GuestName
                : (!string.IsNullOrWhiteSpace(o.User?.FullName) ? o.User.FullName : o.ReceiverName ?? "Khách hàng");

            var custPhone = !string.IsNullOrWhiteSpace(o.GuestPhone)
                ? o.GuestPhone
                : (!string.IsNullOrWhiteSpace(o.User?.PhoneNumber) ? o.User.PhoneNumber : o.ReceiverPhone ?? "—");

            var parts = new List<string>();
            if (o.Appointments.Any())
                parts.Add(string.Join(", ", o.Appointments.Select(a => a.Service?.Name ?? "Dịch vụ")));
            if (o.Items.Any())
                parts.Add($"{o.Items.Sum(i => i.Quantity)} sản phẩm");

            return new AdminOrderRowViewModel
            {
                Id = o.Id,
                Code = o.Code,
                CustomerName = custName,
                CustomerPhone = custPhone,
                CustomerEmail = o.User?.Email,
                HasAppointments = o.Appointments.Any(),
                HasProducts = o.Items.Any(),
                IsWalkIn = o.Appointments.Any(a => a.IsWalkIn),
                CreatedAt = o.CreatedAt,
                FirstAppointmentAt = o.Appointments.OrderBy(a => a.StartAt).Select(a => (DateTime?)a.StartAt).FirstOrDefault(),
                SummaryText = parts.Count > 0 ? string.Join(" · ", parts) : "—",
                Total = o.Total,
                Status = o.Status,
                DeliveryStatus = o.DeliveryStatus,
                FulfillmentMethod = o.FulfillmentMethod,
                PickupDueAt = o.PickupDueAt,
                PaymentMethod = o.PaymentMethod
            };
        }).ToList();

        return new AdminOrderListViewModel
        {
            Status = status,
            OrderType = orderType,
            FromDate = fromDate,
            ToDate = toDate,
            Keyword = keyword,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            CountAll = countAll,
            CountService = countService,
            CountProduct = countProduct,
            CountWalkIn = countWalkIn,
            Items = rows
        };
    }

    // 2. Chi tiết đơn hàng & xác định các thao tác hợp lệ theo trạng thái hiện tại
    public async Task<AdminOrderDetailViewModel> GetOrderDetailAsync(int orderId)
    {
        var order = await db.Orders
            .Include(o => o.User)
            .Include(o => o.ShippingZone)
            .Include(o => o.Voucher)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Appointments).ThenInclude(a => a.Service)
            .Include(o => o.Appointments).ThenInclude(a => a.Groomer)
            .Include(o => o.Appointments).ThenInclude(a => a.Report)
            .Include(o => o.Payments)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return null;

        // Giao dịch VNPay về muộn (nếu có) để gắn nhãn cho Admin
        var denMuon = order.Payments.Where(p => p.Status == PaymentStatus.ThanhCong
            && (p.Provider == Payment.DenSauDoiCach || p.Provider == Payment.DenSauHuy)).ToList();

        var now = PawCare.Web.Services.BookingRules.Now();
        var today = DateOnly.FromDateTime(now);
        var orderedAppts = order.Appointments.OrderBy(a => a.StartAt).ToList();
        var firstAppt = orderedAppts.FirstOrDefault();

        bool hasPendingPriceConfirmation = orderedAppts.Any(a => a.AdjustedPrice.HasValue && !a.IsAdjustmentConfirmed);
        bool hasAnyReport = orderedAppts.Any(a => a.Report != null); // Phiếu lập ở dịch vụ cuối của buổi (F21), nên chỉ cần ít nhất một lịch có phiếu

        string blockedReason = null;
        if (order.Status == OrderStatus.DaXacNhan && firstAppt != null && today < DateOnly.FromDateTime(firstAppt.StartAt))
            blockedReason = $"Chưa tới ngày hẹn ({firstAppt.StartAt:dd/MM/yyyy}), chưa thể check-in.";
        else if (order.Status == OrderStatus.DaCheckIn && hasPendingPriceConfirmation)
            blockedReason = "Đang chờ khách hàng xác nhận đề nghị điều chỉnh giá trước khi bắt đầu thực hiện.";
        else if (order.Status == OrderStatus.DangThucHien && !hasAnyReport)
            blockedReason = "Vui lòng lập phiếu kết quả cho buổi này trước khi chuyển Sẵn sàng đón.";

        return new AdminOrderDetailViewModel
        {
            Id = order.Id,
            Code = order.Code,
            UserId = order.UserId,
            CustomerName = !string.IsNullOrWhiteSpace(order.GuestName)
                ? order.GuestName
                : (!string.IsNullOrWhiteSpace(order.User?.FullName) ? order.User.FullName : order.ReceiverName ?? "Khách hàng"),
            CustomerPhone = !string.IsNullOrWhiteSpace(order.GuestPhone)
                ? order.GuestPhone
                : (!string.IsNullOrWhiteSpace(order.User?.PhoneNumber) ? order.User.PhoneNumber : order.ReceiverPhone ?? "—"),
            CustomerEmail = order.User?.Email,
            IsWalkIn = orderedAppts.Any(a => a.IsWalkIn),

            ReceiverName = order.ReceiverName,
            ReceiverPhone = order.ReceiverPhone,
            ShippingAddress = order.ShippingAddress,
            ShippingZoneName = order.ShippingZone?.Name,

            Status = order.Status,
            DeliveryStatus = order.DeliveryStatus,
            DeliveredAt = order.DeliveredAt,
            FulfillmentMethod = order.FulfillmentMethod,
            PickupDueAt = order.PickupDueAt,
            PaymentMethod = order.PaymentMethod,
            VnPayDenMuon = denMuon.Sum(p => p.Amount),
            VnPayDenMuonNhan = denMuon.Count == 0 ? null
                : denMuon.Any(p => p.Provider == Payment.DenSauDoiCach)
                    ? "Thanh toán VNPay đến sau khi đổi cách trả"
                    : "Thanh toán VNPay đến sau khi đơn đã hủy",

            Subtotal = order.Subtotal,
            Discount = order.Discount,
            ShippingFee = order.ShippingFee,
            Total = order.Total,
            VoucherCode = order.Voucher?.Code,
            Note = order.Note,
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,

            Products = order.Items.Select(i => new AdminOrderProductLine
            {
                ProductId = i.ProductId,
                Sku = i.Product?.Sku ?? "—",
                ProductName = i.Product?.Name ?? "Sản phẩm",
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList(),

            Appointments = orderedAppts.Select(a => new AdminOrderAppointmentLine
            {
                Id = a.Id,
                PetName = a.PetName,
                PetSpecies = a.PetSpecies,
                WeightKg = a.WeightKg,
                Coat = a.Coat,
                ServiceName = a.Service?.Name ?? "Dịch vụ",
                DurationMinutes = a.Service?.DurationMinutes ?? (int)(a.EndAt - a.StartAt).TotalMinutes,
                GroomerName = a.Groomer?.Name ?? "—",
                StartAt = a.StartAt,
                EndAt = a.EndAt,
                Price = a.Price,
                AdjustedPrice = a.AdjustedPrice,
                AdjustmentNote = a.AdjustmentNote,
                IsAdjustmentConfirmed = a.IsAdjustmentConfirmed,
                Status = a.Status,
                HasReport = a.Report != null
            }).ToList(),

            CanCheckIn = order.Status == OrderStatus.DaXacNhan
                         && firstAppt != null
                         && today >= DateOnly.FromDateTime(firstAppt.StartAt),
            CanStartWork = order.Status == OrderStatus.DaCheckIn && !hasPendingPriceConfirmation,
            CanMarkReady = order.Status == OrderStatus.DangThucHien && hasAnyReport,
            CanComplete = order.Status == OrderStatus.SanSangDon,
            CanMarkNoShow = order.Status == OrderStatus.DaXacNhan
                            && firstAppt != null
                            && now > firstAppt.StartAt,
            CanCancel = order.Status is OrderStatus.ChoThanhToan or OrderStatus.DaXacNhan,
            BlockedReason = blockedReason,
            DepositAmount = order.DepositAmount,
            PaidAmount = order.PaidAmount,
            RefundAmount = order.RefundAmount,
            RefundStatus = order.RefundStatus,
            CoTinhLoi = order.CoTinhLoi,
            CanCheckInPets = order.Status is OrderStatus.DaXacNhan or OrderStatus.DaCheckIn,
            CanUndoNoShow = orderedAppts.Any(a => a.Status == OrderStatus.KhongDen && a.NoShowAt != null
                                                  && now - a.NoShowAt.Value <= TimeSpan.FromHours(BookingRules.UndoNoShowHours)),
            AdminCancelRefund = order.PaidAmount,   // Tiệm hủy: hoàn 100% số đã thanh toán
            UserNoShowCount = order.UserId == null ? 0 : await db.Orders.CountAsync(o => o.UserId == order.UserId && o.CoTinhLoi)
        };
    }

    // 3. Chuyển trạng thái lịch hẹn theo đúng trình tự + chống 2 Admin bấm đồng thời
    public async Task<(bool Success, string Message)> AdvanceAppointmentStatusAsync(
        int orderId, OrderStatus expectedStatus, OrderStatus targetStatus)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT Id FROM Orders WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", orderId);

            var order = await db.Orders
                .Include(o => o.Appointments).ThenInclude(a => a.Report)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return (false, "Không tìm thấy đơn hàng.");

            if (order.Status != expectedStatus)
                return (false, "Trạng thái đơn vừa được cập nhật bởi quản trị viên khác. Vui lòng tải lại trang để xem trạng thái mới nhất.");

            if (!order.Appointments.Any())
                return (false, "Đơn hàng này không có lịch hẹn dịch vụ.");

            // Kiểm tra trình tự bắt buộc: DaXacNhan -> DaCheckIn -> DangThucHien -> SanSangDon -> HoanTat (hoặc DaXacNhan -> KhongDen)
            bool validTransition = (order.Status, targetStatus) switch
            {
                (OrderStatus.DaXacNhan, OrderStatus.DaCheckIn) => true,
                (OrderStatus.DaXacNhan, OrderStatus.KhongDen) => true,
                (OrderStatus.DaCheckIn, OrderStatus.DangThucHien) => true,
                (OrderStatus.DangThucHien, OrderStatus.SanSangDon) => true,
                (OrderStatus.SanSangDon, OrderStatus.HoanTat) => true,
                _ => false
            };

            if (!validTransition)
                return (false, $"Sai trình tự trạng thái: không thể chuyển từ '{GetOrderStatusLabel(order.Status)}' sang '{GetOrderStatusLabel(targetStatus)}'.");

            var now = PawCare.Web.Services.BookingRules.Now();
            var firstAppt = order.Appointments.OrderBy(a => a.StartAt).First();

            if (targetStatus == OrderStatus.DaCheckIn)
            {
                if (DateOnly.FromDateTime(now) < DateOnly.FromDateTime(firstAppt.StartAt))
                    return (false, $"Không thể check-in trước ngày hẹn ({firstAppt.StartAt:dd/MM/yyyy}).");

                // Chỉ các bé còn "Đã xác nhận"; bé đã Không đến (tự động) giữ nguyên
                foreach (var a in order.Appointments.Where(a => a.Status == OrderStatus.DaXacNhan))
                {
                    a.Status = OrderStatus.DaCheckIn;
                    a.CheckedInAt = now;
                }
            }
            else if (targetStatus == OrderStatus.KhongDen)
            {
                if (now <= firstAppt.StartAt)
                    return (false, $"Chỉ được đánh dấu 'Không đến' sau giờ hẹn ({firstAppt.StartAt:HH:mm dd/MM/yyyy}).");

                foreach (var a in order.Appointments.Where(a => a.Status == OrderStatus.DaXacNhan))
                {
                    a.Status = OrderStatus.KhongDen;
                    a.NoShowAt = now;
                }
            }
            else if (targetStatus == OrderStatus.DangThucHien)
            {
                if (order.Appointments.Any(a => a.AdjustedPrice.HasValue && !a.IsAdjustmentConfirmed))
                    return (false, "Không thể bắt đầu thực hiện vì khách hàng chưa đồng ý đề nghị điều chỉnh giá.");

                foreach (var a in order.Appointments.Where(a => a.Status == OrderStatus.DaCheckIn))
                    a.Status = OrderStatus.DangThucHien;
            }
            else if (targetStatus == OrderStatus.SanSangDon)
            {
                if (!order.Appointments.Any(a => a.Report != null))
                    return (false, "Vui lòng lập phiếu kết quả cho buổi này trước khi chuyển Sẵn sàng đón.");

                foreach (var a in order.Appointments.Where(a => a.Status == OrderStatus.DangThucHien))
                    a.Status = OrderStatus.SanSangDon;
            }
            else if (targetStatus == OrderStatus.HoanTat)
            {
                foreach (var a in order.Appointments.Where(a => a.Status == OrderStatus.SanSangDon))
                {
                    a.Status = OrderStatus.HoanTat;
                    a.CompletedAt = now;
                }
            }

            order.Status = targetStatus;
            order.UpdatedAt = now;
            if (targetStatus == OrderStatus.HoanTat) await LoyaltyService.GhiNhanHoanTatAsync(db, order);   // Khách hàng thân thiết: cộng điểm
            if (targetStatus == OrderStatus.KhongDen) QuyTacHuy.CapNhatKhiHetBeKhongDen(order, now);   // Bước 3: mất cọc, tính 1 lần lỡ hẹn

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Đã cập nhật trạng thái đơn {order.Code} sang '{GetOrderStatusLabel(targetStatus)}'.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // 4. Admin hủy đơn (bỏ giới hạn 12h, hoàn kho, hoàn lượt voucher, mở lại giờ hẹn trong 1 transaction)
    public async Task<(bool Success, string Message)> CancelOrderByAdminAsync(int orderId, OrderStatus expectedStatus)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT Id FROM Orders WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", orderId);

            var order = await db.Orders
                .Include(o => o.Items)
                .Include(o => o.Appointments)
                .Include(o => o.Voucher)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return (false, "Không tìm thấy đơn hàng.");

            if (order.Status != expectedStatus)
                return (false, "Trạng thái đơn vừa thay đổi. Vui lòng tải lại trang.");

            if (order.Status == OrderStatus.DaHuy)
                return (false, "Đơn hàng này đã được hủy trước đó.");

            if (order.Status is not (OrderStatus.ChoThanhToan or OrderStatus.DaXacNhan))
                return (false, $"Không thể hủy đơn ở trạng thái '{GetOrderStatusLabel(order.Status)}'.");

            // Hoàn tồn kho sản phẩm (nếu đơn có sản phẩm)
            if (order.Items.Any())
            {
                var productIds = order.Items.Select(i => i.ProductId).Distinct().ToList();
                var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);
                foreach (var item in order.Items)
                {
                    if (products.TryGetValue(item.ProductId, out var product) && product.Stock.HasValue)
                        product.Stock += item.Quantity;
                }
            }

            // Hoàn lượt sử dụng voucher (nếu có)
            if (order.Voucher != null && order.Voucher.UsedCount > 0)
            {
                order.Voucher.UsedCount -= 1;
            }

            // Bước 3: tiệm hủy lịch hẹn thì hoàn 100% số đã thanh toán, không tính lỗi khách. Tính trước khi đổi trạng thái.
            if (order.Appointments.Any())
                QuyTacHuy.Ghi(order, QuyTacHuy.Tinh(order, PawCare.Web.Services.BookingRules.Now(), tiemHuy: true));

            // Cập nhật trạng thái đơn & mở lại giờ hẹn
            order.Status = OrderStatus.DaHuy;
            order.HoldExpiresAt = null;
            order.UpdatedAt = PawCare.Web.Services.BookingRules.Now();

            foreach (var appt in order.Appointments)
            {
                appt.Status = OrderStatus.DaHuy;
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Đã hủy đơn {order.Code}, mở lại khung giờ hẹn và hoàn tác tồn kho/voucher (nếu có)." + (order.RefundAmount > 0 ? $" Chờ hoàn {order.RefundAmount:N0} đ cho khách." : ""));
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // 5. Điều chỉnh giá dịch vụ khi lịch hẹn đang ở trạng thái Đã check-in
    public async Task<(bool Success, string Message)> AdjustAppointmentPriceAsync(
        int orderId, int appointmentId, decimal newPrice, string note, bool confirmedAtCounter)
    {
        if (newPrice < 0)
            return (false, "Giá điều chỉnh không được âm.");

        if (string.IsNullOrWhiteSpace(note))
            return (false, "Vui lòng nhập lý do điều chỉnh giá.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT Id FROM Orders WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", orderId);

            var order = await db.Orders
                .Include(o => o.Items)
                .Include(o => o.Appointments)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return (false, "Không tìm thấy đơn hàng.");

            if (order.Status != OrderStatus.DaCheckIn)
                return (false, "Chỉ được điều chỉnh giá khi đơn đang ở trạng thái 'Đã check-in'.");

            var appt = order.Appointments.FirstOrDefault(a => a.Id == appointmentId);
            if (appt == null)
                return (false, "Không tìm thấy lịch hẹn trong đơn.");

            appt.AdjustedPrice = newPrice;
            appt.AdjustmentNote = note.Trim();
            appt.IsAdjustmentConfirmed = confirmedAtCounter;

            if (confirmedAtCounter)
                RecalculateOrderTotals(order);

            order.UpdatedAt = PawCare.Web.Services.BookingRules.Now();
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, confirmedAtCounter
                ? "Đã lưu giá điều chỉnh tại quầy và cập nhật lại tổng tiền đơn hàng."
                : "Đã gửi đề nghị điều chỉnh giá. Đơn tạm khóa chuyển 'Đang thực hiện' cho đến khi khách xác nhận.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // 6. Khách hàng đồng ý hoặc từ chối đề nghị điều chỉnh giá
    public async Task<(bool Success, string Message)> RespondPriceAdjustmentByCustomerAsync(
        int orderId, int appointmentId, string userId, bool accept)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return (false, "Bạn cần đăng nhập để xác nhận.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT Id FROM Orders WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", orderId);

            var order = await db.Orders
                .Include(o => o.Items)
                .Include(o => o.Appointments)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            if (order == null)
                return (false, "Không tìm thấy đơn hàng thuộc tài khoản của bạn.");

            if (order.Status != OrderStatus.DaCheckIn)
                return (false, "Đề nghị điều chỉnh giá đã hết hiệu lực.");

            var appt = order.Appointments.FirstOrDefault(a => a.Id == appointmentId);
            if (appt == null || !appt.AdjustedPrice.HasValue || appt.IsAdjustmentConfirmed)
                return (false, "Không có đề nghị điều chỉnh giá đang chờ xác nhận.");

            if (accept)
            {
                appt.IsAdjustmentConfirmed = true;
                RecalculateOrderTotals(order);
            }
            else
            {
                // Khách từ chối -> giữ giá cũ, xóa đề nghị chờ xác nhận
                appt.AdjustedPrice = null;
                appt.IsAdjustmentConfirmed = false;
                appt.AdjustmentNote = string.IsNullOrWhiteSpace(appt.AdjustmentNote)
                    ? "[Khách từ chối điều chỉnh, giữ giá cũ]"
                    : $"{appt.AdjustmentNote} [Khách từ chối, giữ giá cũ]";
            }

            order.UpdatedAt = PawCare.Web.Services.BookingRules.Now();
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, accept
                ? "Bạn đã đồng ý giá điều chỉnh. Tổng tiền đơn hàng đã được cập nhật."
                : "Bạn đã từ chối điều chỉnh giá và giữ nguyên giá đặt ban đầu.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // 7. Cập nhật trạng thái giao hàng cho đơn có sản phẩm
    public async Task<(bool Success, string Message)> AdvanceDeliveryStatusAsync(
        int orderId, DeliveryStatus? expectedDelivery, DeliveryStatus targetDelivery)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT Id FROM Orders WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", orderId);

            var order = await db.Orders
                .Include(o => o.Items)
                .Include(o => o.Appointments)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return (false, "Không tìm thấy đơn hàng.");

            if (!order.Items.Any())
                return (false, "Đơn hàng này không có sản phẩm giao hàng.");

            if (order.Status is OrderStatus.ChoThanhToan or OrderStatus.DaHuy or OrderStatus.HoanTat)
                return (false, "Không thể cập nhật giao hàng cho đơn ở trạng thái hiện tại.");

            var currentDelivery = order.DeliveryStatus ?? DeliveryStatus.ChoLayHang;
            if (expectedDelivery.HasValue && currentDelivery != expectedDelivery.Value)
                return (false, "Trạng thái giao hàng vừa thay đổi. Vui lòng tải lại trang.");

            // Đơn lấy tại tiệm không qua bước giao: Chờ lấy chuyển thẳng sang Đã lấy
            bool pickupDone = order.FulfillmentMethod == FulfillmentMethod.LayTaiTiem
                              && currentDelivery == DeliveryStatus.ChoLayHang
                              && targetDelivery == DeliveryStatus.DaGiao;

            bool validStep = pickupDone || (currentDelivery, targetDelivery) switch
            {
                (DeliveryStatus.ChoLayHang, DeliveryStatus.DangGiao) when order.FulfillmentMethod != FulfillmentMethod.LayTaiTiem => true,
                (DeliveryStatus.DangGiao, DeliveryStatus.DaGiao) => true,
                (DeliveryStatus.DangGiao, DeliveryStatus.GiaoThatBai) => true,
                (DeliveryStatus.GiaoThatBai, DeliveryStatus.DangGiao) => true, // Đang giao lại
                _ => false
            };

            if (!validStep)
                return (false, "Sai trình tự trạng thái giao hàng.");

            var now = PawCare.Web.Services.BookingRules.Now();
            order.DeliveryStatus = targetDelivery;
            order.UpdatedAt = now;

            if (targetDelivery == DeliveryStatus.DaGiao)
            {
                order.DeliveredAt = now;
                if (!order.Appointments.Any() || order.Appointments.All(a => a.Status == OrderStatus.HoanTat))
                {
                    order.Status = OrderStatus.HoanTat;
                    await LoyaltyService.GhiNhanHoanTatAsync(db, order);   // Khách hàng thân thiết: cộng điểm
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Đã cập nhật trạng thái giao hàng đơn {order.Code} sang '{GetDeliveryStatusLabel(targetDelivery)}'.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // 8. Lịch theo ngày (lưới giờ x Groomer) & Lịch theo tuần (/Admin/Orders/Schedule)
    public async Task<AdminScheduleViewModel> GetScheduleAsync(
        string mode, DateOnly date, int? groomerId, OrderStatus? statusFilter)
    {
        mode = mode?.Trim().ToLowerInvariant() == "week" ? "week" : "day";

        // Tính thứ Hai đầu tuần
        int diffFromMonday = ((int)date.DayOfWeek + 6) % 7;
        var weekStart = date.AddDays(-diffFromMonday);
        var weekEnd = weekStart.AddDays(6);

        var allGroomers = await db.Groomers
            .Include(g => g.Shifts)
            .Include(g => g.DaysOff)
            .AsNoTracking()
            .OrderByDescending(g => g.IsActive)
            .ThenBy(g => g.Name)
            .ToListAsync();

        var filteredGroomers = groomerId.HasValue
            ? allGroomers.Where(g => g.Id == groomerId.Value).ToList()
            : allGroomers;

        var rangeStart = (mode == "day" ? date : weekStart).ToDateTime(TimeOnly.MinValue);
        var rangeEnd = (mode == "day" ? date.AddDays(1) : weekEnd.AddDays(1)).ToDateTime(TimeOnly.MinValue);

        var apptQuery = db.Appointments
            .Include(a => a.Order).ThenInclude(o => o.User)
            .Include(a => a.Service)
            .AsNoTracking()
            .Where(a => a.StartAt < rangeEnd && a.EndAt > rangeStart
                        && a.Status != OrderStatus.DaHuy
                        && !a.Order.Code.StartsWith(SeedData.DemoOrderPrefix));   // lịch hẹn mẫu không lên lịch làm việc

        if (statusFilter.HasValue)
            apptQuery = apptQuery.Where(a => a.Status == statusFilter.Value);

        var appts = await apptQuery.OrderBy(a => a.StartAt).ToListAsync();

        var vm = new AdminScheduleViewModel
        {
            Mode = mode,
            SelectedDate = date,
            WeekStart = weekStart,
            WeekEnd = weekEnd,
            FilterGroomerId = groomerId,
            FilterStatus = statusFilter,
            AllGroomers = allGroomers.Select(g => new GroomerFilterOption { Id = g.Id, Name = g.Name }).ToList()
        };

        if (mode == "day")
        {
            foreach (var g in filteredGroomers)
            {
                var dayOff = g.DaysOff.FirstOrDefault(d => d.Date == date);
                var shift = g.Shifts.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
                var blocks = appts
                    .Where(a => a.GroomerId == g.Id)
                    .Select(MapToScheduleBlock)
                    .ToList();

                vm.DayColumns.Add(new DayScheduleGroomerColumn
                {
                    GroomerId = g.Id,
                    GroomerName = g.Name,
                    IsDayOff = !g.IsActive || dayOff != null || shift == null,
                    DayOffReason = !g.IsActive ? "Ngưng làm" : (dayOff != null ? (dayOff.Reason ?? "Nghỉ phép") : (shift == null ? "Không có ca" : null)),
                    ShiftStart = shift?.StartTime,
                    ShiftEnd = shift?.EndTime,
                    BreakStart = shift?.BreakStart,
                    BreakEnd = shift?.BreakEnd,
                    Blocks = blocks
                });
            }
        }
        else
        {
            foreach (var g in filteredGroomers)
            {
                var row = new WeekScheduleGroomerRow
                {
                    GroomerId = g.Id,
                    GroomerName = g.Name
                };

                for (int i = 0; i < 7; i++)
                {
                    var d = weekStart.AddDays(i);
                    var dayOff = g.DaysOff.FirstOrDefault(x => x.Date == d);
                    var shift = g.Shifts.FirstOrDefault(s => s.DayOfWeek == d.DayOfWeek);
                    var dayBlocks = appts
                        .Where(a => a.GroomerId == g.Id && DateOnly.FromDateTime(a.StartAt) == d)
                        .Select(MapToScheduleBlock)
                        .ToList();

                    row.Days.Add(new WeekScheduleDayCell
                    {
                        Date = d,
                        IsDayOff = !g.IsActive || dayOff != null || shift == null,
                        DayOffReason = !g.IsActive ? "Ngưng làm" : (dayOff != null ? (dayOff.Reason ?? "Ngày nghỉ") : "Không có ca"),
                        ShiftText = shift != null ? $"{shift.StartTime:HH\\:mm}–{shift.EndTime:HH\\:mm}" : "Nghỉ",
                        Blocks = dayBlocks
                    });
                }

                vm.WeekRows.Add(row);
            }
        }

        return vm;
    }

    public async Task<List<GroomerFilterOption>> ListServiceOptionsAsync() =>
        await db.Products.AsNoTracking().Where(p => p.Type == ItemType.DichVu && p.IsActive).OrderBy(p => p.Sku)
            .Select(p => new GroomerFilterOption { Id = p.Id, Name = p.Name }).ToListAsync();

    // 9. Chuẩn bị form Tạo lịch tại quầy (/Admin/Orders/WalkIn)
    public async Task<AdminWalkInViewModel> BuildWalkInFormAsync(AdminWalkInViewModel input = null)
    {
        var now = PawCare.Web.Services.BookingRules.Now();
        var services = await db.Products
            .Where(p => p.Type == ItemType.DichVu && p.IsActive)
            .OrderBy(p => p.Sku)
            .AsNoTracking()
            .ToListAsync();

        var groomers = await db.Groomers
            .Include(g => g.Services)
            .Where(g => g.IsActive)
            .OrderBy(g => g.Name)
            .AsNoTracking()
            .ToListAsync();

        var vm = input ?? new AdminWalkInViewModel();
        vm.Services = services.Select(s => new WalkInServiceOption
        {
            Id = s.Id,
            Sku = s.Sku,
            Name = s.Name,
            CurrentPrice = s.CurrentPrice(now),
            DurationMinutes = s.DurationMinutes ?? 60,
            SurchargeMultiplier = s.SurchargeMultiplier
        }).ToList();

        if (vm.ServiceId == 0 && vm.Services.Any())
            vm.ServiceId = vm.Services[0].Id;

        var eligibleGroomers = vm.ServiceId > 0
            ? groomers.Where(g => g.Services.Any(gs => gs.ProductId == vm.ServiceId)).ToList()
            : groomers;

        vm.Groomers = eligibleGroomers.Select(g => new GroomerFilterOption
        {
            Id = g.Id,
            Name = g.Name
        }).ToList();

        var selectedService = services.FirstOrDefault(s => s.Id == vm.ServiceId);
        if (selectedService != null)
        {
            int duration = selectedService.DurationMinutes ?? 60;
            // Lịch tại quầy: minAdvanceMinutes = 0 (không yêu cầu đặt trước 60 phút)
            var slotSet = new SortedSet<TimeOnly>();
            var targetGroomers = vm.GroomerId.HasValue
                ? eligibleGroomers.Where(g => g.Id == vm.GroomerId.Value)
                : eligibleGroomers;

            foreach (var g in targetGroomers)
            {
                var slots = await groomerService.GetAvailableStartTimesAsync(
                    g.Id, vm.Date, duration, stepMinutes: 15, cleanupBufferMinutes: CleanupBufferMinutes, minAdvanceMinutes: 0);
                foreach (var sl in slots)
                    slotSet.Add(sl);
            }

            vm.AvailableSlots = slotSet.Select(t => t.ToString("HH:mm")).ToList();
            // Giá tại quầy tính bằng đúng hàm của trang Báo giá (F07); cân nặng ngoài 1–70 kg thì không hiện giá
            var quote = await pricing.CalculateServiceQuoteAsync(selectedService.Id, vm.PetSpecies, vm.WeightKg, vm.Coat, now);
            vm.EstimatedPrice = quote.Success ? quote.TotalPrice : null;
        }

        return vm;
    }

    // 10. Lưu lịch tại quầy (Transaction + UPDLOCK, trả tại tiệm, xác nhận ngay, nhãn IsWalkIn = true)
    public async Task<(bool Success, string ErrorField, string Message, int? CreatedOrderId)> CreateWalkInAsync(
        AdminWalkInViewModel model)
    {
        if (!TimeOnly.TryParse(model.StartTime, out var startTime))
            return (false, nameof(model.StartTime), "Khung giờ bắt đầu không hợp lệ.", null);

        var now = PawCare.Web.Services.BookingRules.Now();
        var service = await db.Products.FirstOrDefaultAsync(p =>
            p.Id == model.ServiceId && p.Type == ItemType.DichVu && p.IsActive);

        if (service == null)
            return (false, nameof(model.ServiceId), "Dịch vụ được chọn không tồn tại hoặc đang ẩn.", null);

        // Giá tại quầy tính bằng đúng hàm của trang Báo giá (F07): giá dịch vụ + phụ thu cân nặng/lông + phụ thu mèo
        var gia = await pricing.CalculateServiceQuoteAsync(service.Id, model.PetSpecies, model.WeightKg, model.Coat, now);
        if (!gia.Success)
            return (false, nameof(model.WeightKg), gia.ErrorMessage, null);

        int duration = service.DurationMinutes ?? 60;
        var startAt = model.Date.ToDateTime(startTime);
        var endAt = startAt.AddMinutes(duration);

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            int chosenGroomerId;

            if (model.GroomerId.HasValue)
            {
                chosenGroomerId = model.GroomerId.Value;
                await db.Database.ExecuteSqlRawAsync(
                    "SELECT Id FROM Groomers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", chosenGroomerId);

                var validation = await groomerService.ValidateSlotForBookingAsync(
                    chosenGroomerId, [service.Id], startAt, endAt, CleanupBufferMinutes);

                if (!validation.IsValid)
                    return (false, nameof(model.StartTime), validation.Reason, null);
            }
            else
            {
                // Chọn "Bất kỳ": khóa toàn bộ Groomer có thể làm dịch vụ để chọn người ít lịch nhất trong ngày
                var candidateIds = await db.Groomers
                    .Where(g => g.IsActive && g.Services.Any(s => s.ProductId == service.Id))
                    .Select(g => g.Id)
                    .ToListAsync();

                if (!candidateIds.Any())
                    return (false, nameof(model.GroomerId), "Hiện không có Groomer nào đảm nhận dịch vụ này.", null);

                foreach (var cid in candidateIds.OrderBy(x => x))
                {
                    await db.Database.ExecuteSqlRawAsync(
                        "SELECT Id FROM Groomers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", cid);
                }

                var dayStart = model.Date.ToDateTime(TimeOnly.MinValue);
                var dayEnd = model.Date.AddDays(1).ToDateTime(TimeOnly.MinValue);

                var dailyCounts = await db.Appointments
                    .Where(a => candidateIds.Contains(a.GroomerId)
                                && a.StartAt >= dayStart && a.StartAt < dayEnd
                                && a.Status != OrderStatus.DaHuy)
                    .GroupBy(a => a.GroomerId)
                    .Select(g => new { GroomerId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.GroomerId, x => x.Count);

                int? picked = null;
                foreach (var cid in candidateIds.OrderBy(id => dailyCounts.GetValueOrDefault(id, 0)))
                {
                    var check = await groomerService.ValidateSlotForBookingAsync(
                        cid, [service.Id], startAt, endAt, CleanupBufferMinutes);
                    if (check.IsValid)
                    {
                        picked = cid;
                        break;
                    }
                }

                if (!picked.HasValue)
                    return (false, nameof(model.StartTime), "Khung giờ này vừa kín lịch cho tất cả Groomer. Vui lòng chọn giờ khác.", null);

                chosenGroomerId = picked.Value;
            }

            decimal servicePrice = gia.TotalPrice;
            string code = await GenerateUniqueOrderCodeAsync(now);

            var order = new Order
            {
                Code = code,
                UserId = null, // Khách vãng lai tại quầy
                GuestName = model.GuestName.Trim(),
                GuestPhone = PhoneHelper.Normalize(model.GuestPhone), // Lưu dạng 0xxxxxxxxx
                Status = OrderStatus.DaXacNhan,
                PaymentMethod = PaymentMethod.TraTaiTiem,
                Subtotal = servicePrice,
                Discount = 0,
                ShippingFee = 0,
                Total = servicePrice,
                Note = model.Note?.Trim(),
                CreatedAt = now
            };

            order.Appointments.Add(new Appointment
            {
                PetName = model.PetName.Trim(),
                PetSpecies = model.PetSpecies,
                WeightKg = model.WeightKg,
                Coat = model.Coat,
                ServiceId = service.Id,
                GroomerId = chosenGroomerId,
                StartAt = startAt,
                EndAt = endAt,
                Price = servicePrice,
                Status = OrderStatus.DaXacNhan,
                IsWalkIn = true
            });

            db.Orders.Add(order);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, string.Empty, $"Đã tạo lịch tại quầy {order.Code} thành công.", order.Id);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // ==================== HELPER TÍNH GIÁ, MÃ ĐƠN & NHÃN TRẠNG THÁI ====================

    private void RecalculateOrderTotals(Order order)
    {
        decimal productTotal = order.Items.Sum(i => i.Quantity * i.UnitPrice);
        decimal serviceTotal = order.Appointments.Sum(a =>
            (a.AdjustedPrice.HasValue && a.IsAdjustmentConfirmed) ? a.AdjustedPrice.Value : a.Price);

        order.Subtotal = productTotal + serviceTotal;
        order.Total = Math.Max(0, order.Subtotal - order.Discount + order.ShippingFee);
    }

    private async Task<string> GenerateUniqueOrderCodeAsync(DateTime now)
    {
        var prefix = $"PC{now:yyMMdd}";
        for (int attempt = 0; attempt < 10; attempt++)
        {
            var suffix = Random.Shared.Next(100000, 999999);
            var code = $"{prefix}{suffix}";
            if (!await db.Orders.AnyAsync(o => o.Code == code))
                return code;
        }
        return $"{prefix}{DateTime.UtcNow.Ticks % 1000000:D6}";
    }

    private static ScheduleAppointmentBlock MapToScheduleBlock(Appointment a)
    {
        var custName = !string.IsNullOrWhiteSpace(a.Order?.GuestName)
            ? a.Order.GuestName
            : (a.Order?.User?.FullName ?? "Khách");

        return new ScheduleAppointmentBlock
        {
            AppointmentId = a.Id,
            OrderId = a.OrderId,
            OrderCode = a.Order?.Code ?? "—",
            CustomerName = custName,
            PetName = a.PetName,
            ServiceName = a.Service?.Name ?? "Dịch vụ",
            StartAt = a.StartAt,
            EndAt = a.EndAt,
            Status = a.Status,
            IsWalkIn = a.IsWalkIn
        };
    }

    public static string GetOrderStatusLabel(OrderStatus status) => status switch
    {
        OrderStatus.ChoThanhToan => "Chờ thanh toán",
        OrderStatus.DaXacNhan => "Đã xác nhận",
        OrderStatus.DaCheckIn => "Đã check-in",
        OrderStatus.DangThucHien => "Đang thực hiện",
        OrderStatus.SanSangDon => "Sẵn sàng đón",
        OrderStatus.HoanTat => "Hoàn tất",
        OrderStatus.DaHuy => "Đã hủy",
        OrderStatus.KhongDen => "Không đến",
        _ => status.ToString()
    };

    public static string GetDeliveryStatusLabel(DeliveryStatus status) => status switch
    {
        DeliveryStatus.ChoLayHang => "Chờ lấy hàng",
        DeliveryStatus.DangGiao => "Đang giao",
        DeliveryStatus.DaGiao => "Đã giao",
        DeliveryStatus.GiaoThatBai => "Giao thất bại",
        _ => status.ToString()
    };
}