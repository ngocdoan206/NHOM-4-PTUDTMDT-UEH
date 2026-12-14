using System.Data;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// ============================================================ Bước 3: dời lịch (kéo thả ở trang lịch Admin)
// Mọi lần dời đều kiểm tra lại đủ quy tắc như lúc giữ chỗ: ca làm, nghỉ giữa ca, ngày nghỉ, đệm 5 phút giữa hai đơn,
// groomer làm được dịch vụ, không quá 19:00. Hợp lệ thì lưu, không thì trả lý do và không đổi gì.

// Vị trí của một dòng lịch hẹn: giờ bắt đầu và groomer
public record ViTriMoi(int AppointmentId, DateTime Start, int GroomerId);

public record KetQuaDoi(bool Ok, string Message, List<ViTriMoi> Cu = null, List<ViTriMoi> Moi = null);

public class LichKeoThaService(ApplicationDbContext db)
{
    // Khóa groomer theo thứ tự Id (tránh deadlock). Chỉ gọi khi đã có transaction.
    public async Task KhoaGroomersAsync(IEnumerable<int> groomerIds)
    {
        foreach (var gid in groomerIds.Distinct().OrderBy(x => x))
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM Groomers WITH (UPDLOCK, ROWLOCK) WHERE Id = {gid}");
    }

    // Kéo một khối lịch tới giờ / groomer khác. Khối được kéo kéo theo cả các dịch vụ của cùng bé;
    // đơn Nối tiếp thì các bé sau (cùng groomer) dời theo cùng một khoảng và cùng groomer mới.
    public async Task<KetQuaDoi> DoiLichAsync(int appointmentId, DateTime start, int groomerId, DateTime now)
    {
        var anchor = await db.Appointments.AsNoTracking().Include(a => a.Order).FirstOrDefaultAsync(a => a.Id == appointmentId);
        if (anchor == null) return new(false, "Không tìm thấy lịch hẹn.");
        if (anchor.Status != OrderStatus.DaXacNhan)
            return new(false, "Chỉ dời được lịch ở trạng thái Đã xác nhận (chưa check-in).");

        var all = await db.Appointments.AsNoTracking().Where(a => a.OrderId == anchor.OrderId).OrderBy(a => a.StartAt).ThenBy(a => a.Id).ToListAsync();
        var delta = start - anchor.StartAt;
        var khoa = KhoaBe(anchor);
        var anchorGroup = all.Where(a => KhoaBe(a) == khoa && a.Status != OrderStatus.DaHuy).ToList();
        var anchorStart = anchorGroup.Min(a => a.StartAt);
        var groomerCu = anchor.GroomerId;

        var dichuyen = new List<Appointment>(anchorGroup);
        if (anchor.Order.CachXep == CachXep.NoiTiep)
        {
            // Các bé xếp sau trong cùng đơn nối tiếp (làm sau bé được kéo) dời theo
            dichuyen.AddRange(all.Where(a => a.Status != OrderStatus.DaHuy && KhoaBe(a) != khoa && a.StartAt >= anchorStart
                                             && a.GroomerId == groomerCu));
        }

        var moi = dichuyen.Select(a => new ViTriMoi(a.Id, a.StartAt + delta, groomerId)).ToList();
        return await DatViTriAsync(moi, now);
    }

    // Đặt các dòng lịch vào vị trí cho trước (cũng dùng cho nút "Hoàn tác" của toast). Tất cả hợp lệ mới lưu, không thì không đổi gì.
    public async Task<KetQuaDoi> DatViTriAsync(List<ViTriMoi> vitri, DateTime now)
    {
        if (vitri == null || vitri.Count == 0) return new(false, "Không có lịch nào để dời.");
        var ids = vitri.Select(v => v.AppointmentId).ToList();
        var cuGroomers = await db.Appointments.AsNoTracking().Where(a => ids.Contains(a.Id)).Select(a => a.GroomerId).ToListAsync();

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        await KhoaGroomersAsync(vitri.Select(v => v.GroomerId).Concat(cuGroomers));
        db.ChangeTracker.Clear();

        var loi = await KiemTraAsync(vitri, now, choQuaKhu: false, new[] { OrderStatus.DaXacNhan });
        if (loi != null) { await tx.RollbackAsync(); return new(false, loi); }

        var appts = await db.Appointments.Include(a => a.Order).Where(a => ids.Contains(a.Id)).ToListAsync();
        var cu = appts.Select(a => new ViTriMoi(a.Id, a.StartAt, a.GroomerId)).ToList();
        ApDung(appts, vitri, now);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(true, "Đã dời lịch.", cu, vitri);
    }

    // Kiểm tra từng dòng ở vị trí mới. Trả về câu lỗi đầu tiên, hoặc null nếu tất cả hợp lệ.
    // choQuaKhu: true thì cho phép giờ ở quá khứ (dùng khi hoàn tác "Không đến" về đúng giờ cũ).
    public async Task<string> KiemTraAsync(List<ViTriMoi> vitri, DateTime now, bool choQuaKhu, OrderStatus[] trangThaiChoPhep)
    {
        var ids = vitri.Select(v => v.AppointmentId).ToList();
        var appts = await db.Appointments.Include(a => a.Order).Include(a => a.Service).Where(a => ids.Contains(a.Id)).ToListAsync();
        if (appts.Count != ids.Distinct().Count()) return "Không tìm thấy lịch hẹn cần dời.";

        var groomerIds = vitri.Select(v => v.GroomerId).Distinct().ToList();
        var groomers = await db.Groomers.Include(g => g.Services).Include(g => g.Shifts).Include(g => g.DaysOff)
            .Where(g => groomerIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id);

        var open = BookingService.ToMinutes(BookingRules.OpenTime);
        var close = BookingService.ToMinutes(BookingRules.CloseTime);
        var tinh = new List<(Appointment A, ViTriMoi V, DateTime End)>();

        foreach (var v in vitri)
        {
            var a = appts.First(x => x.Id == v.AppointmentId);
            if (!trangThaiChoPhep.Contains(a.Status)) return $"Lịch của {a.PetName} không còn ở trạng thái cho phép dời.";
            if (!groomers.TryGetValue(v.GroomerId, out var g) || !g.IsActive) return "Groomer được chọn không tồn tại hoặc đã ngưng làm.";

            var dur = a.EndAt - a.StartAt;
            var end = v.Start + dur;
            tinh.Add((a, v, end));

            if ((int)v.Start.TimeOfDay.TotalMinutes % BookingRules.StepMinutes != 0)
                return "Giờ bắt đầu phải là bội số của 15 phút.";
            if (!choQuaKhu && v.Start < now)
                return "Không dời được về giờ đã qua.";
            if (v.Start.Date != end.Date) return $"{a.PetName}: lịch phải bắt đầu và kết thúc trong cùng một ngày.";

            var sm = (int)v.Start.TimeOfDay.TotalMinutes;
            var em = (int)end.TimeOfDay.TotalMinutes;
            if (em > close) return $"{a.PetName}: vượt quá giờ đóng cửa {BookingRules.CloseTime:HH\\:mm} (kết thúc {end:HH\\:mm}).";
            if (sm < open) return $"{a.PetName}: sớm hơn giờ mở cửa {BookingRules.OpenTime:HH\\:mm}.";

            if (g.Services.All(s => s.ProductId != a.ServiceId))
                return $"Groomer {g.Name} không làm dịch vụ {a.Service?.Name ?? "này"}.";

            var date = DateOnly.FromDateTime(v.Start);
            if (g.DaysOff.Any(d => d.Date == date)) return $"Groomer {g.Name} nghỉ ngày {date:dd/MM}.";
            if (!g.Shifts.Any(s => s.DayOfWeek == date.DayOfWeek)) return $"Groomer {g.Name} không có ca làm ngày {date:dd/MM}.";
            if (!BookingService.DoanLamViec(g, date).Any(seg => sm >= seg.Begin && em <= seg.Finish))
                return $"{v.Start:HH\\:mm}–{end:HH\\:mm} nằm ngoài ca làm hoặc rơi vào giờ nghỉ của {g.Name}.";

            // Trùng với lịch khác của groomer (không tính các dòng đang được dời); giữa hai đơn khác nhau chừa 5 phút dọn dẹp
            var buf = TimeSpan.FromMinutes(BookingRules.BufferMinutes);
            var gid = v.GroomerId;
            var rivals = await db.Appointments.Include(r => r.Order)
                .Where(r => r.GroomerId == gid && !ids.Contains(r.Id)
                            && r.StartAt < end + buf && r.EndAt > v.Start - buf
                            && r.Status != OrderStatus.DaHuy && r.Status != OrderStatus.KhongDen
                            && (r.Status != OrderStatus.ChoThanhToan || r.Order.HoldExpiresAt == null || r.Order.HoldExpiresAt > now))
                .AsNoTracking().ToListAsync();
            foreach (var r in rivals)
            {
                var b = r.OrderId == a.OrderId ? TimeSpan.Zero : buf;
                if (r.StartAt < end + b && r.EndAt + b > v.Start)
                {
                    var chongThat = r.StartAt < end && r.EndAt > v.Start;
                    return chongThat
                        ? $"Trùng giờ với lịch của {r.PetName} ({r.StartAt:HH\\:mm}–{r.EndAt:HH\\:mm}) của {g.Name}."
                        : $"Chưa đủ {BookingRules.BufferMinutes} phút dọn dẹp so với lịch của {r.PetName} ({r.StartAt:HH\\:mm}–{r.EndAt:HH\\:mm}) của {g.Name}.";
                }
            }
        }

        // Các dòng được dời không được chồng lên nhau trên cùng groomer
        for (var i = 0; i < tinh.Count; i++)
            for (var j = i + 1; j < tinh.Count; j++)
            {
                var x = tinh[i]; var y = tinh[j];
                if (x.V.GroomerId != y.V.GroomerId) continue;
                var b = x.A.OrderId == y.A.OrderId ? TimeSpan.Zero : TimeSpan.FromMinutes(BookingRules.BufferMinutes);
                if (x.V.Start < y.End + b && x.End + b > y.V.Start)
                    return $"{x.A.PetName} và {y.A.PetName} sẽ bị chồng giờ nhau khi dời.";
            }
        return null;
    }

    public static void ApDung(List<Appointment> appts, List<ViTriMoi> vitri, DateTime now)
    {
        foreach (var v in vitri)
        {
            var a = appts.First(x => x.Id == v.AppointmentId);
            var dur = a.EndAt - a.StartAt;
            a.StartAt = v.Start;
            a.EndAt = v.Start + dur;
            a.GroomerId = v.GroomerId;
            if (a.Order != null) a.Order.UpdatedAt = now;
        }
    }

    // Khóa nhận diện một bé trong đơn (khách vãng lai chưa có hồ sơ thì dùng tên bé)
    public static string KhoaBe(Appointment a) => a.PetId?.ToString() ?? "n:" + a.PetName;
}
