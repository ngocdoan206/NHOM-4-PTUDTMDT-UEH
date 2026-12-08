using System.Data;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Một giờ bắt đầu còn trống và danh sách groomer còn rảnh vào giờ đó
public record SlotOption(DateTime Start, DateTime End, List<int> GroomerIds);

// Một dịch vụ trong buổi đặt (nhiều dịch vụ = nhiều Appointment cùng một Order, nối tiếp nhau)
public record HoldLine(int ServiceId, decimal Price, int? PetId, string PetName, PetSpecies PetSpecies, decimal WeightKg, CoatLength Coat);

// Yêu cầu giữ chỗ. Order có thể chưa lưu (Id = 0): nó chỉ được lưu khi giữ chỗ thành công, nên thất bại không để lại đơn mồ côi.
public class HoldRequest
{
    public Order Order { get; set; }
    public int GroomerId { get; set; }       // 0 = "Bất kỳ", hệ thống tự gán
    public DateTime StartAt { get; set; }
    public List<HoldLine> Lines { get; set; } = new();
}

public class HoldResult
{
    public bool Success { get; set; }
    public string Message { get; set; }
    public int GroomerId { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public List<Appointment> Appointments { get; set; } = new();
    public List<SlotOption> Suggestions { get; set; } = new(); // Có khi giờ vừa chọn đã bị người khác giữ
}

public interface IBookingService
{
    // Groomer đang làm việc và làm được TẤT CẢ các dịch vụ đã chọn
    Task<List<Groomer>> GetEligibleGroomersAsync(IReadOnlyList<int> serviceIds);

    // Tổng thời lượng các dịch vụ (phút); null nếu có mã không phải dịch vụ đang bán
    Task<int?> GetTotalMinutesAsync(IReadOnlyList<int> serviceIds);

    // Các giờ bắt đầu còn trống trong một ngày; groomerId = 0 là gộp mọi groomer
    Task<List<SlotOption>> GetAvailableSlotsAsync(IReadOnlyList<int> serviceIds, int groomerId, DateOnly date, DateTime now);

    // Giữ chỗ 10 phút. Gọi lúc khách bấm Đặt hàng (F10)
    Task<HoldResult> HoldAsync(HoldRequest request, DateTime now);

    // Hủy các đơn quá hạn giữ chỗ mà chưa thanh toán, trả về số đơn đã hủy
    Task<int> ReleaseExpiredHoldsAsync(DateTime now);
}

public class BookingService(ApplicationDbContext db) : IBookingService
{
    public async Task<List<Groomer>> GetEligibleGroomersAsync(IReadOnlyList<int> serviceIds)
    {
        // Bảng groomer nhỏ nên lọc trong bộ nhớ cho dễ đọc
        var groomers = await db.Groomers
            .Include(g => g.Services).Include(g => g.Shifts).Include(g => g.DaysOff)
            .Where(g => g.IsActive)
            .OrderBy(g => g.Id)
            .AsNoTracking()
            .ToListAsync();
        return groomers
            .Where(g => serviceIds.All(id => g.Services.Any(s => s.ProductId == id)))
            .ToList();
    }

    public async Task<int?> GetTotalMinutesAsync(IReadOnlyList<int> serviceIds)
    {
        var durations = await LoadDurationsAsync(serviceIds);
        return durations?.Sum();
    }

    // Thời lượng từng dịch vụ theo đúng thứ tự mã truyền vào; null nếu thiếu dịch vụ
    private async Task<List<int>> LoadDurationsAsync(IReadOnlyList<int> serviceIds)
    {
        if (serviceIds.Count == 0) return null;
        var found = await db.Products
            .Where(p => serviceIds.Contains(p.Id) && p.Type == ItemType.DichVu && p.IsActive)
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.DurationMinutes ?? BookingRules.DefaultDurationMinutes);
        if (serviceIds.Any(id => !found.ContainsKey(id))) return null;
        return serviceIds.Select(id => found[id]).ToList();
    }

    public async Task<List<SlotOption>> GetAvailableSlotsAsync(IReadOnlyList<int> serviceIds, int groomerId, DateOnly date, DateTime now)
    {
        var total = await GetTotalMinutesAsync(serviceIds);
        if (total == null) return new List<SlotOption>();

        var groomers = await GetEligibleGroomersAsync(serviceIds);
        if (groomerId != 0) groomers = groomers.Where(g => g.Id == groomerId).ToList();
        if (groomers.Count == 0) return new List<SlotOption>();

        var earliest = now.AddMinutes(BookingRules.MinLeadMinutes);
        var ids = groomers.Select(g => g.Id).ToList();
        var busy = await LoadOccupyingAsync(ids, date.ToDateTime(TimeOnly.MinValue), date.AddDays(1).ToDateTime(TimeOnly.MinValue), now);

        var byStart = new SortedDictionary<DateTime, List<int>>();
        foreach (var g in groomers)
        {
            var mine = busy.Where(a => a.GroomerId == g.Id).ToList();
            foreach (var start in CandidateStarts(g, date, total.Value))
            {
                if (start < earliest) continue;                         // Đã qua hoặc sát giờ quá
                if (HasConflict(mine, start, start.AddMinutes(total.Value))) continue;
                if (!byStart.TryGetValue(start, out var list)) byStart[start] = list = new List<int>();
                list.Add(g.Id);
            }
        }
        return byStart.Select(kv => new SlotOption(kv.Key, kv.Key.AddMinutes(total.Value), kv.Value)).ToList();
    }

    public async Task<HoldResult> HoldAsync(HoldRequest request, DateTime now)
    {
        var serviceIds = request.Lines.Select(l => l.ServiceId).ToList();
        var durations = await LoadDurationsAsync(serviceIds);
        if (durations == null) return Fail("Dịch vụ đã chọn không còn được bán.");

        var total = durations.Sum();
        var start = request.StartAt;
        var end = start.AddMinutes(total);

        if (start < now.AddMinutes(BookingRules.MinLeadMinutes))
            return await FailWithSuggestionsAsync("Giờ đã chọn đã qua hoặc quá sát giờ hiện tại.", request, serviceIds, now);
        if (start.Date > now.Date.AddDays(BookingRules.MaxAdvanceDays))
            return Fail($"Chỉ nhận đặt trước tối đa {BookingRules.MaxAdvanceDays} ngày.");
        if ((int)start.TimeOfDay.TotalMinutes % BookingRules.StepMinutes != 0)
            return Fail("Giờ bắt đầu không hợp lệ.");

        var eligible = await GetEligibleGroomersAsync(serviceIds);
        var candidates = request.GroomerId == 0 ? eligible : eligible.Where(g => g.Id == request.GroomerId).ToList();
        if (candidates.Count == 0) return Fail("Groomer đã chọn không làm được các dịch vụ này.");

        // Với "Bất kỳ": ưu tiên groomer ít lịch nhất trong ngày để chia đều việc
        if (candidates.Count > 1)
        {
            var load = await LoadOccupyingAsync(candidates.Select(g => g.Id).ToList(), start.Date, start.Date.AddDays(1), now);
            candidates = candidates.OrderBy(g => load.Count(a => a.GroomerId == g.Id)).ThenBy(g => g.Id).ToList();
        }

        var anyWorking = false;
        foreach (var groomer in candidates)
        {
            // Không còn trong ca làm hoặc rơi vào giờ nghỉ thì bỏ qua groomer này, không cần khóa
            if (!CandidateStarts(groomer, DateOnly.FromDateTime(start), total).Contains(start)) continue;
            anyWorking = true;

            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            // Khóa dòng groomer: hai yêu cầu cùng groomer phải xếp hàng, người đến sau sẽ thấy lịch của người trước
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM Groomers WITH (UPDLOCK, ROWLOCK) WHERE Id = {groomer.Id}");

            var busy = await LoadOccupyingAsync(new List<int> { groomer.Id }, start.AddDays(-1), end.AddDays(1), now);
            if (HasConflict(busy, start, end))
            {
                await tx.RollbackAsync();
                continue;                                            // Thử groomer kế tiếp (chỉ có nhiều groomer khi chọn "Bất kỳ")
            }

            var order = request.Order;
            order.Status = OrderStatus.ChoThanhToan;
            order.HoldExpiresAt = now.AddMinutes(BookingRules.HoldMinutes);
            order.UpdatedAt = now;
            if (order.Id == 0) db.Orders.Add(order);

            var result = new HoldResult { Success = true, GroomerId = groomer.Id, ExpiresAt = order.HoldExpiresAt };
            var cursor = start;
            for (var i = 0; i < request.Lines.Count; i++)
            {
                var line = request.Lines[i];
                var appointment = new Appointment
                {
                    Order = order,
                    PetId = line.PetId,
                    PetName = line.PetName,
                    PetSpecies = line.PetSpecies,
                    WeightKg = line.WeightKg,
                    Coat = line.Coat,
                    ServiceId = line.ServiceId,
                    GroomerId = groomer.Id,
                    StartAt = cursor,
                    EndAt = cursor.AddMinutes(durations[i]),
                    Price = line.Price,
                    Status = OrderStatus.ChoThanhToan
                };
                cursor = appointment.EndAt;                          // Dịch vụ sau nối tiếp ngay dịch vụ trước
                db.Appointments.Add(appointment);
                result.Appointments.Add(appointment);
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return result;
        }

        return await FailWithSuggestionsAsync(
            anyWorking ? "Giờ này vừa có người khác giữ. Mời bạn chọn một giờ gần đó."
                       : "Groomer không làm việc vào giờ này. Mời bạn chọn một giờ gần đó.",
            request, serviceIds, now);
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

    // Hai lịch giao nhau, có chừa thời gian dọn dẹp ở hai đầu
    private static bool HasConflict(IEnumerable<Appointment> existing, DateTime start, DateTime end)
    {
        var buffer = TimeSpan.FromMinutes(BookingRules.BufferMinutes);
        return existing.Any(a => a.StartAt < end + buffer && a.EndAt + buffer > start);
    }

    // Các giờ bắt đầu hợp lệ của một groomer trong một ngày theo ca làm, giờ nghỉ trưa và ngày nghỉ riêng
    private static IEnumerable<DateTime> CandidateStarts(Groomer g, DateOnly date, int totalMinutes)
    {
        if (g.DaysOff.Any(d => d.Date == date)) yield break;

        foreach (var shift in g.Shifts.Where(s => s.DayOfWeek == date.DayOfWeek))
        {
            // Một ca có nghỉ trưa được tách thành hai đoạn liên tục
            var segments = new List<(int Begin, int Finish)>();
            var shiftStart = ToMinutes(shift.StartTime);
            var shiftEnd = ToMinutes(shift.EndTime);
            if (shift.BreakStart != null && shift.BreakEnd != null)
            {
                segments.Add((shiftStart, ToMinutes(shift.BreakStart.Value)));
                segments.Add((ToMinutes(shift.BreakEnd.Value), shiftEnd));
            }
            else segments.Add((shiftStart, shiftEnd));

            foreach (var segment in segments)
            {
                var first = (int)Math.Ceiling(segment.Begin / (double)BookingRules.StepMinutes) * BookingRules.StepMinutes;
                for (var m = first; m + totalMinutes <= segment.Finish; m += BookingRules.StepMinutes)
                    yield return date.ToDateTime(TimeOnly.MinValue).AddMinutes(m);
            }
        }
    }

    private static int ToMinutes(TimeOnly t) => t.Hour * 60 + t.Minute;

    private static HoldResult Fail(string message) => new() { Success = false, Message = message };

    // Thất bại kèm gợi ý các giờ gần nhất (cùng ngày trước, không có thì tìm trong 7 ngày tới)
    private async Task<HoldResult> FailWithSuggestionsAsync(string message, HoldRequest request, List<int> serviceIds, DateTime now)
    {
        var result = Fail(message);
        var day = DateOnly.FromDateTime(request.StartAt);
        for (var i = 0; i < 7 && result.Suggestions.Count == 0; i++)
        {
            var slots = await GetAvailableSlotsAsync(serviceIds, request.GroomerId, day.AddDays(i), now);
            result.Suggestions = slots
                .OrderBy(s => Math.Abs((s.Start - request.StartAt).Ticks))
                .Take(BookingRules.MaxSuggestions)
                .OrderBy(s => s.Start)
                .ToList();
        }
        return result;
    }
}
