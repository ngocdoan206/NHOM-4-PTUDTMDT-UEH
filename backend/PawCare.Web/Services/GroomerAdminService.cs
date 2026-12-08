using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

public interface IGroomerAdminService
{
    // Nghiệp vụ quản trị F14
    Task<AdminGroomerListViewModel> GetListAsync(string keyword, string status);
    Task<AdminGroomerFormViewModel> BuildFormAsync(int? id);
    Task<(bool Success, string ErrorField, string Message)> SaveGroomerAsync(AdminGroomerFormViewModel model);
    Task<(bool Success, string Message)> ToggleActiveAsync(int id);
    Task<AdminGroomerScheduleViewModel> GetScheduleAsync(int groomerId);
    Task<(bool Success, string Message)> SaveWeeklyShiftsAsync(int groomerId, List<WorkShiftDayInput> shifts);
    Task<(bool Success, string Message)> AddDayOffAsync(int groomerId, DateOnly date, string reason);
    Task<(bool Success, string Message)> RemoveDayOffAsync(int groomerId, int dayOffId);

    // Hàm sẵn sàng cho F08 (Đặt lịch) gọi để kiểm tra ca làm, giờ nghỉ, ngày nghỉ và khung giờ trống
    Task<(bool IsValid, string Reason)> ValidateSlotForBookingAsync(
        int groomerId,
        IEnumerable<int> serviceIds,
        DateTime startAt,
        DateTime endAt,
        int cleanupBufferMinutes = 5,
        int? ignoreOrderId = null);

    Task<List<TimeOnly>> GetAvailableStartTimesAsync(
        int groomerId,
        DateOnly date,
        int totalServiceMinutes,
        int stepMinutes = 15,
        int cleanupBufferMinutes = 5,
        int minAdvanceMinutes = 60);
}

public class GroomerAdminService(ApplicationDbContext db, IWebHostEnvironment env) : IGroomerAdminService
{
    private static readonly TimeOnly EarliestShiftStart = new(6, 0);
    private static readonly TimeOnly LatestShiftEnd = new(22, 0);
    private const long MaxPhotoBytes = 2 * 1024 * 1024;

    private static readonly DayOfWeek[] OrderedWeekDays =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    public async Task<AdminGroomerListViewModel> GetListAsync(string keyword, string status)
    {
        var now = PawCare.Web.Services.BookingRules.Now();
        var groomers = await db.Groomers
            .Include(g => g.Services).ThenInclude(gs => gs.Product)
            .Include(g => g.Shifts)
            .AsNoTracking()
            .ToListAsync();

        var activeAppts = await GetActiveAppointmentsQuery(now)
            .Where(a => a.EndAt > now)
            .GroupBy(a => a.GroomerId)
            .Select(g => new { GroomerId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GroomerId, x => x.Count);

        var query = groomers.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim();
            query = query.Where(g =>
                g.Name.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(g.Title) && g.Title.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(g.Specialties) && g.Specialties.Contains(kw, StringComparison.OrdinalIgnoreCase)));
        }

        status = string.IsNullOrWhiteSpace(status) ? "all" : status.Trim().ToLowerInvariant();
        query = status switch
        {
            "active" => query.Where(g => g.IsActive),
            "inactive" => query.Where(g => !g.IsActive),
            _ => query
        };

        var rows = query
            .OrderByDescending(g => g.IsActive)
            .ThenBy(g => g.Name)
            .Select(g =>
            {
                var orderedShifts = OrderedWeekDays
                    .Select(d => g.Shifts.FirstOrDefault(s => s.DayOfWeek == d))
                    .Where(s => s != null)
                    .Select(s => $"{GetShortDayLabel(s!.DayOfWeek)} ({s.StartTime:HH\\:mm}-{s.EndTime:HH\\:mm})")
                    .ToList();

                return new AdminGroomerRowViewModel
                {
                    Id = g.Id,
                    Name = g.Name,
                    Title = g.Title,
                    ExperienceYears = g.ExperienceYears,
                    PhotoUrl = g.PhotoUrl,
                    Specialties = g.Specialties,
                    IsActive = g.IsActive,
                    ServiceNames = g.Services
                        .Where(s => s.Product != null)
                        .Select(s => s.Product.Name)
                        .OrderBy(n => n)
                        .ToList(),
                    WeeklyShiftSummary = orderedShifts.Count > 0
                        ? string.Join(" · ", orderedShifts)
                        : "Chưa thiết lập ca làm",
                    UpcomingAppointmentCount = activeAppts.GetValueOrDefault(g.Id, 0)
                };
            })
            .ToList();

        return new AdminGroomerListViewModel
        {
            Keyword = keyword,
            Status = status,
            TotalCount = groomers.Count,
            ActiveCount = groomers.Count(g => g.IsActive),
            Items = rows
        };
    }

    public async Task<AdminGroomerFormViewModel> BuildFormAsync(int? id)
    {
        var services = await db.Products
            .Where(p => p.Type == ItemType.DichVu)
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Sku)
            .Select(p => new GroomerServiceOption
            {
                Id = p.Id,
                Sku = p.Sku,
                Name = p.Name,
                DurationMinutes = p.DurationMinutes,
                IsActive = p.IsActive
            })
            .ToListAsync();

        if (!id.HasValue)
        {
            return new AdminGroomerFormViewModel
            {
                IsActive = true,
                AvailableServices = services.Where(s => s.IsActive).ToList()
            };
        }

        var groomer = await db.Groomers
            .Include(g => g.Services)
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id.Value);

        if (groomer == null) return null;

        var selectedIds = groomer.Services.Select(s => s.ProductId).ToList();
        return new AdminGroomerFormViewModel
        {
            Id = groomer.Id,
            Name = groomer.Name,
            Title = groomer.Title,
            ExperienceYears = groomer.ExperienceYears,
            Specialties = groomer.Specialties,
            PhotoUrl = groomer.PhotoUrl,
            Bio = groomer.Bio,
            IsActive = groomer.IsActive,
            SelectedServiceIds = selectedIds,
            AvailableServices = services.Where(s => s.IsActive || selectedIds.Contains(s.Id)).ToList()
        };
    }

    public async Task<(bool Success, string ErrorField, string Message)> SaveGroomerAsync(AdminGroomerFormViewModel model)
    {
        var name = (model.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            return (false, nameof(model.Name), "Vui lòng nhập họ tên Groomer.");

        var selectedIds = (model.SelectedServiceIds ?? new List<int>()).Distinct().ToList();

        // Kiểm tra dịch vụ hợp lệ từ database
        var validServices = await db.Products
            .Where(p => p.Type == ItemType.DichVu && selectedIds.Contains(p.Id))
            .ToListAsync();

        if (validServices.Count != selectedIds.Count)
            return (false, nameof(model.SelectedServiceIds), "Danh sách dịch vụ chứa mục không tồn tại hoặc không phải dịch vụ.");

        // Khi thêm mới hoặc gán mới dịch vụ, không cho chọn dịch vụ đã bị ẩn
        HashSet<int> existingServiceIds = new();
        if (model.Id.HasValue)
        {
            existingServiceIds = (await db.GroomerServices
                .Where(gs => gs.GroomerId == model.Id.Value)
                .Select(gs => gs.ProductId)
                .ToListAsync()).ToHashSet();
        }

        var newlyAddedInactive = validServices.FirstOrDefault(s => !s.IsActive && !existingServiceIds.Contains(s.Id));
        if (newlyAddedInactive != null)
            return (false, nameof(model.SelectedServiceIds), $"Dịch vụ '{newlyAddedInactive.Name}' hiện đang ẩn, không thể gán mới cho Groomer.");

        // Xử lý ảnh đại diện nếu Admin tải lên file mới
        string uploadedPhotoUrl = null;
        if (model.PhotoFile != null && model.PhotoFile.Length > 0)
        {
            var imgResult = await SaveValidatedPhotoAsync(model.PhotoFile);
            if (!imgResult.Success)
                return (false, nameof(model.PhotoFile), imgResult.Message);
            uploadedPhotoUrl = imgResult.Url;
        }

        if (!model.Id.HasValue)
        {
            var groomer = new Groomer
            {
                Name = name,
                Title = model.Title?.Trim(),
                ExperienceYears = model.ExperienceYears,
                Specialties = model.Specialties?.Trim(),
                PhotoUrl = uploadedPhotoUrl ?? model.PhotoUrl?.Trim(),
                Bio = model.Bio?.Trim(),
                IsActive = model.IsActive
            };

            foreach (var serviceId in selectedIds)
                groomer.Services.Add(new GroomerService { ProductId = serviceId });

            db.Groomers.Add(groomer);
            await db.SaveChangesAsync();
            return (true, string.Empty, $"Đã thêm Groomer '{groomer.Name}' thành công.");
        }

        // Cập nhật trong transaction + UPDLOCK để chặn lịch mồ côi khi bỏ dịch vụ hoặc đặt ngưng làm
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await LockGroomerRowAsync(model.Id.Value);

            var groomer = await db.Groomers
                .Include(g => g.Services)
                .FirstOrDefaultAsync(g => g.Id == model.Id.Value);

            if (groomer == null)
                return (false, string.Empty, "Không tìm thấy Groomer cần chỉnh sửa.");

            var now = PawCare.Web.Services.BookingRules.Now();
            var upcomingAppts = await GetActiveAppointmentsQuery(now)
                .Include(a => a.Service)
                .Include(a => a.Order)
                .Where(a => a.GroomerId == groomer.Id && a.EndAt > now)
                .OrderBy(a => a.StartAt)
                .ToListAsync();

            // 1. Chặn ngưng làm khi còn lịch hẹn sắp tới
            if (!model.IsActive && upcomingAppts.Count > 0)
            {
                var first = upcomingAppts[0];
                return (false, nameof(model.IsActive),
                    $"Không thể đặt '{groomer.Name}' ngưng làm vì còn {upcomingAppts.Count} lịch hẹn sắp tới (gần nhất: đơn {first.Order.Code} lúc {first.StartAt:dd/MM/yyyy HH:mm} - dịch vụ {first.Service.Name}). Vui lòng xử lý các lịch hẹn trước.");
            }

            // 2. Chặn bỏ dịch vụ đang có lịch hẹn sắp tới
            var removedServiceIds = groomer.Services
                .Select(s => s.ProductId)
                .Except(selectedIds)
                .ToHashSet();

            if (removedServiceIds.Count > 0)
            {
                var conflictAppt = upcomingAppts.FirstOrDefault(a => removedServiceIds.Contains(a.ServiceId));
                if (conflictAppt != null)
                {
                    return (false, nameof(model.SelectedServiceIds),
                        $"Không thể bỏ dịch vụ '{conflictAppt.Service.Name}' khỏi Groomer '{groomer.Name}' vì đang có lịch hẹn sắp tới (đơn {conflictAppt.Order.Code} lúc {conflictAppt.StartAt:dd/MM/yyyy HH:mm}). Vui lòng xử lý lịch hẹn liên quan trước khi thay đổi.");
                }
            }

            groomer.Name = name;
            groomer.Title = model.Title?.Trim();
            groomer.ExperienceYears = model.ExperienceYears;
            groomer.Specialties = model.Specialties?.Trim();
            groomer.Bio = model.Bio?.Trim();
            groomer.IsActive = model.IsActive;

            if (!string.IsNullOrEmpty(uploadedPhotoUrl))
                groomer.PhotoUrl = uploadedPhotoUrl;
            else if (!string.IsNullOrWhiteSpace(model.PhotoUrl))
                groomer.PhotoUrl = model.PhotoUrl.Trim();

            // Đồng bộ danh sách dịch vụ
            var toRemove = groomer.Services.Where(s => !selectedIds.Contains(s.ProductId)).ToList();
            foreach (var r in toRemove)
                groomer.Services.Remove(r);

            var currentIds = groomer.Services.Select(s => s.ProductId).ToHashSet();
            foreach (var sid in selectedIds.Where(idVal => !currentIds.Contains(idVal)))
                groomer.Services.Add(new GroomerService { GroomerId = groomer.Id, ProductId = sid });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, string.Empty, $"Đã cập nhật thông tin Groomer '{groomer.Name}' thành công.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, string Message)> ToggleActiveAsync(int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await LockGroomerRowAsync(id);

            var groomer = await db.Groomers.FirstOrDefaultAsync(g => g.Id == id);
            if (groomer == null)
                return (false, "Không tìm thấy Groomer.");

            if (groomer.IsActive)
            {
                var now = PawCare.Web.Services.BookingRules.Now();
                var conflict = await GetActiveAppointmentsQuery(now)
                    .Include(a => a.Service)
                    .Include(a => a.Order)
                    .Where(a => a.GroomerId == id && a.EndAt > now)
                    .OrderBy(a => a.StartAt)
                    .FirstOrDefaultAsync();

                if (conflict != null)
                {
                    return (false,
                        $"Không thể đặt '{groomer.Name}' ngưng làm vì còn lịch hẹn sắp tới (đơn {conflict.Order.Code} lúc {conflict.StartAt:dd/MM/yyyy HH:mm} - dịch vụ {conflict.Service.Name}).");
                }
            }

            groomer.IsActive = !groomer.IsActive;
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, groomer.IsActive
                ? $"Đã kích hoạt lại Groomer '{groomer.Name}'."
                : $"Đã chuyển Groomer '{groomer.Name}' sang trạng thái ngưng làm.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<AdminGroomerScheduleViewModel> GetScheduleAsync(int groomerId)
    {
        var groomer = await db.Groomers
            .Include(g => g.Services).ThenInclude(gs => gs.Product)
            .Include(g => g.Shifts)
            .Include(g => g.DaysOff)
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == groomerId);

        if (groomer == null) return null;

        var now = PawCare.Web.Services.BookingRules.Now();
        var upcoming = await GetActiveAppointmentsQuery(now)
            .Include(a => a.Service)
            .Include(a => a.Order)
            .Where(a => a.GroomerId == groomerId && a.EndAt > now)
            .OrderBy(a => a.StartAt)
            .Take(20)
            .Select(a => new UpcomingAppointmentItem
            {
                Id = a.Id,
                OrderCode = a.Order.Code,
                ServiceName = a.Service.Name,
                PetName = a.PetName,
                StartAt = a.StartAt,
                EndAt = a.EndAt,
                Status = a.Status
            })
            .ToListAsync();

        var weeklyShifts = OrderedWeekDays.Select(day =>
        {
            var existing = groomer.Shifts.FirstOrDefault(s => s.DayOfWeek == day);
            return new WorkShiftDayInput
            {
                ShiftId = existing?.Id,
                DayOfWeek = day,
                DayLabel = GetFullDayLabel(day),
                IsWorking = existing != null,
                StartTime = existing != null ? existing.StartTime.ToString("HH:mm") : "08:00",
                EndTime = existing != null ? existing.EndTime.ToString("HH:mm") : "17:00",
                BreakStart = existing?.BreakStart?.ToString("HH:mm") ?? string.Empty,
                BreakEnd = existing?.BreakEnd?.ToString("HH:mm") ?? string.Empty
            };
        }).ToList();

        var daysOff = groomer.DaysOff
            .OrderByDescending(d => d.Date)
            .Select(d => new GroomerDayOffItem
            {
                Id = d.Id,
                Date = d.Date,
                Reason = d.Reason
            })
            .ToList();

        return new AdminGroomerScheduleViewModel
        {
            GroomerId = groomer.Id,
            GroomerName = groomer.Name,
            GroomerTitle = groomer.Title,
            PhotoUrl = groomer.PhotoUrl,
            IsActive = groomer.IsActive,
            ServiceNames = groomer.Services
                .Where(s => s.Product != null)
                .Select(s => s.Product.Name)
                .OrderBy(n => n)
                .ToList(),
            WeeklyShifts = weeklyShifts,
            DaysOff = daysOff,
            UpcomingAppointments = upcoming
        };
    }

    // Lưu toàn bộ 7 ngày ca làm hằng tuần + kiểm tra nghiêm ngặt quy tắc giờ & chặn lịch mồ côi
    public async Task<(bool Success, string Message)> SaveWeeklyShiftsAsync(int groomerId, List<WorkShiftDayInput> shifts)
    {
        shifts ??= new List<WorkShiftDayInput>();

        // 1. Kiểm tra không trùng thứ trong tuần (mỗi ngày tối đa 1 ca)
        var duplicateDays = shifts.GroupBy(s => s.DayOfWeek).Where(g => g.Count() > 1).ToList();
        if (duplicateDays.Count > 0)
            return (false, "Mỗi ngày trong tuần chỉ được thiết lập tối đa 1 ca làm việc.");

        // 2. Validate từng ngày có bật làm việc
        var parsedShifts = new Dictionary<DayOfWeek, (TimeOnly Start, TimeOnly End, TimeOnly? BreakStart, TimeOnly? BreakEnd)>();

        foreach (var item in shifts.Where(s => s.IsWorking))
        {
            var dayLabel = GetFullDayLabel(item.DayOfWeek);

            if (!TimeOnly.TryParse(item.StartTime, out var start) || !TimeOnly.TryParse(item.EndTime, out var end))
                return (false, $"{dayLabel}: Giờ bắt đầu hoặc kết thúc ca không hợp lệ.");

            if (!IsMultipleOf15Minutes(start) || !IsMultipleOf15Minutes(end))
                return (false, $"{dayLabel}: Giờ bắt đầu và kết thúc ca phải tròn bội số 15 phút (ví dụ 08:00, 08:15, 08:30, 08:45).");

            if (start < EarliestShiftStart || end > LatestShiftEnd)
                return (false, $"{dayLabel}: Ca làm phải nằm trong khung 06:00–22:00.");

            if ((end - start).TotalMinutes < 60)
                return (false, $"{dayLabel}: Thời lượng ca làm phải tối thiểu 1 giờ.");

            TimeOnly? breakStart = null;
            TimeOnly? breakEnd = null;
            bool hasBreakStart = !string.IsNullOrWhiteSpace(item.BreakStart);
            bool hasBreakEnd = !string.IsNullOrWhiteSpace(item.BreakEnd);

            if (hasBreakStart != hasBreakEnd)
                return (false, $"{dayLabel}: Vui lòng nhập đầy đủ cả giờ bắt đầu nghỉ và giờ kết thúc nghỉ (hoặc để trống cả hai).");

            if (hasBreakStart && hasBreakEnd)
            {
                if (!TimeOnly.TryParse(item.BreakStart, out var bs) || !TimeOnly.TryParse(item.BreakEnd, out var be))
                    return (false, $"{dayLabel}: Giờ nghỉ trưa không đúng định dạng.");

                if (!IsMultipleOf15Minutes(bs) || !IsMultipleOf15Minutes(be))
                    return (false, $"{dayLabel}: Giờ nghỉ trưa phải tròn bội số 15 phút.");

                if (bs >= be)
                    return (false, $"{dayLabel}: Giờ bắt đầu nghỉ phải sớm hơn giờ kết thúc nghỉ.");

                if (bs < start || be > end)
                    return (false, $"{dayLabel}: Giờ nghỉ ({bs:HH\\:mm}–{be:HH\\:mm}) phải nằm hoàn toàn trong ca làm ({start:HH\\:mm}–{end:HH\\:mm}).");

                breakStart = bs;
                breakEnd = be;
            }

            parsedShifts[item.DayOfWeek] = (start, end, breakStart, breakEnd);
        }

        // 3. Khóa dòng Groomer và đối chiếu với toàn bộ lịch hẹn sắp tới để chặn lịch mồ côi
        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await LockGroomerRowAsync(groomerId);

            var groomer = await db.Groomers
                .Include(g => g.Shifts)
                .FirstOrDefaultAsync(g => g.Id == groomerId);

            if (groomer == null)
                return (false, "Không tìm thấy Groomer.");

            var now = PawCare.Web.Services.BookingRules.Now();
            var upcomingAppts = await GetActiveAppointmentsQuery(now)
                .Include(a => a.Service)
                .Include(a => a.Order)
                .Where(a => a.GroomerId == groomerId && a.EndAt > now)
                .OrderBy(a => a.StartAt)
                .ToListAsync();

            foreach (var appt in upcomingAppts)
            {
                var apptDay = appt.StartAt.DayOfWeek;
                var apptStart = TimeOnly.FromDateTime(appt.StartAt);
                var apptEnd = TimeOnly.FromDateTime(appt.EndAt);
                var dayLabel = GetFullDayLabel(apptDay);

                if (!parsedShifts.TryGetValue(apptDay, out var newShift))
                {
                    return (false,
                        $"Không thể lưu ca làm mới vì Groomer '{groomer.Name}' đang có lịch hẹn vào {dayLabel} ngày {appt.StartAt:dd/MM/yyyy} lúc {appt.StartAt:HH:mm}–{appt.EndAt:HH:mm} (đơn {appt.Order.Code}, dịch vụ '{appt.Service.Name}'), nhưng bạn đã tắt ca làm ngày {dayLabel}.");
                }

                // Kiểm tra lịch hẹn nằm trọn trong ca mới (xử lý trường hợp lịch kéo qua nửa đêm nếu có)
                if (appt.EndAt.Date != appt.StartAt.Date || apptStart < newShift.Start || apptEnd > newShift.End)
                {
                    return (false,
                        $"Không thể lưu ca làm mới vì lịch hẹn đơn {appt.Order.Code} của Groomer '{groomer.Name}' vào {dayLabel} {appt.StartAt:dd/MM/yyyy} ({apptStart:HH\\:mm}–{apptEnd:HH\\:mm}, dịch vụ '{appt.Service.Name}') nằm ngoài khung ca mới ({newShift.Start:HH\\:mm}–{newShift.End:HH\\:mm}).");
                }

                // Kiểm tra lịch hẹn giao với giờ nghỉ mới
                if (newShift.BreakStart.HasValue && newShift.BreakEnd.HasValue
                    && IntervalsOverlap(apptStart, apptEnd, newShift.BreakStart.Value, newShift.BreakEnd.Value))
                {
                    return (false,
                        $"Không thể lưu ca làm mới vì lịch hẹn đơn {appt.Order.Code} của Groomer '{groomer.Name}' vào {dayLabel} {appt.StartAt:dd/MM/yyyy} ({apptStart:HH\\:mm}–{apptEnd:HH\\:mm}, dịch vụ '{appt.Service.Name}') bị trùng với giờ nghỉ trưa mới ({newShift.BreakStart:HH\\:mm}–{newShift.BreakEnd:HH\\:mm}).");
                }
            }

            // Đồng bộ bảng WorkShifts
            var existingByDay = groomer.Shifts.ToDictionary(s => s.DayOfWeek);
            foreach (var day in OrderedWeekDays)
            {
                if (parsedShifts.TryGetValue(day, out var cfg))
                {
                    if (existingByDay.TryGetValue(day, out var shift))
                    {
                        shift.StartTime = cfg.Start;
                        shift.EndTime = cfg.End;
                        shift.BreakStart = cfg.BreakStart;
                        shift.BreakEnd = cfg.BreakEnd;
                    }
                    else
                    {
                        db.WorkShifts.Add(new WorkShift
                        {
                            GroomerId = groomerId,
                            DayOfWeek = day,
                            StartTime = cfg.Start,
                            EndTime = cfg.End,
                            BreakStart = cfg.BreakStart,
                            BreakEnd = cfg.BreakEnd
                        });
                    }
                }
                else if (existingByDay.TryGetValue(day, out var toDelete))
                {
                    db.WorkShifts.Remove(toDelete);
                }
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Đã lưu lịch làm việc hằng tuần cho Groomer '{groomer.Name}'.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // Thêm ngày nghỉ riêng (chặn quá khứ, trùng ngày và ngày đã có lịch hẹn)
    public async Task<(bool Success, string Message)> AddDayOffAsync(int groomerId, DateOnly date, string reason)
    {
        var today = DateOnly.FromDateTime(PawCare.Web.Services.BookingRules.Now().Date);
        if (date < today)
            return (false, "Không thể thêm ngày nghỉ trong quá khứ.");

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            await LockGroomerRowAsync(groomerId);

            var groomer = await db.Groomers.FirstOrDefaultAsync(g => g.Id == groomerId);
            if (groomer == null)
                return (false, "Không tìm thấy Groomer.");

            bool alreadyExists = await db.GroomerDaysOff.AnyAsync(d => d.GroomerId == groomerId && d.Date == date);
            if (alreadyExists)
                return (false, $"Groomer '{groomer.Name}' đã có ngày nghỉ {date:dd/MM/yyyy} trước đó.");

            var now = PawCare.Web.Services.BookingRules.Now();
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var conflictAppt = await GetActiveAppointmentsQuery(now)
                .Include(a => a.Service)
                .Include(a => a.Order)
                .Where(a => a.GroomerId == groomerId && a.StartAt < dayEnd && a.EndAt > dayStart)
                .OrderBy(a => a.StartAt)
                .FirstOrDefaultAsync();

            if (conflictAppt != null)
            {
                return (false,
                    $"Không thể thêm ngày nghỉ {date:dd/MM/yyyy} vì Groomer '{groomer.Name}' đã có lịch hẹn vào ngày này (đơn {conflictAppt.Order.Code} lúc {conflictAppt.StartAt:HH:mm}–{conflictAppt.EndAt:HH:mm}, dịch vụ '{conflictAppt.Service.Name}').");
            }

            db.GroomerDaysOff.Add(new GroomerDayOff
            {
                GroomerId = groomerId,
                Date = date,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()
            });

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return (true, $"Đã thêm ngày nghỉ {date:dd/MM/yyyy} cho Groomer '{groomer.Name}'.");
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    // Xóa ngày nghỉ (bảo đảm đúng GroomerId)
    public async Task<(bool Success, string Message)> RemoveDayOffAsync(int groomerId, int dayOffId)
    {
        var dayOff = await db.GroomerDaysOff
            .FirstOrDefaultAsync(d => d.Id == dayOffId && d.GroomerId == groomerId);

        if (dayOff == null)
            return (false, "Không tìm thấy ngày nghỉ thuộc Groomer này.");

        var dateText = dayOff.Date.ToString("dd/MM/yyyy");
        db.GroomerDaysOff.Remove(dayOff);
        await db.SaveChangesAsync();

        return (true, $"Đã xóa ngày nghỉ {dateText} và khôi phục lịch làm việc.");
    }

    // ==================== HÀM TÍCH HỢP CHO F08 (ĐẶT LỊCH) ====================

    // Kiểm tra phía máy chủ khi khách/quầy xác nhận đặt lịch (nên gọi bên trong transaction + UPDLOCK của F08)
    public async Task<(bool IsValid, string Reason)> ValidateSlotForBookingAsync(
        int groomerId,
        IEnumerable<int> serviceIds,
        DateTime startAt,
        DateTime endAt,
        int cleanupBufferMinutes = 5,
        int? ignoreOrderId = null)
    {
        if (endAt <= startAt)
            return (false, "Thời gian kết thúc phải sau thời gian bắt đầu.");

        if (startAt.Date != endAt.Date)
            return (false, "Lịch hẹn phải bắt đầu và kết thúc trong cùng một ngày.");

        var groomer = await db.Groomers
            .Include(g => g.Services)
            .Include(g => g.Shifts)
            .Include(g => g.DaysOff)
            .FirstOrDefaultAsync(g => g.Id == groomerId);

        if (groomer == null || !groomer.IsActive)
            return (false, "Groomer không tồn tại hoặc hiện đã ngưng nhận lịch.");

        var distinctServiceIds = (serviceIds ?? Enumerable.Empty<int>()).Distinct().ToList();
        var supportedIds = groomer.Services.Select(s => s.ProductId).ToHashSet();
        if (distinctServiceIds.Any(sid => !supportedIds.Contains(sid)))
            return (false, $"Groomer '{groomer.Name}' không thực hiện một hoặc nhiều dịch vụ đã chọn.");

        var date = DateOnly.FromDateTime(startAt);
        if (groomer.DaysOff.Any(d => d.Date == date))
            return (false, $"Groomer '{groomer.Name}' nghỉ làm vào ngày {date:dd/MM/yyyy}.");

        var shift = groomer.Shifts.FirstOrDefault(s => s.DayOfWeek == startAt.DayOfWeek);
        if (shift == null)
            return (false, $"Groomer '{groomer.Name}' không có ca làm vào {GetFullDayLabel(startAt.DayOfWeek)}.");

        var startTime = TimeOnly.FromDateTime(startAt);
        var endTime = TimeOnly.FromDateTime(endAt);

        if (startTime < shift.StartTime || endTime > shift.EndTime)
            return (false, $"Khung giờ {startTime:HH\\:mm}–{endTime:HH\\:mm} nằm ngoài ca làm ({shift.StartTime:HH\\:mm}–{shift.EndTime:HH\\:mm}) của Groomer.");

        if (shift.BreakStart.HasValue && shift.BreakEnd.HasValue
            && IntervalsOverlap(startTime, endTime, shift.BreakStart.Value, shift.BreakEnd.Value))
        {
            return (false, $"Khung giờ {startTime:HH\\:mm}–{endTime:HH\\:mm} trùng với giờ nghỉ trưa ({shift.BreakStart:HH\\:mm}–{shift.BreakEnd:HH\\:mm}) của Groomer.");
        }

        // Kiểm tra trùng lịch hẹn khác (cộng thêm cleanupBufferMinutes = 5 phút dọn dẹp theo F08)
        var now = PawCare.Web.Services.BookingRules.Now();
        var effectiveEnd = endAt.AddMinutes(cleanupBufferMinutes);
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var existingAppointments = await GetActiveAppointmentsQuery(now)
            .Where(a => a.GroomerId == groomerId
                        && (!ignoreOrderId.HasValue || a.OrderId != ignoreOrderId.Value)
                        && a.StartAt < dayEnd
                        && a.EndAt > dayStart)
            .Select(a => new { a.StartAt, a.EndAt })
            .ToListAsync();

        bool hasOverlap = existingAppointments.Any(a =>
            startAt < a.EndAt.AddMinutes(cleanupBufferMinutes) &&
            effectiveEnd > a.StartAt);

        if (hasOverlap)
            return (false, $"Khung giờ {startTime:HH\\:mm}–{endTime:HH\\:mm} của Groomer '{groomer.Name}' vừa có khách khác đặt.");

        return (true, string.Empty);
    }

    // Lấy toàn bộ khung giờ bắt đầu khả dụng (bước 15 phút) trong ngày cho F08 hiển thị
    public async Task<List<TimeOnly>> GetAvailableStartTimesAsync(
        int groomerId,
        DateOnly date,
        int totalServiceMinutes,
        int stepMinutes = 15,
        int cleanupBufferMinutes = 5,
        int minAdvanceMinutes = 60)
    {
        var result = new List<TimeOnly>();
        if (totalServiceMinutes <= 0 || stepMinutes <= 0) return result;

        var groomer = await db.Groomers
            .Include(g => g.Shifts)
            .Include(g => g.DaysOff)
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == groomerId && g.IsActive);

        if (groomer == null) return result;
        if (groomer.DaysOff.Any(d => d.Date == date)) return result;

        var shift = groomer.Shifts.FirstOrDefault(s => s.DayOfWeek == date.DayOfWeek);
        if (shift == null) return result;

        var now = PawCare.Web.Services.BookingRules.Now();
        var earliestAllowed = now.AddMinutes(minAdvanceMinutes);
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var busyIntervals = await GetActiveAppointmentsQuery(now)
            .Where(a => a.GroomerId == groomerId && a.StartAt < dayEnd && a.EndAt > dayStart)
            .Select(a => new { a.StartAt, BusyEnd = a.EndAt.AddMinutes(cleanupBufferMinutes) })
            .ToListAsync();

        var candidate = shift.StartTime;
        while (true)
        {
            var startDt = date.ToDateTime(candidate);
            var endDt = startDt.AddMinutes(totalServiceMinutes);
            if (endDt.Date != startDt.Date) break;

            var candidateEnd = TimeOnly.FromDateTime(endDt);
            if (candidateEnd > shift.EndTime) break;

            bool afterAdvanceLimit = startDt >= earliestAllowed;
            bool outsideBreak = !(shift.BreakStart.HasValue && shift.BreakEnd.HasValue
                                  && IntervalsOverlap(candidate, candidateEnd, shift.BreakStart.Value, shift.BreakEnd.Value));

            var effectiveEndDt = endDt.AddMinutes(cleanupBufferMinutes);
            bool noConflict = !busyIntervals.Any(b => startDt < b.BusyEnd && effectiveEndDt > b.StartAt);

            if (afterAdvanceLimit && outsideBreak && noConflict)
                result.Add(candidate);

            candidate = candidate.AddMinutes(stepMinutes);
            if (candidate <= shift.StartTime) break; // Tránh tràn qua nửa đêm
        }

        return result;
    }

    // ==================== HELPER NỘI BỘ ====================

    // Lịch hẹn được tính là đang giữ chỗ hoặc đang thực hiện theo đúng F08 & F15
    private IQueryable<Appointment> GetActiveAppointmentsQuery(DateTime now)
    {
        return db.Appointments.Where(a =>
            a.Status == OrderStatus.DaXacNhan ||
            a.Status == OrderStatus.DaCheckIn ||
            a.Status == OrderStatus.DangThucHien ||
            a.Status == OrderStatus.SanSangDon ||
            (a.Status == OrderStatus.ChoThanhToan && (a.Order.HoldExpiresAt == null || a.Order.HoldExpiresAt > now)));
    }

    // Khóa dòng Groomer bằng UPDLOCK + HOLDLOCK (đồng bộ với cơ chế chống trùng lịch của F08)
    private Task LockGroomerRowAsync(int groomerId)
    {
        return db.Database.ExecuteSqlRawAsync(
            "SELECT Id FROM Groomers WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", groomerId);
    }

    private static bool IsMultipleOf15Minutes(TimeOnly time) =>
        time.Second == 0 && time.Millisecond == 0 && time.Minute % 15 == 0;

    private static bool IntervalsOverlap(TimeOnly aStart, TimeOnly aEnd, TimeOnly bStart, TimeOnly bEnd) =>
        aStart < bEnd && aEnd > bStart;

    private static string GetFullDayLabel(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        DayOfWeek.Sunday => "Chủ Nhật",
        _ => day.ToString()
    };

    private static string GetShortDayLabel(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "T2",
        DayOfWeek.Tuesday => "T3",
        DayOfWeek.Wednesday => "T4",
        DayOfWeek.Thursday => "T5",
        DayOfWeek.Friday => "T6",
        DayOfWeek.Saturday => "T7",
        DayOfWeek.Sunday => "CN",
        _ => day.ToString()
    };

    private async Task<(bool Success, string Url, string Message)> SaveValidatedPhotoAsync(IFormFile file)
    {
        if (file.Length > MaxPhotoBytes)
            return (false, null, "Dung lượng ảnh đại diện vượt quá 2 MB.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !(ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".png", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".webp", StringComparison.OrdinalIgnoreCase)))
        {
            return (false, null, "Chỉ chấp nhận định dạng ảnh JPG, PNG hoặc WEBP.");
        }

        byte[] header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            int read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            bool valid = (ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) || ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
                ? (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
                : ext.Equals(".png", StringComparison.OrdinalIgnoreCase)
                    ? (read >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
                    : (read >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                                  && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50);

            if (!valid)
                return (false, null, "Nội dung tệp không phải ảnh hợp lệ.");
        }

        var normalizedExt = ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ? ".jpg" : ext.ToLowerInvariant();
        var folder = Path.Combine(env.WebRootPath, "uploads", "groomers");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{normalizedExt}";
        await using (var output = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew))
        {
            await file.CopyToAsync(output);
        }

        return (true, $"/uploads/groomers/{fileName}", null);
    }
}