using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F15: Quản lý đơn hàng, lịch hẹn, lịch ngày/tuần & tạo lịch tại quầy — chỉ role Admin
[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Orders")]
public class AdminOrdersController(IAdminOrderService orderService, HuyLichService huy, LichKeoThaService keoTha,
                                   WaitlistService waitlist, LoyaltyService loyalty) : Controller
{
    // GET: /Admin/Orders
    [HttpGet("")]
    public async Task<IActionResult> Index(
        OrderStatus? status, string orderType = "all", DateOnly? fromDate = null, DateOnly? toDate = null, string keyword = null, int page = 1)
    {
        var vm = await orderService.GetOrdersAsync(status, orderType, fromDate, toDate, keyword, page);
        return View(vm);
    }

    // GET: /Admin/Orders/Details/5
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await orderService.GetOrderDetailAsync(id);
        if (vm == null) return NotFound();
        if (vm.Status == OrderStatus.HoanTat && vm.UserId != null) vm.DiemThanhVien = await loyalty.ThongTinDiemDonAsync(id);
        return View(vm);
    }

    // POST: /Admin/Orders/ThuHoiDiem/5 — ghi nhận trả hàng/hoàn tiền và thu hồi điểm thành viên của đơn
    [HttpPost("ThuHoiDiem/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ThuHoiDiem(int id, string lyDo, decimal? soTienTraLai)
    {
        var nguoiLam = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "admin";
        var r = await loyalty.ThuHoiTheoIdDonAsync(id, lyDo, nguoiLam, soTienTraLai);
        TempData[r.Ok ? "SuccessMessage" : "ErrorMessage"] = r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/Orders/AdvanceStatus/5
    [HttpPost("AdvanceStatus/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceStatus(int id, OrderStatus expectedStatus, OrderStatus targetStatus)
    {
        var result = await orderService.AdvanceAppointmentStatusAsync(id, expectedStatus, targetStatus);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/Orders/Cancel/5
    [HttpPost("Cancel/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, OrderStatus expectedStatus)
    {
        var result = await orderService.CancelOrderByAdminAsync(id, expectedStatus);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/Orders/AdjustPrice/5
    [HttpPost("AdjustPrice/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustPrice(
        int id, int appointmentId, decimal newPrice, string adjustmentNote, bool confirmedAtCounter = false)
    {
        var result = await orderService.AdjustAppointmentPriceAsync(
            id, appointmentId, newPrice, adjustmentNote, confirmedAtCounter);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/Orders/AdvanceDelivery/5
    [HttpPost("AdvanceDelivery/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceDelivery(
        int id, DeliveryStatus? expectedDelivery, DeliveryStatus targetDelivery)
    {
        var result = await orderService.AdvanceDeliveryStatusAsync(id, expectedDelivery, targetDelivery);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Admin/Orders/Schedule
    [HttpGet("Schedule")]
    public async Task<IActionResult> Schedule(
        string mode = "day", DateOnly? date = null, int? groomerId = null, OrderStatus? status = null)
    {
        var targetDate = date ?? DateOnly.FromDateTime(PawCare.Web.Services.BookingRules.Now().Date);
        var vm = await orderService.GetScheduleAsync(mode, targetDate, groomerId, status);
        var now = PawCare.Web.Services.BookingRules.Now();
        vm.Waitlist = await waitlist.DanhSachAsync(now);
        vm.WaitServices = await orderService.ListServiceOptionsAsync();
        return View(vm);
    }

    // GET: /Admin/Orders/WalkIn
    [HttpGet("WalkIn")]
    public async Task<IActionResult> WalkIn(
        int? serviceId = null, int? groomerId = null, DateOnly? date = null,
        PetSpecies petSpecies = PetSpecies.Cho, decimal weightKg = 5, CoatLength coat = CoatLength.Ngan)
    {
        var input = new AdminWalkInViewModel
        {
            ServiceId = serviceId ?? 0,
            GroomerId = groomerId,
            Date = date ?? DateOnly.FromDateTime(PawCare.Web.Services.BookingRules.Now().Date),
            PetSpecies = petSpecies,
            WeightKg = weightKg > 0 ? weightKg : 5,
            Coat = coat
        };
        var vm = await orderService.BuildWalkInFormAsync(input);
        return View(vm);
    }

    // POST: /Admin/Orders/WalkIn
    [HttpPost("WalkIn")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WalkIn(AdminWalkInViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var rebuilt = await orderService.BuildWalkInFormAsync(model);
            return View(rebuilt);
        }

        var result = await orderService.CreateWalkInAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField, result.Message);
            var rebuilt = await orderService.BuildWalkInFormAsync(model);
            return View(rebuilt);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.CreatedOrderId });
    }

    // ---------------------------------------------------------------- Bước 3: check-in từng bé, không đến, hoàn tiền

    // POST: /Admin/Orders/CheckInPet/5 — "Khách đã đến" cho một bé
    [HttpPost("CheckInPet/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckInPet(int id, int appointmentId)
    {
        var r = await huy.KhachDaDenAsync(id, appointmentId, BookingRules.Now());
        TempData[r.Ok ? "SuccessMessage" : "ErrorMessage"] = r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/Orders/UndoNoShow/5 — hoàn tác Không đến trong 24 giờ; gioMoi chỉ cần khi giờ cũ đã có lịch khác
    [HttpPost("UndoNoShow/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UndoNoShow(int id, string gioMoi)
    {
        DateTime? moi = null;
        if (!string.IsNullOrWhiteSpace(gioMoi))
        {
            if (!DateTime.TryParseExact(gioMoi, "yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var t))
            {
                TempData["ErrorMessage"] = "Giờ mới không hợp lệ.";
                return RedirectToAction(nameof(Details), new { id });
            }
            moi = t;
        }
        var r = await huy.HoanTacKhongDenAsync(id, moi, BookingRules.Now());
        TempData[r.Ok ? "SuccessMessage" : "ErrorMessage"] = r.Message;
        if (r.CanGioMoi) TempData["CanGioMoi"] = "1";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Admin/Orders/MarkRefunded/5 — sau khi hoàn tiền thủ công cho khách
    [HttpPost("MarkRefunded/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRefunded(int id)
    {
        var r = await huy.DaHoanTienAsync(id, BookingRules.Now());
        TempData[r.Ok ? "SuccessMessage" : "ErrorMessage"] = r.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // ---------------------------------------------------------------- Bước 3: kéo thả lịch (JSON)

    // POST: /Admin/Orders/MoveAppointment — kéo một khối lịch tới giờ / groomer khác
    [HttpPost("MoveAppointment")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveAppointment(int appointmentId, string start, int groomerId)
    {
        if (!DateTime.TryParseExact(start, "yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var t))
            return Json(new { ok = false, message = "Giờ không hợp lệ." });
        var r = await keoTha.DoiLichAsync(appointmentId, t, groomerId, BookingRules.Now());
        return Json(new { ok = r.Ok, message = r.Message, undo = r.Cu?.Select(DuaRa) });
    }

    // POST: /Admin/Orders/RestorePositions — nút "Hoàn tác" của toast: đặt lại các khối về vị trí cũ (kiểm tra lại đủ quy tắc)
    [HttpPost("RestorePositions")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestorePositions(string positions)
    {
        var list = new List<ViTriMoi>();
        foreach (var part in (positions ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            var f = part.Split('@');
            if (f.Length != 3 || !int.TryParse(f[0], out var aid) || !int.TryParse(f[2], out var gid)
                || !DateTime.TryParseExact(f[1], "yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var st))
                return Json(new { ok = false, message = "Dữ liệu hoàn tác không hợp lệ." });
            list.Add(new ViTriMoi(aid, st, gid));
        }
        var r = await keoTha.DatViTriAsync(list, BookingRules.Now());
        return Json(new { ok = r.Ok, message = r.Ok ? "Đã hoàn tác, lịch về chỗ cũ." : r.Message });
    }

    private static object DuaRa(ViTriMoi v) => new { id = v.AppointmentId, start = v.Start.ToString("yyyy-MM-ddTHH:mm"), groomerId = v.GroomerId };

    // ---------------------------------------------------------------- Bước 3: danh sách chờ tại quầy

    // GET: /Admin/Orders/WaitlistPets?phone= — bé trong hồ sơ của tài khoản theo số điện thoại
    [HttpGet("WaitlistPets")]
    public async Task<IActionResult> WaitlistPets(string phone) => Json(await waitlist.BeCuaSdtAsync(phone));

    [HttpPost("WaitlistAdd")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WaitlistAdd(WaitlistForm form, DateOnly? date)
    {
        var r = await waitlist.ThemAsync(form, BookingRules.Now());
        TempData[r.Ok ? "SuccessMessage" : "ErrorMessage"] = r.Message;
        return RedirectToAction(nameof(Schedule), new { date });
    }

    [HttpPost("WaitlistRemove/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WaitlistRemove(int id, DateOnly? date)
    {
        var r = await waitlist.XoaAsync(id);
        TempData[r.Ok ? "SuccessMessage" : "ErrorMessage"] = r.Message;
        return RedirectToAction(nameof(Schedule), new { date });
    }

    [HttpPost("WaitlistPlace/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WaitlistPlace(int id, string start, int groomerId)
    {
        if (!DateTime.TryParseExact(start, "yyyy-MM-ddTHH:mm", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var t))
        {
            TempData["ErrorMessage"] = "Khung giờ không hợp lệ.";
            return RedirectToAction(nameof(Schedule));
        }
        var r = await waitlist.XepVaoLichAsync(id, t, groomerId);
        TempData[r.Ok ? "SuccessMessage" : "ErrorMessage"] = r.Message;
        return RedirectToAction(nameof(Schedule), new { date = DateOnly.FromDateTime(t) });
    }
}
