using System.Data;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// ============================================================ Bước 3: hủy lịch, lỡ hẹn, hoàn tiền

// Kết quả tính hoàn tiền khi hủy (xem trước ở modal và ghi thật lúc hủy dùng chung một hàm)
public record KetQuaHuyTinh(int PhanTram, decimal SoTienHoan, bool TinhLoi, DateTime GioHenSomNhat, decimal DaThanhToan, bool TiemHuy);

public static class QuyTacHuy
{
    // Tính theo giờ hẹn sớm nhất của đơn. Phải gọi TRƯỚC khi đổi trạng thái đơn (cần biết đơn đã xác nhận hay còn giữ chỗ).
    public static KetQuaHuyTinh Tinh(Order o, DateTime now, bool tiemHuy)
    {
        var con = o.Appointments.Where(a => a.Status != OrderStatus.DaHuy && a.Status != OrderStatus.KhongDen).ToList();
        var gio = con.Count > 0 ? con.Min(a => a.StartAt) : now;
        var pct = BookingRules.PhanTramHoan(gio, now, tiemHuy);
        var hoan = Math.Floor(o.PaidAmount * pct / 100m);
        // Chỉ đơn đã xác nhận của tài khoản thật mới bị tính lỗi; giữ chỗ chưa xác nhận thì không
        var loi = o.Status == OrderStatus.DaXacNhan && o.UserId != null && BookingRules.TinhLoiKhiHuy(gio, now, tiemHuy);
        return new KetQuaHuyTinh(pct, hoan, loi, gio, o.PaidAmount, tiemHuy);
    }

    public static void Ghi(Order o, KetQuaHuyTinh k)
    {
        o.RefundAmount = k.SoTienHoan;
        o.RefundStatus = k.SoTienHoan > 0 ? TrangThaiHoan.ChoHoan : TrangThaiHoan.KhongHoan;
        o.CoTinhLoi = k.TinhLoi;
    }

    // Mọi bé đều không đến thì cả đơn thành Không đến: mất cọc, tính 1 lần lỡ hẹn cho tài khoản (giống hủy dưới 2 giờ)
    public static bool CapNhatKhiHetBeKhongDen(Order o, DateTime now)
    {
        if (!o.Appointments.Any(a => a.Status == OrderStatus.KhongDen)) return false;
        if (!o.Appointments.All(a => a.Status is OrderStatus.KhongDen or OrderStatus.DaHuy)) return false;
        o.Status = OrderStatus.KhongDen;
        o.HoldExpiresAt = null;
        o.CoTinhLoi = o.UserId != null;
        o.RefundAmount = 0;
        o.RefundStatus = TrangThaiHoan.KhongHoan;
        o.UpdatedAt = now;
        return true;
    }
}

public record KetQuaHoanTac(bool Ok, string Message, bool CanGioMoi = false);

public class HuyLichService(ApplicationDbContext db, LichKeoThaService lich)
{
    // ---------------------------------------------------------------- tự động không đến (mỗi phút)

    // Bé nào quá giờ hẹn 15 phút mà chưa check-in thì chuyển Không đến và nhả khung giờ (khung giờ trống lại vì
    // các truy vấn giờ trống bỏ qua lịch Không đến). Xét từng bé theo giờ riêng; đơn chỉ thành Không đến khi mọi bé đều không đến.
    // Lịch tại quầy không bị xử lý: khách đang đứng ở tiệm.
    public async Task<int> TuDongKhongDenAsync(DateTime now)
    {
        var cutoff = now.AddMinutes(-BookingRules.GraceMinutes);
        var gioiHanCu = now.AddHours(-BookingRules.UndoNoShowHours);   // Lịch cũ hơn 24 giờ (dữ liệu tồn trước đây) không bị tự động đổi, tránh tính lỗi oan
        var ids = await db.Orders.AsNoTracking()
            .Where(o => o.Status != OrderStatus.ChoThanhToan && o.Status != OrderStatus.DaHuy
                        && o.Status != OrderStatus.KhongDen && o.Status != OrderStatus.HoanTat
                        && o.Appointments.Any(a => a.Status == OrderStatus.DaXacNhan && !a.IsWalkIn && a.StartAt <= cutoff && a.StartAt >= gioiHanCu))
            .Select(o => o.Id).ToListAsync();

        var tong = 0;
        foreach (var id in ids) tong += await XuLyMotDonAsync(id, now, cutoff, gioiHanCu);
        return tong;
    }

    private async Task<int> XuLyMotDonAsync(int id, DateTime now, DateTime cutoff, DateTime gioiHanCu)
    {
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM Orders WITH (UPDLOCK, ROWLOCK) WHERE Id = {id}");
        var order = await db.Orders.Include(o => o.Appointments).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null) { await tx.RollbackAsync(); return 0; }

        var doi = 0;
        foreach (var nhom in order.Appointments.GroupBy(LichKeoThaService.KhoaBe))
        {
            var list = nhom.ToList();
            if (list.Any(a => a.Status != OrderStatus.DaXacNhan) || list.Any(a => a.IsWalkIn)) continue;
            // Mốc tính 15 phút: giờ hẹn của bé, hoặc lần hoàn tác "Không đến" gần nhất nếu muộn hơn (cho Admin kịp check-in)
            var moc = list.Min(a => a.StartAt);
            var hoanTac = list.Max(a => a.NoShowUndoneAt);
            if (hoanTac != null && hoanTac > moc) moc = hoanTac.Value;
            if (moc > cutoff || list.Min(a => a.StartAt) < gioiHanCu) continue;
            foreach (var a in list) { a.Status = OrderStatus.KhongDen; a.NoShowAt = now; doi++; }
        }
        if (doi == 0) { await tx.RollbackAsync(); return 0; }

        order.UpdatedAt = now;
        QuyTacHuy.CapNhatKhiHetBeKhongDen(order, now);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return doi;
    }

    // ---------------------------------------------------------------- check-in từng bé

    // "Khách đã đến": check-in riêng một bé (các dịch vụ của bé đó). Đơn chuyển Đã check-in khi bé đầu tiên đến.
    public async Task<(bool Ok, string Message)> KhachDaDenAsync(int orderId, int anchorAppointmentId, DateTime now)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM Orders WITH (UPDLOCK, ROWLOCK) WHERE Id = {orderId}");
        var order = await db.Orders.Include(o => o.Appointments).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return (false, "Không tìm thấy đơn hàng.");
        if (order.Status is not (OrderStatus.DaXacNhan or OrderStatus.DaCheckIn))
            return (false, "Đơn không ở trạng thái cho phép check-in.");

        var anchor = order.Appointments.FirstOrDefault(a => a.Id == anchorAppointmentId);
        if (anchor == null) return (false, "Không tìm thấy bé trong đơn.");
        var nhom = order.Appointments.Where(a => LichKeoThaService.KhoaBe(a) == LichKeoThaService.KhoaBe(anchor)).ToList();
        if (nhom.Any(a => a.Status != OrderStatus.DaXacNhan))
            return (false, $"{anchor.PetName} không ở trạng thái Đã xác nhận nên không check-in được.");
        if (DateOnly.FromDateTime(now) < DateOnly.FromDateTime(nhom.Min(a => a.StartAt)))
            return (false, $"Không thể check-in trước ngày hẹn ({nhom.Min(a => a.StartAt):dd/MM/yyyy}).");

        foreach (var a in nhom) { a.Status = OrderStatus.DaCheckIn; a.CheckedInAt = now; }
        if (order.Status == OrderStatus.DaXacNhan) order.Status = OrderStatus.DaCheckIn;
        order.UpdatedAt = now;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return (true, $"Đã check-in {anchor.PetName}.");
    }

    // ---------------------------------------------------------------- hoàn tác không đến

    // Trong 24 giờ kể từ lúc bị đánh dấu: trả các lịch Không đến về Đã xác nhận và trừ lại số lần không đến.
    // Nếu giờ cũ đã có lịch khác thì báo cần chọn giờ mới (gioMoi = giờ bắt đầu của bé sớm nhất; các bé khác dời theo).
    public async Task<KetQuaHoanTac> HoanTacKhongDenAsync(int orderId, DateTime? gioMoi, DateTime now)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM Orders WITH (UPDLOCK, ROWLOCK) WHERE Id = {orderId}");
        var order = await db.Orders.Include(o => o.Appointments).FirstOrDefaultAsync(o => o.Id == orderId);
        if (order == null) return new(false, "Không tìm thấy đơn hàng.");

        var kd = order.Appointments.Where(a => a.Status == OrderStatus.KhongDen).ToList();
        if (kd.Count == 0) return new(false, "Đơn không có lịch nào ở trạng thái Không đến.");
        if (kd.Any(a => a.NoShowAt == null || now - a.NoShowAt > TimeSpan.FromHours(BookingRules.UndoNoShowHours)))
            return new(false, $"Đã quá {BookingRules.UndoNoShowHours} giờ kể từ lúc đánh dấu Không đến nên không hoàn tác được.");

        TimeSpan delta = gioMoi == null ? TimeSpan.Zero : gioMoi.Value - kd.Min(a => a.StartAt);
        var vitri = kd.Select(a => new ViTriMoi(a.Id, a.StartAt + delta, a.GroomerId)).ToList();

        await lich.KhoaGroomersAsync(vitri.Select(v => v.GroomerId));
        var loi = await lich.KiemTraAsync(vitri, now, choQuaKhu: gioMoi == null, new[] { OrderStatus.KhongDen });
        if (loi != null)
        {
            await tx.RollbackAsync();
            return gioMoi == null
                ? new(false, $"Giờ cũ không còn trống: {loi} Vui lòng chọn giờ mới.", CanGioMoi: true)
                : new(false, loi, CanGioMoi: true);
        }

        if (gioMoi != null) LichKeoThaService.ApDung(kd, vitri, now);
        foreach (var a in kd) { a.Status = OrderStatus.DaXacNhan; a.NoShowAt = null; a.NoShowUndoneAt = now; }
        if (order.Status == OrderStatus.KhongDen)
        {
            order.Status = OrderStatus.DaXacNhan;
            order.CoTinhLoi = false;           // Trừ lại 1 lần không đến
        }
        order.UpdatedAt = now;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, $"Đã hoàn tác Không đến cho đơn {order.Code}.");
    }

    // ---------------------------------------------------------------- hoàn tiền thủ công

    // Admin hoàn tiền ngoài hệ thống rồi bấm "Đã hoàn tiền"
    public async Task<(bool Ok, string Message)> DaHoanTienAsync(int orderId, DateTime now)
    {
        var rows = await db.Orders.Where(o => o.Id == orderId && o.RefundStatus == TrangThaiHoan.ChoHoan)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.RefundStatus, TrangThaiHoan.DaHoan).SetProperty(o => o.UpdatedAt, (DateTime?)now));
        return rows == 0 ? (false, "Đơn không ở trạng thái Chờ hoàn.") : (true, "Đã ghi nhận hoàn tiền.");
    }
}
