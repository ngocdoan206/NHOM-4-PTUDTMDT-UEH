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
public class AdminOrdersController(IAdminOrderService orderService) : Controller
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
        return View(vm);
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
}