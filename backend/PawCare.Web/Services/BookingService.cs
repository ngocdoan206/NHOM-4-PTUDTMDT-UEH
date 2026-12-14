using System.Data;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// ============================================================ Bước 2: đặt lịch nhiều bé
// Một lần hẹn (Order) gồm 1–3 bé; mỗi bé 1–4 dịch vụ, làm liền nhau bởi cùng một groomer.
// Mỗi cặp (bé, dịch vụ) là một dòng Appointment.

// Một bé trong yêu cầu đặt lịch. Thời lượng và giá do máy chủ điền (ChuanBiAsync, PricingService).
public class BeDatLich
{
    public int PetId { get; set; }
    public string PetName { get; set; }
    public PetSpecies PetSpecies { get; set; }
    public decimal WeightKg { get; set; }
    public CoatLength Coat { get; set; }
    public List<int> ServiceIds { get; set; } = new();   // Đúng thứ tự khách chọn
    public List<int> Durations { get; set; } = new();    // Phút, cùng thứ tự ServiceIds
    public List<decimal> Prices { get; set; } = new();   // Giá từng dịch vụ (PricingService), dùng khi giữ chỗ
    public int GroomerId { get; set; }                   // Chỉ dùng khi Cùng lúc: 0 = bất kỳ
    public int Minutes => Durations.Sum();
}

public class YeuCauDatLich
{
    public List<BeDatLich> Pets { get; set; } = new();
    public CachXep CachXep { get; set; } = CachXep.NoiTiep;
    public int GroomerId { get; set; }                   // Chỉ dùng khi Nối tiếp: 0 = bất kỳ
    public int TotalMinutes => Pets.Sum(p => p.Minutes);
    // Thời gian chiếm chỗ của cả lần hẹn: Nối tiếp = tổng; Cùng lúc = bé lâu nhất
    public int SpanMinutes => CachXep == CachXep.CungLuc ? Pets.Max(p => p.Minutes) : TotalMinutes;
}

// Giao bé thứ PetIndex cho groomer, trong khoảng [Start, End)
public record PhanCong(int PetIndex, int GroomerId, DateTime Start, DateTime End);

// Một mốc bắt đầu còn trống và cách phân công groomer tại mốc đó
public record MocTrong(DateTime Start, DateTime End, List<PhanCong> PhanCong);

public class HoldResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public List<Appointment> Appointments { get; set; } = new();
    public List<MocTrong> Suggestions { get; set; } = new(); // Có khi giờ vừa chọn đã bị người khác giữ
}

public interface IBookingService
{
    // Groomer đang làm việc, kèm dịch vụ làm được, ca làm và ngày nghỉ
    Task<List<Groomer>> GetActiveGroomersAsync();

    // Điền thời lượng dịch vụ cho từng bé; trả về câu lỗi nếu dịch vụ không hợp lệ hoặc trùng thành phần
    Task<string> ChuanBiAsync(YeuCauDatLich req);

    // Có đủ groomer khác nhau làm được dịch vụ của từng bé để xếp Cùng lúc không (không xét giờ)
    Task<bool> CoTheCungLucAsync(YeuCauDatLich req);

    // Hạn mức đặt online theo số lần không đến của tài khoản (Bước 3)
    Task<HanMuc> LayHanMucAsync(string userId);
    Task<int> DemLanHenSapToiAsync(string userId, DateTime now);

    // Gợi ý các khung trống gần nhất trong hôm nay cho khách chờ tại quầy (không yêu cầu đặt trước 60 phút)
    Task<List<MocTrong>> GoiYTaiQuayAsync(YeuCauDatLich req, DateTime now, int max);

    // Lỗi theo tài khoản: quá số lần hẹn chưa diễn ra; ngày cụ thể thì thêm "bé đã có lịch ngày này"
    Task<string> KiemTraTaiKhoanAsync(string userId, IEnumerable<int> petIds, DateOnly? date, DateTime now);

    // Các mốc trống của một ngày theo đúng cách xếp đang chọn (đã gọi ChuanBiAsync)
    Task<List<MocTrong>> TimMocTrongAsync(YeuCauDatLich req, DateOnly date, DateTime now, string userId);

    // Số mốc trống của nhiều ngày liên tiếp (dải 7 ngày)
    Task<Dictionary<DateOnly, int>> DemMocTrongAsync(YeuCauDatLich req, DateOnly from, int days, DateTime now, string userId);

    // Gợi ý mốc gần nhất tính từ thời điểm đã chọn: các mốc sau đó trong cùng ngày trước, rồi sang ngày sau
    Task<List<MocTrong>> GoiYAsync(YeuCauDatLich req, DateTime from, DateTime now, string userId);

    // Giữ chỗ 10 phút cho cả lần hẹn trong 1 transaction (UPDLOCK tài khoản và các groomer liên quan)
    Task<HoldResult> GiuChoAsync(YeuCauDatLich req, Order order, DateTime start, DateTime now, string userId);

    // Hủy các đơn quá hạn giữ chỗ mà chưa thanh toán, trả về số đơn đã hủy
    Task<int> ReleaseExpiredHoldsAsync(DateTime now);
}

public class BookingService(ApplicationDbContext db) : IBookingService
{
    public Task<List<Groomer>> GetActiveGroomersAsync() =>
        db.Groomers
            .Include(g => g.Services).Include(g => g.Shifts).Include(g => g.DaysOff)
            .Where(g => g.IsActive)
            .OrderBy(g => g.Id)
            .AsNoTracking()
            .ToListAsync();

    public async Task<string> ChuanBiAsync(YeuCauDatLich req)
    {
        if (req.Pets.Count == 0) return "Vui lòng chọn ít nhất một bé.";
        if (req.Pets.Count > BookingRules.MaxPetsPerOrder) return $"Mỗi lần hẹn tối đa {BookingRules.MaxPetsPerOrder} bé.";
        if (req.Pets.Select(p => p.PetId).Distinct().Count() != req.Pets.Count) return "Mỗi bé chỉ chọn một lần.";

        var ids = req.Pets.SelectMany(p => p.ServiceIds).Distinct().ToList();
        var services = await db.Products.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.Type == ItemType.DichVu && p.IsActive)
            .ToDictionaryAsync(p => p.Id);

        foreach (var pet in req.Pets)
        {
            if (pet.ServiceIds.Count == 0) return $"Vui lòng chọn dịch vụ cho {pet.PetName}.";
            if (pet.ServiceIds.Count > BookingRules.MaxServicesPerPet) return $"{pet.PetName}: tối đa {BookingRules.MaxServicesPerPet} dịch vụ.";
            if (pet.ServiceIds.Distinct().Count() != pet.ServiceIds.Count) return $"{pet.PetName}: mỗi dịch vụ chỉ chọn một lần.";
            if (pet.ServiceIds.Any(id => !services.ContainsKey(id))) return "Dịch vụ đã chọn không còn được bán.";

            var list = pet.ServiceIds.Select(id => services[id]).ToList();
            var trung = ThanhPhanDichVuRules.KiemTra(pet.PetName, list);
            if (trung != null) return trung;

            pet.Durations = list.Select(s => s.DurationMinutes ?? BookingRules.DefaultDurationMinutes).ToList();
        }
        return null;
    }

    public async Task<bool> CoTheCungLucAsync(YeuCauDatLich req)
    {
        if (req.Pets.Count < 2) return false;
        var groomers = await GetActiveGroomersAsync();
        var sets = req.Pets.Select(p => groomers.Where(g => LamDuoc(g, p)).Select(g => g.Id).ToList()).ToList();
        return GanKhacNhau(sets, new List<int>()) != null;
    }

    // Lần hẹn chưa diễn ra: có lịch ở tương lai, đơn chưa Hoàn tất / Hủy / Không đến, giữ chỗ còn hạn
    public Task<int> DemLanHenSapToiAsync(string userId, DateTime now) =>
        db.Orders.CountAsync(o => o.UserId == userId
            && o.Status != OrderStatus.HoanTat && o.Status != OrderStatus.DaHuy && o.Status != OrderStatus.KhongDen
            && (o.Status != OrderStatus.ChoThanhToan || o.HoldExpiresAt == null || o.HoldExpiresAt > now)
            && o.Appointments.Any(a => a.StartAt > now && a.Status != OrderStatus.DaHuy));

    // Đếm động từ cờ CoTinhLoi trên đơn (không lưu cột trên tài khoản): hoàn tác "Không đến" chỉ cần tắt cờ, không bao giờ lệch số
    public async Task<HanMuc> LayHanMucAsync(string userId)
    {
        if (string.IsNullOrEmpty(userId)) return BookingRules.TinhHanMuc(0);
        var lan = await db.Orders.CountAsync(o => o.UserId == userId && o.CoTinhLoi);
        return BookingRules.TinhHanMuc(lan);
    }

    // Khung trống gần nhất từ lúc này (không cần đặt trước 60 phút): lấy từ hôm nay; hết giờ mở cửa thì sang các ngày kế tiếp.
    public async Task<List<MocTrong>> GoiYTaiQuayAsync(YeuCauDatLich req, DateTime now, int max)
    {
        var groomers = await GetActiveGroomersAsync();
        var result = new List<MocTrong>();
        for (var d = DateOnly.FromDateTime(now); result.Count < max && d <= DateOnly.FromDateTime(now).AddDays(7); d = d.AddDays(1))
        {
            var slots = await TimTrongNgayAsync(req, d, now, groomers, null, leadMinutes: 0);
            result.AddRange(slots.Where(s => s.Start >= now).Take(max - result.Count));
        }
        return result;
    }

    public async Task<string> KiemTraTaiKhoanAsync(string userId, IEnumerable<int> petIds, DateOnly? date, DateTime now)
    {
        var hanMuc = await LayHanMucAsync(userId);
        if (hanMuc.BiKhoa) return BookingRules.LockedMessage;

        var upcoming = await DemLanHenSapToiAsync(userId, now);
        if (upcoming >= hanMuc.ToiDaLanHen)
            return $"Bạn đang có {upcoming} lần hẹn sắp tới. Tài khoản của bạn tối đa {hanMuc.ToiDaLanHen} lần hẹn chưa diễn ra; vui lòng đợi lần hẹn gần nhất xong rồi đặt tiếp.";

        if (date == null) return null;
        var ids = petIds.ToList();
        var dayStart = date.Value.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var daCo = await db.Appointments
            .Where(a => a.PetId != null && ids.Contains(a.PetId.Value)
                        && a.StartAt >= dayStart && a.StartAt < dayEnd
                        && a.Status != OrderStatus.DaHuy
                        && (a.Status != OrderStatus.ChoThanhToan || a.Order.HoldExpiresAt == null || a.Order.HoldExpiresAt > now))
            .Select(a => a.PetName)
            .Distinct()
            .ToListAsync();
        if (daCo.Count > 0)
            return $"{string.Join(", ", daCo)} đã có lịch ngày {date.Value:dd/MM}. Mỗi bé chỉ một lịch mỗi ngày.";
        return null;
    }

    public async Task<List<MocTrong>> TimMocTrongAsync(YeuCauDatLich req, DateOnly date, DateTime now, string userId)
    {
        if (await KiemTraTaiKhoanAsync(userId, req.Pets.Select(p => p.PetId), date, now) != null) return new List<MocTrong>();
        var groomers = await GetActiveGroomersAsync();
        return await TimTrongNgayAsync(req, date, now, groomers, null);
    }

    public async Task<Dictionary<DateOnly, int>> DemMocTrongAsync(YeuCauDatLich req, DateOnly from, int days, DateTime now, string userId)
    {
        var result = new Dictionary<DateOnly, int>();
        var groomers = await GetActiveGroomersAsync();
        if (await KiemTraTaiKhoanAsync(userId, Array.Empty<int>(), null, now) != null)
        {
            for (var i = 0; i < days; i++) result[from.AddDays(i)] = 0;
            return result;
        }
        for (var i = 0; i < days; i++)
        {
            var d = from.AddDays(i);
            var petBan = await KiemTraTaiKhoanAsync(userId, req.Pets.Select(p => p.PetId), d, now);
            result[d] = petBan != null ? 0 : (await TimTrongNgayAsync(req, d, now, groomers, null)).Count;
        }
        return result;
    }

    public async Task<List<MocTrong>> GoiYAsync(YeuCauDatLich req, DateTime from, DateTime now, string userId)
    {
        var groomers = await GetActiveGroomersAsync();
        var result = new List<MocTrong>();
        var today = DateOnly.FromDateTime(now);
        var last = today.AddDays(BookingRules.MaxAdvanceDays);
        for (var d = DateOnly.FromDateTime(from); d <= last && result.Count < BookingRules.MaxSuggestions; d = d.AddDays(1))
        {
            if (await KiemTraTaiKhoanAsync(userId, req.Pets.Select(p => p.PetId), d, now) != null) continue;
            var slots = await TimTrongNgayAsync(req, d, now, groomers, null);
            result.AddRange(slots.Where(s => s.Start >= from).Take(BookingRules.MaxSuggestions - result.Count));
        }
        return result;
    }

    public async Task<HoldResult> GiuChoAsync(YeuCauDatLich req, Order order, DateTime start, DateTime now, string userId)
    {
        var date = DateOnly.FromDateTime(start);
        if (start < now.AddMinutes(BookingRules.MinLeadMinutes))
            return await FailWithSuggestionsAsync("Giờ đã chọn đã qua hoặc quá sát giờ hiện tại.", req, start, now, userId);
        if (date > DateOnly.FromDateTime(now).AddDays(BookingRules.MaxAdvanceDays))
            return Fail($"Chỉ nhận đặt trước tối đa {BookingRules.MaxAdvanceDays} ngày.");
        if ((int)start.TimeOfDay.TotalMinutes % BookingRules.StepMinutes != 0)
            return Fail("Giờ bắt đầu không hợp lệ.");

        var groomers = await GetActiveGroomersAsync();
        var lienQuan = groomers.Where(g => req.Pets.Any(p => LamDuoc(g, p))).Select(g => g.Id).OrderBy(id => id).ToList();
        if (lienQuan.Count == 0) return Fail("Hiện chưa có groomer nào làm được các dịch vụ đã chọn.");

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

        // Khóa tài khoản: hai tab của cùng khách phải xếp hàng, để không vượt giới hạn lần hẹn hay đặt trùng bé trong ngày
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM AspNetUsers WITH (UPDLOCK, ROWLOCK) WHERE Id = {userId}");
        // Khóa mọi groomer liên quan theo thứ tự Id (tránh deadlock): người đến sau sẽ thấy lịch của người trước
        foreach (var gid in lienQuan)
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM Groomers WITH (UPDLOCK, ROWLOCK) WHERE Id = {gid}");

        var loiTaiKhoan = await KiemTraTaiKhoanAsync(userId, req.Pets.Select(p => p.PetId), date, now);
        if (loiTaiKhoan != null)
        {
            await tx.RollbackAsync();
            return Fail(loiTaiKhoan);
        }

        // Kiểm tra lại đúng mốc khách chọn với dữ liệu mới nhất (đã khóa)
        var moc = (await TimTrongNgayAsync(req, date, now, groomers, start)).FirstOrDefault(m => m.Start == start);
        if (moc == null)
        {
            await tx.RollbackAsync();
            return await FailWithSuggestionsAsync("Giờ này vừa có người khác giữ. Mời bạn chọn một giờ gần đó.", req, start, now, userId);
        }

        order.Status = OrderStatus.ChoThanhToan;
        order.CachXep = req.CachXep;
        order.HoldExpiresAt = now.AddMinutes(BookingRules.HoldMinutes);
        order.UpdatedAt = now;
        if (order.Id == 0) db.Orders.Add(order);

        var result = new HoldResult { Success = true, ExpiresAt = order.HoldExpiresAt };
        foreach (var pc in moc.PhanCong.OrderBy(p => p.Start).ThenBy(p => p.PetIndex))
        {
            var pet = req.Pets[pc.PetIndex];
            var cursor = pc.Start;
            for (var i = 0; i < pet.ServiceIds.Count; i++)
            {
                var appointment = new Appointment
                {
                    Order = order,
                    PetId = pet.PetId,
                    PetName = pet.PetName,
                    PetSpecies = pet.PetSpecies,
                    WeightKg = pet.WeightKg,
                    Coat = pet.Coat,
                    ServiceId = pet.ServiceIds[i],
                    GroomerId = pc.GroomerId,
                    StartAt = cursor,
                    EndAt = cursor.AddMinutes(pet.Durations[i]),
                    Price = pet.Prices[i],
                    Status = OrderStatus.ChoThanhToan
                };
                cursor = appointment.EndAt;                 // Dịch vụ sau của cùng bé nối tiếp ngay
                db.Appointments.Add(appointment);
                result.Appointments.Add(appointment);
            }
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return result;
    }

    public async Task<int> ReleaseExpiredHoldsAsync(DateTime now)
    {
        var expired = await db.Orders
            .Include(o => o.Appointments)
            .Where(o => o.Status == OrderStatus.ChoThanhToan && o.HoldExpiresAt != null && o.HoldExpiresAt <= now && o.Appointments.Any())
            .ToListAsync();
        if (expired.Count == 0) return 0;

        // Đơn có áp mã (F16): khóa dòng voucher rồi mới đọc UsedCount, để việc trả lượt không ghi đè
        // lượt vừa được đơn khác giữ. Lưu cùng một lần SaveChangesAsync với việc hủy đơn.
        await using var tx = await db.Database.BeginTransactionAsync();
        var voucherIds = expired.Where(o => o.VoucherId != null).Select(o => o.VoucherId.Value).Distinct().ToList();
        var vouchers = new Dictionary<int, Voucher>();
        foreach (var vid in voucherIds)
        {
            var v = await db.Vouchers
                .FromSqlInterpolated($"SELECT * FROM Vouchers WITH (UPDLOCK, ROWLOCK) WHERE Id = {vid}")
                .FirstOrDefaultAsync();
            if (v != null) vouchers[vid] = v;
        }

        foreach (var order in expired)
        {
            order.Status = OrderStatus.DaHuy;
            order.UpdatedAt = now;
            foreach (var a in order.Appointments) a.Status = OrderStatus.DaHuy;

            // Trả lượt dùng voucher của đơn bị hủy vì hết giữ chỗ
            if (order.VoucherId != null && vouchers.TryGetValue(order.VoucherId.Value, out var voucher) && voucher.UsedCount > 0)
                voucher.UsedCount--;
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return expired.Count;
    }

    // ---------------------------------------------------------------- tìm mốc trống

    // Các mốc trống trong một ngày. chiMoc != null: chỉ xét đúng mốc đó (dùng khi giữ chỗ).
    private async Task<List<MocTrong>> TimTrongNgayAsync(YeuCauDatLich req, DateOnly date, DateTime now, List<Groomer> groomers, DateTime? chiMoc, int leadMinutes = BookingRules.MinLeadMinutes)
    {
        var result = new List<MocTrong>();
        if (req.Pets.Count == 0 || req.Pets.Any(p => p.Durations.Count == 0)) return result;
        if (req.CachXep == CachXep.CungLuc && req.Pets.Count < 2) req.CachXep = CachXep.NoiTiep;

        var today = DateOnly.FromDateTime(now);
        if (date < today || date > today.AddDays(BookingRules.MaxAdvanceDays)) return result;

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var busy = await LoadOccupyingAsync(groomers.Select(g => g.Id).ToList(), dayStart, dayStart.AddDays(1), now);
        var busyBy = groomers.ToDictionary(g => g.Id, g => busy.Where(a => a.GroomerId == g.Id).ToList());
        var segments = groomers.ToDictionary(g => g.Id, g => DoanLamViec(g, date));
        // Groomer ít lịch trong ngày được ưu tiên khi khách chọn "Bất kỳ" (chia đều việc)
        var load = groomers.ToDictionary(g => g.Id, g => busyBy[g.Id].Count);

        var earliest = now.AddMinutes(leadMinutes);
        var open = ToMinutes(BookingRules.OpenTime);
        var close = ToMinutes(BookingRules.CloseTime);
        var span = req.SpanMinutes;

        bool Ranh(int gid, DateTime s, DateTime e)
        {
            var sm = (int)(s - dayStart).TotalMinutes;
            var em = (int)(e - dayStart).TotalMinutes;
            return segments[gid].Any(seg => sm >= seg.Begin && em <= seg.Finish) && !HasConflict(busyBy[gid], s, e);
        }

        for (var m = open; m + span <= close; m += BookingRules.StepMinutes)
        {
            var start = dayStart.AddMinutes(m);
            if (chiMoc != null && start != chiMoc.Value) continue;
            if (start < earliest) continue;                                  // Đã qua hoặc sát giờ quá

            if (req.CachXep == CachXep.NoiTiep)
            {
                // Một groomer làm được mọi dịch vụ của mọi bé, trống liên tục từ đầu đến cuối (bé sau nối ngay bé trước, không đệm)
                var end = start.AddMinutes(span);
                var gid = groomers
                    .Where(g => (req.GroomerId == 0 || g.Id == req.GroomerId) && req.Pets.All(p => LamDuoc(g, p)))
                    .Where(g => Ranh(g.Id, start, end))
                    .OrderBy(g => load[g.Id]).ThenBy(g => g.Id)
                    .Select(g => (int?)g.Id).FirstOrDefault();
                if (gid == null) continue;

                var pc = new List<PhanCong>();
                var cursor = start;
                for (var i = 0; i < req.Pets.Count; i++)
                {
                    var e = cursor.AddMinutes(req.Pets[i].Minutes);
                    pc.Add(new PhanCong(i, gid.Value, cursor, e));
                    cursor = e;
                }
                result.Add(new MocTrong(start, end, pc));
            }
            else
            {
                // Cùng lúc: mỗi bé một groomer khác nhau, cùng giờ bắt đầu
                var sets = req.Pets.Select(p => groomers
                        .Where(g => (p.GroomerId == 0 || g.Id == p.GroomerId) && LamDuoc(g, p) && Ranh(g.Id, start, start.AddMinutes(p.Minutes)))
                        .OrderBy(g => load[g.Id]).ThenBy(g => g.Id)
                        .Select(g => g.Id).ToList())
                    .ToList();
                var gan = GanKhacNhau(sets, new List<int>());
                if (gan == null) continue;
                var pc = gan.Select((gid, i) => new PhanCong(i, gid, start, start.AddMinutes(req.Pets[i].Minutes))).ToList();
                result.Add(new MocTrong(start, start.AddMinutes(span), pc));
            }
        }
        return result;
    }

    // Gán mỗi bé một groomer khác nhau. sets[i] = groomer dùng được cho bé i (đã xếp theo ưu tiên).
    // Chọn trước bé có ít groomer phù hợp nhất; nếu bế tắc thì quay lui (tối đa 3 bé nên rất nhanh).
    // Trả về groomer theo đúng thứ tự bé, hoặc null nếu không gán được.
    private static List<int> GanKhacNhau(List<List<int>> sets, List<int> daDung)
    {
        var order = Enumerable.Range(0, sets.Count).OrderBy(i => sets[i].Count).ThenBy(i => i).ToList();
        var gan = new int[sets.Count];
        bool Thu(int k)
        {
            if (k == order.Count) return true;
            var i = order[k];
            foreach (var g in sets[i])
            {
                if (daDung.Contains(g)) continue;
                daDung.Add(g); gan[i] = g;
                if (Thu(k + 1)) return true;
                daDung.Remove(g);
            }
            return false;
        }
        return Thu(0) ? gan.ToList() : null;
    }

    // Groomer làm được mọi dịch vụ của bé (theo bảng GroomerService)
    private static bool LamDuoc(Groomer g, BeDatLich p) => p.ServiceIds.All(id => g.Services.Any(s => s.ProductId == id));

    // ---------------------------------------------------------------- hàm hỗ trợ

    // Lịch đang chiếm chỗ của các groomer trong khoảng [rangeStart, rangeEnd).
    // Không tính lịch đã hủy, không đến, và lịch "Chờ thanh toán" đã quá 10 phút giữ chỗ.
    private Task<List<Appointment>> LoadOccupyingAsync(List<int> groomerIds, DateTime rangeStart, DateTime rangeEnd, DateTime now)
    {
        return db.Appointments
            .Where(a => groomerIds.Contains(a.GroomerId)
                        && a.StartAt < rangeEnd && a.EndAt > rangeStart
                        && a.Status != OrderStatus.DaHuy && a.Status != OrderStatus.KhongDen
                        && (a.Status != OrderStatus.ChoThanhToan
                            || a.Order.HoldExpiresAt == null || a.Order.HoldExpiresAt > now))
            .AsNoTracking()
            .ToListAsync();
    }

    // Hai lịch giao nhau, có chừa thời gian dọn dẹp ở hai đầu (chỉ áp giữa các đơn khác nhau,
    // vì các bé trong cùng đơn đang xếp chưa nằm trong dữ liệu đã lưu)
    private static bool HasConflict(IEnumerable<Appointment> existing, DateTime start, DateTime end)
    {
        var buffer = TimeSpan.FromMinutes(BookingRules.BufferMinutes);
        return existing.Any(a => a.StartAt < end + buffer && a.EndAt + buffer > start);
    }

    // Các đoạn làm việc liên tục của groomer trong ngày (phút từ 0:00): ca làm trừ nghỉ trưa, bỏ ngày nghỉ riêng (F14),
    // rồi giao với giờ mở cửa 8:00–19:00
    internal static List<(int Begin, int Finish)> DoanLamViec(Groomer g, DateOnly date)
    {
        var result = new List<(int, int)>();
        if (g.DaysOff.Any(d => d.Date == date)) return result;

        var open = ToMinutes(BookingRules.OpenTime);
        var close = ToMinutes(BookingRules.CloseTime);
        foreach (var shift in g.Shifts.Where(s => s.DayOfWeek == date.DayOfWeek))
        {
            var shiftStart = ToMinutes(shift.StartTime);
            var shiftEnd = ToMinutes(shift.EndTime);
            var parts = new List<(int, int)>();
            if (shift.BreakStart != null && shift.BreakEnd != null)
            {
                parts.Add((shiftStart, ToMinutes(shift.BreakStart.Value)));
                parts.Add((ToMinutes(shift.BreakEnd.Value), shiftEnd));
            }
            else parts.Add((shiftStart, shiftEnd));

            foreach (var (b, f) in parts)
            {
                var begin = Math.Max(b, open);
                var finish = Math.Min(f, close);
                if (finish > begin) result.Add((begin, finish));
            }
        }
        return result;
    }

    internal static int ToMinutes(TimeOnly t) => t.Hour * 60 + t.Minute;

    private static HoldResult Fail(string message) => new() { Success = false, Message = message };

    private async Task<HoldResult> FailWithSuggestionsAsync(string message, YeuCauDatLich req, DateTime from, DateTime now, string userId)
    {
        var result = Fail(message);
        result.Suggestions = await GoiYAsync(req, from, now, userId);
        return result;
    }
}
