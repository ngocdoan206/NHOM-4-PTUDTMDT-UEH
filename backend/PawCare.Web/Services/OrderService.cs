using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// Theo dõi và hủy đơn của khách (F12)
public class OrderService(ApplicationDbContext db)
{
    // Danh sách đơn của khách, mới nhất trước, lọc được theo trạng thái
    public async Task<OrdersPageViewModel> ListAsync(string userId, OrderStatus? status)
    {
        var q = db.Orders.Where(o => o.UserId == userId);
        if (status != null) q = q.Where(o => o.Status == status);

        var orders = await q
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Appointments).ThenInclude(a => a.Service)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return new OrdersPageViewModel
        {
            Filter = status,
            Rows = orders.Select(o => new OrderRowViewModel
            {
                Code = o.Code,
                CreatedAt = o.CreatedAt,
                Kind = o.Appointments.Count > 0 && o.Items.Count > 0 ? "Lịch hẹn + Sản phẩm"
                     : o.Appointments.Count > 0 ? "Lịch hẹn" : "Sản phẩm",
                Summary = string.Join(", ",
                    o.Appointments.Select(a => a.Service.Name)
                    .Concat(o.Items.Select(i => $"{i.Product.Name} × {i.Quantity}"))),
                FirstAppointmentAt = o.Appointments.Count > 0 ? o.Appointments.Min(a => a.StartAt) : null,
                Status = o.Status,
                DeliveryStatus = o.DeliveryStatus,
                FulfillmentMethod = o.FulfillmentMethod,
                Total = o.Total
            }).ToList()
        };
    }

    // Chi tiết đơn: chỉ chủ đơn xem được, người khác nhận null (controller trả 404)
    public async Task<OrderDetailViewModel> GetDetailAsync(string userId, string code)
    {
        var order = await LoadAsync(userId, code, forDetail: true);
        if (order == null) return null;
        return new OrderDetailViewModel
        {
            Order = order,
            Cancel = Evaluate(order, BookingRules.Now()),
            PaidOnline = order.Payments.Any(p => p.Status == PaymentStatus.ThanhCong)
        };
    }

    // Quy tắc hủy (kiểm tra ở máy chủ, trang chỉ dùng kết quả này để ẩn/hiện nút)
    public static CancelInfo Evaluate(Order o, DateTime now)
    {
        if (o.Status != OrderStatus.ChoThanhToan && o.Status != OrderStatus.DaXacNhan)
            return new(false, "Đơn ở trạng thái này không thể hủy.");

        // Bước 3: khách hủy lịch hẹn lúc nào cũng được trước khi check-in; số hoàn và lỗi lỡ hẹn tính theo giờ còn lại đến giờ hẹn sớm nhất
        var preview = o.Appointments.Count > 0 ? QuyTacHuy.Tinh(o, now, tiemHuy: false) : null;

        if (o.Items.Count > 0 && o.DeliveryStatus != null && o.DeliveryStatus != DeliveryStatus.ChoLayHang)
            return new(false, "Đơn đã giao cho đơn vị vận chuyển nên không hủy được.");

        return new(true, null, preview);
    }

    public async Task<CartResult> CancelAsync(string userId, string code)
    {
        var order = await LoadAsync(userId, code, forDetail: false);
        if (order == null) return new(false, "Không tìm thấy đơn hàng.");

        var info = Evaluate(order, BookingRules.Now());
        if (!info.CanCancel) return new(false, info.Reason);

        await using var tx = await db.Database.BeginTransactionAsync();
        var now = BookingRules.Now();

        // Đổi trạng thái có điều kiện: nếu đơn vừa bị đổi (tiệm check-in, job hết hạn) thì không hủy nữa
        var rows = await db.Orders
            .Where(o => o.Id == order.Id && (o.Status == OrderStatus.ChoThanhToan || o.Status == OrderStatus.DaXacNhan))
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.DaHuy)
                .SetProperty(o => o.UpdatedAt, (DateTime?)now));
        if (rows == 0) return new(false, "Đơn vừa thay đổi trạng thái nên không hủy được.");

        // Bước 3: ghi số được hoàn và lỗi lỡ hẹn (chỉ đơn có lịch hẹn)
        var huy = info.Preview;
        if (huy != null)
            await db.Orders.Where(o => o.Id == order.Id).ExecuteUpdateAsync(s => s
                .SetProperty(o => o.RefundAmount, huy.SoTienHoan)
                .SetProperty(o => o.RefundStatus, huy.SoTienHoan > 0 ? TrangThaiHoan.ChoHoan : TrangThaiHoan.KhongHoan)
                .SetProperty(o => o.CoTinhLoi, huy.TinhLoi));

        // Lịch hẹn chuyển Đã hủy: khung giờ của groomer được mở lại vì F08 chỉ khóa các lịch đang hoạt động
        await db.Appointments
            .Where(a => a.OrderId == order.Id && (a.Status == OrderStatus.ChoThanhToan || a.Status == OrderStatus.DaXacNhan))
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, OrderStatus.DaHuy));

        // Còn lịch hẹn không hủy được (vừa check-in) thì hoàn tác toàn bộ
        var stillActive = await db.Appointments.AnyAsync(a => a.OrderId == order.Id && a.Status != OrderStatus.DaHuy);
        if (stillActive)
        {
            await tx.RollbackAsync();
            return new(false, "Lịch hẹn đã được tiệm xử lý nên không hủy được.");
        }

        // Trả hàng về kho (F10 đã trừ kho lúc đặt)
        foreach (var item in order.Items)
        {
            var pid = item.ProductId;
            var qty = item.Quantity;
            await db.Products.Where(p => p.Id == pid)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Stock, p => p.Stock + qty));
        }

        // Trả lượt dùng voucher (F16)
        if (order.VoucherId != null)
        {
            var vid = order.VoucherId.Value;
            await db.Vouchers.Where(v => v.Id == vid && v.UsedCount > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, v => v.UsedCount - 1));
        }

        await tx.CommitAsync();
        var msg = $"Đã hủy đơn {order.Code}.";
        if (huy != null && huy.SoTienHoan > 0) msg += $" Chờ hoàn {huy.SoTienHoan:N0} đ, tiệm sẽ hoàn tiền thủ công cho bạn.";
        else if (huy != null && huy.DaThanhToan > 0) msg += " Hủy dưới 2 giờ trước giờ hẹn nên khoản đã trả không được hoàn.";
        if (huy is { TinhLoi: true }) msg += " Lần hủy này được tính là 1 lần không đến.";
        return new(true, msg);
    }

    // Đơn sản phẩm đang chờ VNPay: đổi sang trả sau (COD khi giao tận nơi, trả khi lấy hàng khi lấy tại tiệm).
    // Cập nhật có điều kiện trên đúng đơn cũ nên bấm hai lần không tạo đơn mới, tổng tiền giữ nguyên.
    public async Task<CartResult> DoiSangTraSauAsync(string userId, string code)
    {
        var now = BookingRules.Now();
        var rows = await db.Orders
            .Where(o => o.Code == code && o.UserId == userId && o.Status == OrderStatus.ChoThanhToan
                        && o.PaymentMethod == PaymentMethod.VNPay && o.HoldExpiresAt > now && !o.Appointments.Any())
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.PaymentMethod, o => o.FulfillmentMethod == FulfillmentMethod.LayTaiTiem ? PaymentMethod.TraTaiTiem : PaymentMethod.COD)
                .SetProperty(o => o.Status, OrderStatus.DaXacNhan)
                .SetProperty(o => o.HoldExpiresAt, (DateTime?)null)
                .SetProperty(o => o.UpdatedAt, (DateTime?)now));
        return rows == 1
            ? new(true, "Đã đổi cách thanh toán. Đơn hàng đã được xác nhận.")
            : new(false, "Đơn không còn chờ thanh toán nên không đổi được.");
    }

    // Lọc theo cả Code và UserId nên không xem hay hủy được đơn của người khác
    private Task<Order> LoadAsync(string userId, string code, bool forDetail)
    {
        var q = db.Orders
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Appointments).ThenInclude(a => a.Service)
            .AsQueryable();
        if (forDetail)
            q = q.Include(o => o.Appointments).ThenInclude(a => a.Groomer)
                 .Include(o => o.ShippingZone)
                 .Include(o => o.Payments);
        return q.FirstOrDefaultAsync(o => o.Code == code && o.UserId == userId);
    }
}
