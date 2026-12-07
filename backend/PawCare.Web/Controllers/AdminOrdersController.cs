using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Orders")]
public class AdminOrdersController(IAdminOrderService adminOrderService, ApplicationDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] AdminOrderFilterViewModel filter)
    {
        var vm = await adminOrderService.GetOrdersAsync(filter ?? new AdminOrderFilterViewModel());
        return View(vm);
    }

    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await adminOrderService.GetOrderDetailAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpPost("AdvanceStatus")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceStatus(int orderId, string targetStatus)
    {
        var result = await adminOrderService.AdvanceAppointmentStatusAsync(orderId, targetStatus);
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost("AdvanceDelivery")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdvanceDelivery(int orderId, string targetStatus)
    {
        var result = await adminOrderService.AdvanceProductDeliveryAsync(orderId, targetStatus);
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost("MarkNoShow")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkNoShow(int orderId)
    {
        var result = await adminOrderService.MarkNoShowAsync(orderId);
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost("Cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int orderId, string cancelReason)
    {
        var result = await adminOrderService.CancelOrderByAdminAsync(orderId, cancelReason);
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = orderId });
    }

    [HttpPost("AdjustPrice")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustPrice(CheckInPriceAdjustmentDto dto)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ giá mới và lý do điều chỉnh.";
            return RedirectToAction(nameof(Details), new { id = dto.OrderId });
        }

        var result = await adminOrderService.ApplyOrProposeCheckInPriceAsync(dto);
        if (result.Success) TempData["SuccessMessage"] = result.Message;
        else TempData["ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = dto.OrderId });
    }

    [HttpGet("Schedule")]
    public async Task<IActionResult> Schedule(string viewMode = "day", DateOnly? date = null)
    {
        var vm = await adminOrderService.GetScheduleBoardAsync(viewMode, date ?? DateOnly.FromDateTime(DateTime.Today));
        return View(vm);
    }

    [HttpGet("WalkIn")]
    public async Task<IActionResult> WalkIn()
    {
        await PopulateWalkInDropdownsAsync();
        return View(new WalkInBookingViewModel());
    }

    [HttpGet("WalkInSlots")]
    public async Task<IActionResult> WalkInSlots(int serviceId, int? groomerId, DateOnly date)
    {
        var slots = await adminOrderService.GetWalkInAvailableSlotsAsync(serviceId, groomerId, date);
        return Ok(slots.Select(s => s.ToString("HH:mm")));
    }

    [HttpPost("WalkIn")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> WalkIn(WalkInBookingViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateWalkInDropdownsAsync();
            return View(vm);
        }

        var result = await adminOrderService.CreateWalkInAppointmentAsync(vm);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await PopulateWalkInDropdownsAsync();
            return View(vm);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.OrderId });
    }

    private async Task PopulateWalkInDropdownsAsync()
    {
        var services = await db.Products.AsNoTracking()
            .Where(p => p.Type == ItemType.DichVu && p.IsActive)
            .OrderBy(p => p.Id)
            .ToListAsync();

        var groomers = await db.Groomers.AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.Id)
            .ToListAsync();

        ViewBag.Services = services.Select(s => new SelectListItem
        {
            Value = s.Id.ToString(),
            Text = $"{s.Name} ({s.DurationMinutes ?? 60} phút – {s.CurrentPrice(DateTime.Now):N0} ₫)"
        }).ToList();

        ViewBag.Groomers = groomers.Select(g => new SelectListItem
        {
            Value = g.Id.ToString(),
            Text = g.Name
        }).ToList();
    }
}