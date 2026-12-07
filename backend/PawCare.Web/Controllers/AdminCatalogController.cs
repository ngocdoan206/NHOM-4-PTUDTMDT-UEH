using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/SanPhamDichVu")]
public class AdminCatalogController(IAdminCatalogService catalogService) : Controller
{
    // GET: /Admin/SanPhamDichVu?tab=DichVu&search=...&categoryId=...&status=...
    [HttpGet("")]
    public async Task<IActionResult> Index(
        ItemType tab = ItemType.DichVu,
        string search = null,
        int? categoryId = null,
        string status = "all")
    {
        var vm = await catalogService.GetCatalogListAsync(tab, search, categoryId, status);
        return View(vm);
    }

    // GET: /Admin/SanPhamDichVu/Them?type=DichVu
    [HttpGet("Them")]
    public async Task<IActionResult> Create(ItemType type = ItemType.DichVu)
    {
        var vm = await catalogService.GetCreateFormAsync(type);
        return View("Form", vm);
    }

    // POST: /Admin/SanPhamDichVu/Them
    [HttpPost("Them")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminCatalogFormViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            await catalogService.PopulateCategoriesAsync(vm);
            return View("Form", vm);
        }

        var result = await catalogService.SaveItemAsync(vm);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Message);
            await catalogService.PopulateCategoriesAsync(vm);
            return View("Form", vm);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index), new { tab = vm.Type });
    }

    // GET: /Admin/SanPhamDichVu/Sua/5
    [HttpGet("Sua/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await catalogService.GetEditFormAsync(id);
        if (vm == null) return NotFound();

        return View("Form", vm);
    }

    // POST: /Admin/SanPhamDichVu/Sua/5
    [HttpPost("Sua/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminCatalogFormViewModel vm)
    {
        if (id != vm.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await catalogService.PopulateCategoriesAsync(vm);
            return View("Form", vm);
        }

        var result = await catalogService.SaveItemAsync(vm);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Message);
            await catalogService.PopulateCategoriesAsync(vm);
            return View("Form", vm);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index), new { tab = vm.Type });
    }

    // POST: /Admin/SanPhamDichVu/DoiTrangThai/5 (Ẩn hoặc hiện lại, không xóa cứng)
    [HttpPost("DoiTrangThai/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, ItemType tab = ItemType.DichVu)
    {
        var result = await catalogService.ToggleActiveStatusAsync(id);
        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Index), new { tab });
    }
}