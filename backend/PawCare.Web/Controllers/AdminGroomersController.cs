using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F14: Quản lý Groomer & lịch làm việc — chỉ role Admin được truy cập
[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Groomers")]
public class AdminGroomersController(IGroomerAdminService groomerService) : Controller
{
    // GET: /Admin/Groomers
    [HttpGet("")]
    public async Task<IActionResult> Index(string keyword, string status = "all")
    {
        var vm = await groomerService.GetListAsync(keyword, status);
        return View(vm);
    }

    // GET: /Admin/Groomers/Create
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var vm = await groomerService.BuildFormAsync(null);
        return View("Form", vm);
    }

    // POST: /Admin/Groomers/Create
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminGroomerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var fresh = await groomerService.BuildFormAsync(null);
            model.AvailableServices = fresh.AvailableServices;
            return View("Form", model);
        }

        var result = await groomerService.SaveGroomerAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField, result.Message);
            var fresh = await groomerService.BuildFormAsync(null);
            model.AvailableServices = fresh.AvailableServices;
            return View("Form", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Groomers/Edit/5
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await groomerService.BuildFormAsync(id);
        if (vm == null) return NotFound();
        return View("Form", vm);
    }

    // POST: /Admin/Groomers/Edit/5
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminGroomerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            var fresh = await groomerService.BuildFormAsync(id);
            if (fresh == null) return NotFound();
            model.AvailableServices = fresh.AvailableServices;
            return View("Form", model);
        }

        var result = await groomerService.SaveGroomerAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField, result.Message);
            var fresh = await groomerService.BuildFormAsync(id);
            if (fresh == null) return NotFound();
            model.AvailableServices = fresh.AvailableServices;
            return View("Form", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Groomers/ToggleActive/5
    [HttpPost("ToggleActive/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var result = await groomerService.ToggleActiveAsync(id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Groomers/Schedule/5
    [HttpGet("Schedule/{id:int}")]
    public async Task<IActionResult> Schedule(int id)
    {
        var vm = await groomerService.GetScheduleAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    // POST: /Admin/Groomers/SaveShifts/5
    [HttpPost("SaveShifts/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveShifts(int id, List<WorkShiftDayInput> weeklyShifts)
    {
        var result = await groomerService.SaveWeeklyShiftsAsync(id, weeklyShifts);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Schedule), new { id });
    }

    // POST: /Admin/Groomers/AddDayOff/5
    [HttpPost("AddDayOff/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDayOff(int id, DateOnly newDayOffDate, string newDayOffReason)
    {
        var result = await groomerService.AddDayOffAsync(id, newDayOffDate, newDayOffReason);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Schedule), new { id });
    }

    // POST: /Admin/Groomers/RemoveDayOff/5
    [HttpPost("RemoveDayOff/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDayOff(int id, int dayOffId)
    {
        var result = await groomerService.RemoveDayOffAsync(id, dayOffId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Schedule), new { id });
    }
}