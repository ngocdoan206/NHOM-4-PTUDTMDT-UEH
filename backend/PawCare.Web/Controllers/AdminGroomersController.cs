using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Groomers")]
public class AdminGroomersController(IGroomerAdminService groomerService) : Controller
{
    // GET: /Admin/Groomers
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var list = await groomerService.GetAllGroomersAsync();
        return View(list);
    }

    // GET: /Admin/Groomers/Them
    [HttpGet("Them")]
    public async Task<IActionResult> Create()
    {
        var vm = await groomerService.GetCreateFormAsync();
        return View("Form", vm);
    }

    // POST: /Admin/Groomers/Them
    [HttpPost("Them")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminGroomerFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await groomerService.PopulateServicesAsync(vm);
            return View("Form", vm);
        }

        var result = await groomerService.SaveGroomerAsync(vm);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Message);
            await groomerService.PopulateServicesAsync(vm);
            return View("Form", vm);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Groomers/Sua/1
    [HttpGet("Sua/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await groomerService.GetEditFormAsync(id);
        if (vm == null) return NotFound();

        return View("Form", vm);
    }

    // POST: /Admin/Groomers/Sua/1
    [HttpPost("Sua/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminGroomerFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await groomerService.PopulateServicesAsync(vm);
            return View("Form", vm);
        }

        var result = await groomerService.SaveGroomerAsync(vm);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Message);
            await groomerService.PopulateServicesAsync(vm);
            return View("Form", vm);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Groomers/DoiTrangThai/1
    [HttpPost("DoiTrangThai/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var result = await groomerService.ToggleActiveAsync(id);
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Groomers/LichLamViec/1
    [HttpGet("LichLamViec/{id:int}")]
    public async Task<IActionResult> Schedule(int id)
    {
        var vm = await groomerService.GetSchedulePageAsync(id);
        if (vm == null) return NotFound();

        return View(vm);
    }

    // POST: /Admin/Groomers/LuuCaLam
    [HttpPost("LuuCaLam")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveShift(GroomerShiftInputDto input)
    {
        var result = await groomerService.SaveWeeklyShiftAsync(input);
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Schedule), new { id = input.GroomerId });
    }

    // POST: /Admin/Groomers/XoaCaLam
    [HttpPost("XoaCaLam")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteShift(int groomerId, DayOfWeek dayOfWeek)
    {
        var result = await groomerService.DeleteWeeklyShiftAsync(groomerId, dayOfWeek);
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Schedule), new { id = groomerId });
    }

    // POST: /Admin/Groomers/ThemNgayNghi
    [HttpPost("ThemNgayNghi")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddDayOff(GroomerDayOffInputDto input)
    {
        var result = await groomerService.AddDayOffAsync(input);
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Schedule), new { id = input.GroomerId });
    }

    // POST: /Admin/Groomers/XoaNgayNghi
    [HttpPost("XoaNgayNghi")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveDayOff(int groomerId, int dayOffId)
    {
        var result = await groomerService.RemoveDayOffAsync(groomerId, dayOffId);
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Schedule), new { id = groomerId });
    }
}