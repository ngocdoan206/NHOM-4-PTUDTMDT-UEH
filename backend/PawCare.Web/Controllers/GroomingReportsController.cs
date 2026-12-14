using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Controllers;

// F21: Admin lập phiếu kết quả grooming sau khi làm xong dịch vụ.
// Buổi có nhiều dịch vụ thì lập phiếu ở dịch vụ cuối cùng của buổi (Appointment có EndAt muộn nhất trong đơn).
[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/GroomingReports")]
public class GroomingReportsController(ApplicationDbContext db) : Controller
{
    // Lịch đã làm xong mới được lập phiếu
    private static readonly OrderStatus[] DoneStatuses = { OrderStatus.DangThucHien, OrderStatus.SanSangDon, OrderStatus.HoanTat };

    // Danh sách lịch chờ lập phiếu và các phiếu đã lập gần đây
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var candidates = await db.Appointments
            .Include(a => a.Service).Include(a => a.Groomer)
            .Include(a => a.Order).ThenInclude(o => o.Appointments)
            .Where(a => a.Report == null && DoneStatuses.Contains(a.Status)
                        && !a.Order.Code.StartsWith(PawCare.Web.Data.SeedData.DemoOrderPrefix))
            .OrderByDescending(a => a.EndAt)
            .Take(200)
            .AsNoTrackingWithIdentityResolution() // Order <-> Appointments tham chiếu vòng nên cần ghép định danh
            .ToListAsync();
        ViewBag.Waiting = candidates.Where(IsLastOfSession).ToList();

        ViewBag.Recent = await db.GroomingReports
            .Include(r => r.Appointment).ThenInclude(a => a.Service)
            .OrderByDescending(r => r.CreatedAt)
            .Take(20)
            .AsNoTracking()
            .ToListAsync();
        return View();
    }

    [HttpGet("Create/{appointmentId:int}")]
    public async Task<IActionResult> Create(int appointmentId)
    {
        var appointment = await LoadAppointmentAsync(appointmentId);
        if (appointment == null) return NotFound();
        if (!CanCreateReport(appointment, out var reason))
        {
            TempData["Error"] = reason;
            return RedirectToAction(nameof(Index));
        }
        ViewBag.Appointment = appointment;
        return View(new GroomingReportForm { AppointmentId = appointmentId });
    }

    [HttpPost("Create/{appointmentId:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int appointmentId, GroomingReportForm form)
    {
        var appointment = await LoadAppointmentAsync(appointmentId);
        if (appointment == null) return NotFound();
        if (!CanCreateReport(appointment, out var reason))
        {
            TempData["Error"] = reason;
            return RedirectToAction(nameof(Index));
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Appointment = appointment;
            return View(form);
        }

        db.GroomingReports.Add(new GroomingReport
        {
            AppointmentId = appointmentId,           // Lấy từ đường dẫn đã kiểm tra, không lấy từ form
            Skin = form.Skin.Trim(),
            Coat = form.Coat.Trim(),
            Ears = form.Ears.Trim(),
            Nails = form.Nails.Trim(),
            Teeth = form.Teeth.Trim(),
            NoteForOwner = string.IsNullOrWhiteSpace(form.NoteForOwner) ? null : form.NoteForOwner.Trim(),
            CreatedAt = PawCare.Web.Services.BookingRules.Now() // giờ Việt Nam, dùng chung với F08
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai Admin cùng lập một phiếu: chỉ mục duy nhất của quan hệ một-một chặn phiếu thứ hai
            TempData["Error"] = "Lịch hẹn này vừa được lập phiếu bởi người khác.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "Đã lưu phiếu kết quả.";
        return RedirectToAction(nameof(Details), new { id = appointmentId });
    }

    // Xem phiếu theo mã lịch hẹn
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var appointment = await db.Appointments
            .Include(a => a.Service).Include(a => a.Groomer).Include(a => a.Report)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);
        if (appointment?.Report == null) return NotFound();
        return View(appointment);
    }

    // ---------------------------------------------------------------- hàm hỗ trợ

    private Task<Appointment> LoadAppointmentAsync(int id) =>
        db.Appointments
            .Include(a => a.Service).Include(a => a.Groomer).Include(a => a.Report)
            .Include(a => a.Order).ThenInclude(o => o.Appointments)
            .AsNoTrackingWithIdentityResolution() // Order <-> Appointments tham chiếu vòng nên cần ghép định danh
            .FirstOrDefaultAsync(a => a.Id == id);

    // Dịch vụ cuối của buổi: lịch chưa bị hủy có giờ kết thúc muộn nhất trong cùng đơn
    private static bool IsLastOfSession(Appointment a)
    {
        var last = a.Order.Appointments
            .Where(x => x.Status != OrderStatus.DaHuy && x.Status != OrderStatus.KhongDen)
            .OrderByDescending(x => x.EndAt).ThenByDescending(x => x.Id)
            .FirstOrDefault();
        return last != null && last.Id == a.Id;
    }

    private static bool CanCreateReport(Appointment a, out string reason)
    {
        reason = null;
        if (a.Report != null) reason = "Lịch hẹn này đã có phiếu kết quả.";
        else if (!DoneStatuses.Contains(a.Status)) reason = "Chỉ lập phiếu sau khi dịch vụ đã làm xong (trạng thái Sẵn sàng đón hoặc Hoàn tất).";
        else if (!IsLastOfSession(a)) reason = "Buổi có nhiều dịch vụ: hãy lập phiếu ở dịch vụ cuối cùng của buổi.";
        return reason == null;
    }
}
