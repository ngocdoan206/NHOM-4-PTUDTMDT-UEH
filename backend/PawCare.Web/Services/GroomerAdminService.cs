using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

public interface IGroomerAdminService
{
    Task<List<AdminGroomerListItemDto>> GetAllGroomersAsync();
    Task<AdminGroomerFormViewModel> GetCreateFormAsync();
    Task<AdminGroomerFormViewModel> GetEditFormAsync(int id);
    Task PopulateServicesAsync(AdminGroomerFormViewModel vm);
    Task<(bool Success, string ErrorField, string Message, int GroomerId)> SaveGroomerAsync(AdminGroomerFormViewModel vm);
    Task<(bool Success, string Message)> ToggleActiveAsync(int id);

    Task<GroomerSchedulePageViewModel> GetSchedulePageAsync(int groomerId);
    Task<(bool Success, string Message)> SaveWeeklyShiftAsync(GroomerShiftInputDto input);
    Task<(bool Success, string Message)> DeleteWeeklyShiftAsync(int groomerId, DayOfWeek dayOfWeek);
    Task<(bool Success, string Message)> AddDayOffAsync(GroomerDayOffInputDto input);
    Task<(bool Success, string Message)> RemoveDayOffAsync(int groomerId, int dayOffId);

    // PhÆ°Æ¡ng thá»©c tĂ­ch há»£p F08 (/Booking): láº¥y Groomer phĂ¹ há»£p dá»‹ch vá»¥ & danh sĂ¡ch giá» trá»‘ng bÆ°á»›c 15 phĂºt
    Task<List<GroomerAvailabilityDto>> GetAvailableGroomersForBookingAsync(int serviceId, DateOnly date);
    Task<(bool IsValid, string Reason)> ValidateSlotForBookingAsync(int groomerId, int serviceId, DateTime scheduledAt, int durationMinutes);
}

public class GroomerAdminService(ApplicationDbContext db) : IGroomerAdminService
{
    private static readonly TimeOnly EarliestAllowed = new(6, 0);
    private static readonly TimeOnly LatestAllowed = new(22, 0);

    // Thá»© tá»± hiá»ƒn thá»‹ 7 ngĂ y trong tuáº§n báº¯t Ä‘áº§u tá»« Thá»© Hai -> Chá»§ Nháº­t
    private static readonly DayOfWeek[] OrderedDays =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
        DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public static string GetVietnameseDayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Thá»© Hai",
        DayOfWeek.Tuesday => "Thá»© Ba",
        DayOfWeek.Wednesday => "Thá»© TÆ°",
        DayOfWeek.Thursday => "Thá»© NÄƒm",
        DayOfWeek.Friday => "Thá»© SĂ¡u",
        DayOfWeek.Saturday => "Thá»© Báº£y",
        DayOfWeek.Sunday => "Chá»§ Nháº­t",
        _ => day.ToString()
    };

    public async Task<List<AdminGroomerListItemDto>> GetAllGroomersAsync()
    {
        var now = DateTime.Now;
        var groomers = await db.Groomers
            .AsNoTracking()
            .Include(g => g.Services)
                .ThenInclude(gs => gs.Product)
            .Include(g => g.Shifts)
            .OrderByDescending(g => g.IsActive)
            .ThenBy(g => g.Id)
            .ToListAsync();

        var upcomingCounts = await db.Appointments
            .AsNoTracking()
            .Where(a => a.StartAt >= now &&
                        a.Status != OrderStatus.DaHuy &&
                        a.Status != OrderStatus.HoanTat)
            .GroupBy(a => a.GroomerId)
            .Select(g => new { GroomerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GroomerId, x => x.Count);

        return groomers.Select(g => new AdminGroomerListItemDto
        {
            Id = g.Id,
            FullName = g.Name,
            Bio = g.Bio,
            AvatarUrl = g.PhotoUrl,
            IsActive = g.IsActive,
            ServiceNames = g.Services
                .Where(gs => gs.Product != null)
                .Select(gs => gs.Product.Name)
                .OrderBy(n => n)
                .ToList(),
            WorkingDaysCount = g.Shifts.Count,
            UpcomingAppointmentsCount = upcomingCounts.GetValueOrDefault(g.Id, 0)
        }).ToList();
    }

    public async Task<AdminGroomerFormViewModel> GetCreateFormAsync()
    {
        var vm = new AdminGroomerFormViewModel { IsActive = true };
        await PopulateServicesAsync(vm);
        return vm;
    }

    public async Task<AdminGroomerFormViewModel> GetEditFormAsync(int id)
    {
        var groomer = await db.Groomers
            .AsNoTracking()
            .Include(g => g.Services)
            .FirstOrDefaultAsync(g => g.Id == id);

        if (groomer == null) return null;

        var vm = new AdminGroomerFormViewModel
        {
            Id = groomer.Id,
            FullName = groomer.Name,
            Bio = groomer.Bio,
            AvatarUrl = groomer.PhotoUrl,
            IsActive = groomer.IsActive,
            SelectedServiceIds = groomer.Services.Select(gs => gs.ProductId).ToList()
        };

        await PopulateServicesAsync(vm);
        return vm;
    }

    public async Task PopulateServicesAsync(AdminGroomerFormViewModel vm)
    {
        var services = await db.Products
            .AsNoTracking()
            .Where(p => p.Type == ItemType.DichVu && p.IsActive)
            .OrderBy(p => p.Id)
            .ToListAsync();

        var selectedSet = vm.SelectedServiceIds?.ToHashSet() ?? new HashSet<int>();
        vm.AvailableServices = services.Select(s => new ServiceCheckboxDto
        {
            Id = s.Id,
            Sku = s.Sku,
            Name = s.Name,
            DurationMinutes = s.DurationMinutes ?? 60,
            IsSelected = selectedSet.Contains(s.Id)
        }).ToList();
    }

    public async Task<(bool Success, string ErrorField, string Message, int GroomerId)> SaveGroomerAsync(AdminGroomerFormViewModel vm)
    {
        var cleanName = (vm.FullName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleanName))
            return (false, nameof(vm.FullName), "Vui lĂ²ng nháº­p há» tĂªn Groomer.", 0);

        var newServiceIds = (vm.SelectedServiceIds ?? new List<int>()).Distinct().ToList();

        // Kiá»ƒm tra cĂ¡c serviceId cĂ³ há»£p lá»‡ vĂ  thuá»™c loáº¡i Dá»‹ch vá»¥ khĂ´ng
        var validServiceIds = await db.Products
            .Where(p => p.Type == ItemType.DichVu && newServiceIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            Groomer entity;
            if (vm.IsEdit)
            {
                entity = await db.Groomers
                    .Include(g => g.Services)
                    .FirstOrDefaultAsync(g => g.Id == vm.Id);

                if (entity == null)
                    return (false, string.Empty, "KhĂ´ng tĂ¬m tháº¥y Groomer cáº§n chá»‰nh sá»­a.", 0);

                var now = DateTime.Now;
                var upcomingAppointments = await db.Appointments
                    .Include(a => a.Service)
                    .Where(a => a.GroomerId == entity.Id &&
                                a.StartAt >= now &&
                                a.Status != OrderStatus.DaHuy &&
                                a.Status != OrderStatus.HoanTat)
                    .ToListAsync();

                // TrÆ°á»ng há»£p 5 (Chá»‘ng máº¥t lá»‹ch): NgÆ°ng lĂ m viá»‡c khi váº«n cĂ²n lá»‹ch háº¹n sáº¯p tá»›i
                if (entity.IsActive && !vm.IsActive && upcomingAppointments.Any())
                {
                    var firstAppt = upcomingAppointments.OrderBy(a => a.StartAt).First();
                    return (false, nameof(vm.IsActive),
                        $"KhĂ´ng thá»ƒ chuyá»ƒn sang tráº¡ng thĂ¡i ngÆ°ng lĂ m viá»‡c vĂ¬ Groomer cĂ²n {upcomingAppointments.Count} lá»‹ch háº¹n sáº¯p tá»›i (gáº§n nháº¥t lĂºc {firstAppt.StartAt:HH:mm dd/MM/yyyy}).",
                        entity.Id);
                }

                // TrÆ°á»ng há»£p 4 (Chá»‘ng máº¥t lá»‹ch): Bá» dá»‹ch vá»¥ Ä‘ang cĂ³ lá»‹ch háº¹n sáº¯p tá»›i
                var currentServiceIds = entity.Services.Select(gs => gs.ProductId).ToHashSet();
                var removedServiceIds = currentServiceIds.Except(validServiceIds).ToHashSet();
                if (removedServiceIds.Any())
                {
                    var conflictingAppt = upcomingAppointments
                        .OrderBy(a => a.StartAt)
                        .FirstOrDefault(a => removedServiceIds.Contains(a.ServiceId));

                    if (conflictingAppt != null)
                    {
                        return (false, nameof(vm.SelectedServiceIds),
                            $"KhĂ´ng thá»ƒ bá» dá»‹ch vá»¥ \"{conflictingAppt.Service?.Name}\" vĂ¬ Groomer Ä‘Ă£ cĂ³ lá»‹ch háº¹n sáº¯p tá»›i vĂ o lĂºc {conflictingAppt.StartAt:HH:mm dd/MM/yyyy}.",
                            entity.Id);
                    }
                }

                // Cáº­p nháº­t danh sĂ¡ch dá»‹ch vá»¥ Ä‘Æ°á»£c phĂ¢n cĂ´ng
                var toRemove = entity.Services.Where(gs => removedServiceIds.Contains(gs.ProductId)).ToList();
                db.GroomerServices.RemoveRange(toRemove);

                var toAdd = validServiceIds.Except(currentServiceIds)
                    .Select(sid => new GroomerService { GroomerId = entity.Id, ProductId = sid });
                await db.GroomerServices.AddRangeAsync(toAdd);
            }
            else
            {
                entity = new Groomer();
                db.Groomers.Add(entity);
            }

            entity.Name = cleanName;
            entity.Bio = string.IsNullOrWhiteSpace(vm.Bio) ? null : vm.Bio.Trim();
            entity.IsActive = vm.IsActive;

            await db.SaveChangesAsync();

            if (!vm.IsEdit && validServiceIds.Any())
            {
                var initialServices = validServiceIds
                    .Select(sid => new GroomerService { GroomerId = entity.Id, ProductId = sid });
                await db.GroomerServices.AddRangeAsync(initialServices);
                await db.SaveChangesAsync();
            }

            await tx.CommitAsync();
            var msg = vm.IsEdit
                ? $"ÄĂ£ cáº­p nháº­t thĂ´ng tin Groomer \"{entity.Name}\"."
                : $"ÄĂ£ thĂªm má»›i Groomer \"{entity.Name}\".";
            return (true, string.Empty, msg, entity.Id);
        }
        catch
        {
            await tx.RollbackAsync();
            return (false, string.Empty, "ÄĂ£ xáº£y ra lá»—i khi lÆ°u thĂ´ng tin Groomer. Vui lĂ²ng thá»­ láº¡i.", 0);
        }
    }

    public async Task<(bool Success, string Message)> ToggleActiveAsync(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var groomer = await db.Groomers.FirstOrDefaultAsync(g => g.Id == id);
        if (groomer == null)
            return (false, "KhĂ´ng tĂ¬m tháº¥y Groomer.");

        if (groomer.IsActive)
        {
            var now = DateTime.Now;
            var upcomingCount = await db.Appointments.CountAsync(a =>
                a.GroomerId == id &&
                a.StartAt >= now &&
                a.Status != OrderStatus.DaHuy &&
                a.Status != OrderStatus.HoanTat);

            if (upcomingCount > 0)
            {
                return (false, $"KhĂ´ng thá»ƒ ngÆ°ng hoáº¡t Ä‘á»™ng Groomer \"{groomer.Name}\" vĂ¬ cĂ²n {upcomingCount} lá»‹ch háº¹n sáº¯p tá»›i chÆ°a hoĂ n thĂ nh.");
            }
        }

        groomer.IsActive = !groomer.IsActive;
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var stateText = groomer.IsActive ? "Äang lĂ m viá»‡c" : "NgÆ°ng lĂ m viá»‡c";
        return (true, $"ÄĂ£ chuyá»ƒn tráº¡ng thĂ¡i cá»§a \"{groomer.Name}\" sang {stateText}.");
    }

    public async Task<GroomerSchedulePageViewModel> GetSchedulePageAsync(int groomerId)
    {
        var groomer = await db.Groomers
            .AsNoTracking()
            .Include(g => g.Services).ThenInclude(gs => gs.Product)
            .Include(g => g.Shifts)
            .Include(g => g.DaysOff)
            .FirstOrDefaultAsync(g => g.Id == groomerId);

        if (groomer == null) return null;

        var scheduleMap = groomer.Shifts.ToDictionary(s => s.DayOfWeek);
        var weeklyShifts = OrderedDays.Select(d =>
        {
            scheduleMap.TryGetValue(d, out var s);
            return new WeeklyShiftDisplayDto
            {
                DayOfWeek = d,
                DayLabel = GetVietnameseDayName(d),
                ScheduleId = s?.Id,
                StartTime = s?.StartTime,
                EndTime = s?.EndTime,
                BreakStart = s?.BreakStart,
                BreakEnd = s?.BreakEnd
            };
        }).ToList();

        var today = DateOnly.FromDateTime(DateTime.Today);
        var dayOffs = groomer.DaysOff
            .Where(o => o.Date >= today.AddDays(-7))
            .OrderBy(o => o.Date)
            .Select(o => new DayOffDisplayDto
            {
                Id = o.Id,
                OffDate = o.Date,
                Reason = o.Reason
            }).ToList();

        var now = DateTime.Now;
        var upcomingAppointments = await db.Appointments
            .AsNoTracking()
            .Include(a => a.Service)
            .Where(a => a.GroomerId == groomerId &&
                        a.StartAt >= now &&
                        a.Status != OrderStatus.DaHuy &&
                        a.Status != OrderStatus.HoanTat)
            .OrderBy(a => a.StartAt)
            .Take(20)
            .Select(a => new UpcomingAppointmentSummaryDto
            {
                Id = a.Id,
                ServiceName = a.Service != null ? a.Service.Name : "Dá»‹ch vá»¥",
                ScheduledAt = a.StartAt,
                DurationMinutes = (int)(a.EndAt - a.StartAt).TotalMinutes,
                StatusLabel = a.Status == OrderStatus.DaXacNhan ? "ÄĂ£ xĂ¡c nháº­n" : "Chá» xĂ¡c nháº­n"
            }).ToListAsync();

        return new GroomerSchedulePageViewModel
        {
            GroomerId = groomer.Id,
            FullName = groomer.Name,
            IsActive = groomer.IsActive,
            AssignedServices = groomer.Services
                .Where(gs => gs.Product != null)
                .Select(gs => gs.Product.Name)
                .OrderBy(n => n)
                .ToList(),
            WeeklyShifts = weeklyShifts,
            DayOffs = dayOffs,
            UpcomingAppointments = upcomingAppointments,
            ShiftInput = new GroomerShiftInputDto { GroomerId = groomer.Id },
            DayOffInput = new GroomerDayOffInputDto { GroomerId = groomer.Id }
        };
    }

    // 5. Thiáº¿t láº­p / Chá»‰nh sá»­a ca lĂ m viá»‡c háº±ng tuáº§n + Kiá»ƒm tra chá»‘ng máº¥t lá»‹ch
    public async Task<(bool Success, string Message)> SaveWeeklyShiftAsync(GroomerShiftInputDto input)
    {
        if (!IsMultipleOf15Minutes(input.StartTime) || !IsMultipleOf15Minutes(input.EndTime))
            return (false, "Giá» báº¯t Ä‘áº§u vĂ  giá» káº¿t thĂºc ca pháº£i lĂ  bá»™i sá»‘ cá»§a 15 phĂºt (VD: 08:00, 08:15, 08:30).");

        if (input.StartTime < EarliestAllowed || input.EndTime > LatestAllowed)
            return (false, "Ca lĂ m viá»‡c pháº£i náº±m trong khung giá» hoáº¡t Ä‘á»™ng tá»« 06:00 Ä‘áº¿n 22:00.");

        if (input.EndTime <= input.StartTime)
            return (false, "Giá» káº¿t thĂºc ca pháº£i lá»›n hÆ¡n giá» báº¯t Ä‘áº§u.");

        var durationMinutes = (input.EndTime.ToTimeSpan() - input.StartTime.ToTimeSpan()).TotalMinutes;
        if (durationMinutes < 60)
            return (false, "Thá»i lÆ°á»£ng má»™t ca lĂ m viá»‡c pháº£i tá»‘i thiá»ƒu 60 phĂºt (1 tiáº¿ng).");

        bool hasBreakStart = input.BreakStart.HasValue;
        bool hasBreakEnd = input.BreakEnd.HasValue;
        if (hasBreakStart != hasBreakEnd)
            return (false, "Vui lĂ²ng nháº­p Ä‘áº§y Ä‘á»§ cáº£ giá» báº¯t Ä‘áº§u nghá»‰ vĂ  giá» káº¿t thĂºc nghá»‰ (hoáº·c Ä‘á»ƒ trá»‘ng cáº£ hai).");

        if (hasBreakStart && hasBreakEnd)
        {
            var bStart = input.BreakStart.Value;
            var bEnd = input.BreakEnd.Value;
            if (!IsMultipleOf15Minutes(bStart) || !IsMultipleOf15Minutes(bEnd))
                return (false, "Giá» nghá»‰ trÆ°a pháº£i lĂ  bá»™i sá»‘ cá»§a 15 phĂºt.");

            if (bEnd <= bStart)
                return (false, "Giá» káº¿t thĂºc nghá»‰ pháº£i lá»›n hÆ¡n giá» báº¯t Ä‘áº§u nghá»‰.");

            if (bStart <= input.StartTime || bEnd >= input.EndTime)
                return (false, "Giá» nghá»‰ trÆ°a pháº£i náº±m hoĂ n toĂ n bĂªn trong ca lĂ m viá»‡c.");
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var groomerExists = await db.Groomers.AnyAsync(g => g.Id == input.GroomerId);
            if (!groomerExists)
                return (false, "KhĂ´ng tĂ¬m tháº¥y Groomer.");

            var now = DateTime.Now;
            var upcomingOnDay = await db.Appointments
                .Where(a => a.GroomerId == input.GroomerId &&
                            a.StartAt >= now &&
                            a.Status != OrderStatus.DaHuy &&
                            a.Status != OrderStatus.HoanTat)
                .ToListAsync();

            foreach (var appt in upcomingOnDay.Where(a => a.StartAt.DayOfWeek == input.DayOfWeek))
            {
                var apptStart = TimeOnly.FromDateTime(appt.StartAt);
                var apptEnd = TimeOnly.FromDateTime(appt.EndAt);

                if (apptStart < input.StartTime || apptEnd > input.EndTime)
                {
                    return (false,
                        $"KhĂ´ng thá»ƒ lÆ°u ca má»›i vĂ¬ Groomer Ä‘Ă£ cĂ³ lá»‹ch háº¹n #{appt.Id} vĂ o {appt.StartAt:dd/MM/yyyy} ({apptStart:HH:mm}â€“{apptEnd:HH:mm}) náº±m ngoĂ i khung giá» {input.StartTime:HH:mm}â€“{input.EndTime:HH:mm}.");
                }

                if (hasBreakStart && hasBreakEnd)
                {
                    var bStart = input.BreakStart.Value;
                    var bEnd = input.BreakEnd.Value;
                    bool overlapsBreak = apptStart < bEnd && apptEnd > bStart;
                    if (overlapsBreak)
                    {
                        return (false,
                            $"KhĂ´ng thá»ƒ lÆ°u giá» nghá»‰ {bStart:HH:mm}â€“{bEnd:HH:mm} vĂ¬ trĂ¹ng vá»›i lá»‹ch háº¹n #{appt.Id} vĂ o {appt.StartAt:dd/MM/yyyy} ({apptStart:HH:mm}â€“{apptEnd:HH:mm}).");
                    }
                }
            }

            var existingShift = await db.WorkShifts
                .FirstOrDefaultAsync(s => s.GroomerId == input.GroomerId && s.DayOfWeek == input.DayOfWeek);

            if (existingShift == null)
            {
                existingShift = new WorkShift
                {
                    GroomerId = input.GroomerId,
                    DayOfWeek = input.DayOfWeek
                };
                db.WorkShifts.Add(existingShift);
            }

            existingShift.StartTime = input.StartTime;
            existingShift.EndTime = input.EndTime;
            existingShift.BreakStart = input.BreakStart;
            existingShift.BreakEnd = input.BreakEnd;

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"ÄĂ£ lÆ°u ca lĂ m viá»‡c {GetVietnameseDayName(input.DayOfWeek)} ({input.StartTime:HH:mm}â€“{input.EndTime:HH:mm}).");
        }
        catch
        {
            await tx.RollbackAsync();
            return (false, "Lá»—i há»‡ thá»‘ng khi lÆ°u ca lĂ m viá»‡c. Vui lĂ²ng thá»­ láº¡i.");
        }
    }

    public async Task<(bool Success, string Message)> DeleteWeeklyShiftAsync(int groomerId, DayOfWeek dayOfWeek)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var shift = await db.WorkShifts
            .FirstOrDefaultAsync(s => s.GroomerId == groomerId && s.DayOfWeek == dayOfWeek);

        if (shift == null)
            return (false, "NgĂ y nĂ y chÆ°a cĂ³ ca lĂ m viá»‡c Ä‘á»ƒ xĂ³a.");

        var now = DateTime.Now;
        var upcoming = await db.Appointments
            .Where(a => a.GroomerId == groomerId &&
                        a.StartAt >= now &&
                        a.Status != OrderStatus.DaHuy &&
                        a.Status != OrderStatus.HoanTat)
            .ToListAsync();

        var conflict = upcoming.FirstOrDefault(a => a.StartAt.DayOfWeek == dayOfWeek);
        if (conflict != null)
        {
            return (false,
                $"KhĂ´ng thá»ƒ bá» ca {GetVietnameseDayName(dayOfWeek)} vĂ¬ Groomer Ä‘ang cĂ³ lá»‹ch háº¹n #{conflict.Id} vĂ o lĂºc {conflict.StartAt:HH:mm dd/MM/yyyy}.");
        }

        db.WorkShifts.Remove(shift);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return (true, $"ÄĂ£ xĂ³a ca lĂ m viá»‡c ngĂ y {GetVietnameseDayName(dayOfWeek)}.");
    }

    public async Task<(bool Success, string Message)> AddDayOffAsync(GroomerDayOffInputDto input)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (input.OffDate < today)
            return (false, "KhĂ´ng thá»ƒ Ä‘Äƒng kĂ½ ngĂ y nghá»‰ trong quĂ¡ khá»©.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var exists = await db.GroomerDaysOff
                .AnyAsync(o => o.GroomerId == input.GroomerId && o.Date == input.OffDate);
            if (exists)
                return (false, $"NgĂ y {input.OffDate:dd/MM/yyyy} Ä‘Ă£ cĂ³ trong danh sĂ¡ch ngĂ y nghá»‰ cá»§a Groomer.");

            var dayStart = input.OffDate.ToDateTime(TimeOnly.MinValue);
            var dayEnd = input.OffDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var bookedAppt = await db.Appointments
                .Where(a => a.GroomerId == input.GroomerId &&
                            a.StartAt >= dayStart &&
                            a.StartAt < dayEnd &&
                            a.Status != OrderStatus.DaHuy &&
                            a.Status != OrderStatus.HoanTat)
                .OrderBy(a => a.StartAt)
                .FirstOrDefaultAsync();

            if (bookedAppt != null)
            {
                return (false,
                    $"KhĂ´ng thá»ƒ thiáº¿t láº­p nghá»‰ ngĂ y {input.OffDate:dd/MM/yyyy} vĂ¬ Groomer Ä‘Ă£ cĂ³ lá»‹ch háº¹n #{bookedAppt.Id} lĂºc {bookedAppt.StartAt:HH:mm}.");
            }

            db.GroomerDaysOff.Add(new GroomerDayOff
            {
                GroomerId = input.GroomerId,
                Date = input.OffDate,
                Reason = string.IsNullOrWhiteSpace(input.Reason) ? null : input.Reason.Trim()
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"ÄĂ£ thĂªm ngĂ y nghá»‰ {input.OffDate:dd/MM/yyyy}.");
        }
        catch
        {
            await tx.RollbackAsync();
            return (false, "KhĂ´ng thá»ƒ lÆ°u ngĂ y nghá»‰. Vui lĂ²ng thá»­ láº¡i.");
        }
    }

    public async Task<(bool Success, string Message)> RemoveDayOffAsync(int groomerId, int dayOffId)
    {
        var dayOff = await db.GroomerDaysOff
            .FirstOrDefaultAsync(o => o.Id == dayOffId && o.GroomerId == groomerId);

        if (dayOff == null)
            return (false, "KhĂ´ng tĂ¬m tháº¥y ngĂ y nghá»‰ cáº§n xĂ³a.");

        var dateLabel = dayOff.Date.ToString("dd/MM/yyyy");
        db.GroomerDaysOff.Remove(dayOff);
        await db.SaveChangesAsync();

        return (true, $"ÄĂ£ há»§y ngĂ y nghá»‰ {dateLabel}. Lá»‹ch lĂ m viá»‡c háº±ng tuáº§n Ä‘Æ°á»£c Ă¡p dá»¥ng trá»Ÿ láº¡i.");
    }

    // 8. TĂCH Há»¢P F08 (/Booking): Láº¥y danh sĂ¡ch Groomer Ä‘ang lĂ m viá»‡c + khung giá» trá»‘ng bÆ°á»›c 15 phĂºt
    public async Task<List<GroomerAvailabilityDto>> GetAvailableGroomersForBookingAsync(int serviceId, DateOnly date)
    {
        var service = await db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == serviceId && p.Type == ItemType.DichVu && p.IsActive);

        if (service == null)
            return new List<GroomerAvailabilityDto>();

        var duration = service.DurationMinutes ?? 60;
        var dayOfWeek = date.DayOfWeek;
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var now = DateTime.Now;

        var groomers = await db.Groomers
            .AsNoTracking()
            .Where(g => g.IsActive && g.Services.Any(gs => gs.ProductId == serviceId))
            .Include(g => g.Shifts.Where(s => s.DayOfWeek == dayOfWeek))
            .Include(g => g.DaysOff.Where(o => o.Date == date))
            .OrderBy(g => g.Id)
            .ToListAsync();

        var appointmentsOnDate = await db.Appointments
            .AsNoTracking()
            .Where(a => a.StartAt >= dayStart &&
                        a.StartAt < dayEnd &&
                        a.Status != OrderStatus.DaHuy)
            .ToListAsync();

        var results = new List<GroomerAvailabilityDto>();

        foreach (var g in groomers)
        {
            var dto = new GroomerAvailabilityDto
            {
                GroomerId = g.Id,
                FullName = g.Name,
                Bio = g.Bio,
                AvatarUrl = g.PhotoUrl,
                Date = date
            };

            if (g.DaysOff.Any())
            {
                dto.IsWorkingDay = false;
                dto.UnavailableReason = "Groomer nghá»‰ phĂ©p trong ngĂ y nĂ y";
                results.Add(dto);
                continue;
            }

            var shift = g.Shifts.FirstOrDefault();
            if (shift == null)
            {
                dto.IsWorkingDay = false;
                dto.UnavailableReason = "Groomer khĂ´ng cĂ³ ca lĂ m viá»‡c vĂ o ngĂ y nĂ y";
                results.Add(dto);
                continue;
            }

            dto.IsWorkingDay = true;
            dto.ShiftStart = shift.StartTime;
            dto.ShiftEnd = shift.EndTime;
            dto.BreakStart = shift.BreakStart;
            dto.BreakEnd = shift.BreakEnd;

            var gAppointments = appointmentsOnDate
                .Where(a => a.GroomerId == g.Id)
                .Select(a => (
                    Start: TimeOnly.FromDateTime(a.StartAt),
                    End: TimeOnly.FromDateTime(a.EndAt)
                ))
                .ToList();

            var cursor = shift.StartTime;
            while (cursor.AddMinutes(duration) <= shift.EndTime)
            {
                var slotStart = cursor;
                var slotEnd = cursor.AddMinutes(duration);
                var slotStartDt = date.ToDateTime(slotStart);

                bool isPast = slotStartDt <= now;
                bool overlapsBreak = shift.BreakStart.HasValue && shift.BreakEnd.HasValue &&
                                     slotStart < shift.BreakEnd.Value && slotEnd > shift.BreakStart.Value;
                bool overlapsAppt = gAppointments.Any(a => slotStart < a.End && slotEnd > a.Start);

                if (!isPast && !overlapsBreak && !overlapsAppt)
                {
                    dto.AvailableSlots.Add(slotStart);
                }

                cursor = cursor.AddMinutes(15);
            }

            if (!dto.AvailableSlots.Any())
            {
                dto.UnavailableReason = "ÄĂ£ kĂ­n lá»‹ch trong ngĂ y nĂ y";
            }

            results.Add(dto);
        }

        return results;
    }

    public async Task<(bool IsValid, string Reason)> ValidateSlotForBookingAsync(int groomerId, int serviceId, DateTime scheduledAt, int durationMinutes)
    {
        if (scheduledAt <= DateTime.Now)
            return (false, "KhĂ´ng thá»ƒ Ä‘áº·t lá»‹ch cho thá»i Ä‘iá»ƒm trong quĂ¡ khá»©.");

        var groomer = await db.Groomers
            .AsNoTracking()
            .Include(g => g.Services)
            .Include(g => g.Shifts)
            .Include(g => g.DaysOff)
            .FirstOrDefaultAsync(g => g.Id == groomerId);

        if (groomer == null || !groomer.IsActive)
            return (false, "Groomer khĂ´ng tá»“n táº¡i hoáº·c Ä‘Ă£ ngÆ°ng lĂ m viá»‡c.");

        if (!groomer.Services.Any(gs => gs.ProductId == serviceId))
            return (false, "Groomer khĂ´ng phá»¥ trĂ¡ch dá»‹ch vá»¥ nĂ y.");

        var date = DateOnly.FromDateTime(scheduledAt);
        if (groomer.DaysOff.Any(o => o.Date == date))
            return (false, "Groomer nghá»‰ phĂ©p vĂ o ngĂ y báº¡n chá»n.");

        var shift = groomer.Shifts.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
        if (shift == null)
            return (false, "Groomer khĂ´ng cĂ³ ca lĂ m viá»‡c vĂ o thá»© nĂ y.");

        var slotStart = TimeOnly.FromDateTime(scheduledAt);
        var slotEnd = slotStart.AddMinutes(durationMinutes);

        if (slotStart < shift.StartTime || slotEnd > shift.EndTime)
            return (false, $"Khung giá» Ä‘áº·t náº±m ngoĂ i ca lĂ m viá»‡c cá»§a Groomer ({shift.StartTime:HH:mm}â€“{shift.EndTime:HH:mm}).");

        if (shift.BreakStart.HasValue && shift.BreakEnd.HasValue &&
            slotStart < shift.BreakEnd.Value && slotEnd > shift.BreakStart.Value)
        {
            return (false, $"Khung giá» Ä‘áº·t trĂ¹ng vá»›i giá» nghá»‰ trÆ°a cá»§a Groomer ({shift.BreakStart:HH:mm}â€“{shift.BreakEnd:HH:mm}).");
        }

        var endAt = scheduledAt.AddMinutes(durationMinutes);
        var hasConflict = await db.Appointments
            .AsNoTracking()
            .AnyAsync(a => a.GroomerId == groomerId &&
                           a.Status != OrderStatus.DaHuy &&
                           scheduledAt < a.EndAt &&
                           endAt > a.StartAt);

        if (hasConflict)
            return (false, "Khung giá» nĂ y vá»«a cĂ³ khĂ¡ch khĂ¡c Ä‘áº·t. Vui lĂ²ng chá»n giá» khĂ¡c.");

        return (true, string.Empty);
    }

    private static bool IsMultipleOf15Minutes(TimeOnly time) => time.Minute % 15 == 0;
}

