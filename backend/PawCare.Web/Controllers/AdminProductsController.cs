using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F13: Quản lý dịch vụ & sản phẩm — chỉ role Admin được phép truy cập
[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Products")]
public class AdminProductsController(IAdminCatalogService catalogService) : Controller
{
    // GET: /Admin/Products
    [HttpGet("")]
    public async Task<IActionResult> Index(ItemType? type, string keyword, string status = "all")
    {
        var vm = await catalogService.GetListAsync(type, keyword, status);
        return View(vm);
    }

    // GET: /Admin/Products/Create?type=DichVu
    [HttpGet("Create")]
    public async Task<IActionResult> Create(ItemType? type)
    {
        var vm = await catalogService.BuildFormAsync(null, type);
        return View("Form", vm);
    }

    // POST: /Admin/Products/Create
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminProductFormViewModel model)
    {
        // Xóa lỗi ModelState mặc định của ImageFile nếu chưa chọn (sẽ kiểm tra nghiệp vụ ở service)
        if (!ModelState.IsValid)
        {
            var fresh = await catalogService.BuildFormAsync(null, model.Type);
            model.Categories = fresh.Categories;
            model.SurchargeRules = fresh.SurchargeRules;
            return View("Form", model);
        }

        var result = await catalogService.SaveAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField, result.Message);
            var fresh = await catalogService.BuildFormAsync(null, model.Type);
            model.Categories = fresh.Categories;
            model.SurchargeRules = fresh.SurchargeRules;
            return View("Form", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Products/Edit/5
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await catalogService.BuildFormAsync(id);
        if (vm == null) return NotFound();
        return View("Form", vm);
    }

    // POST: /Admin/Products/Edit/5
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AdminProductFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            var fresh = await catalogService.BuildFormAsync(id);
            if (fresh == null) return NotFound();
            model.Categories = fresh.Categories;
            model.SurchargeRules = fresh.SurchargeRules;
            model.ExistingImageUrl = fresh.ExistingImageUrl;
            return View("Form", model);
        }

        var result = await catalogService.SaveAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(result.ErrorField, result.Message);
            var fresh = await catalogService.BuildFormAsync(id);
            if (fresh == null) return NotFound();
            model.Categories = fresh.Categories;
            model.SurchargeRules = fresh.SurchargeRules;
            model.ExistingImageUrl = fresh.ExistingImageUrl;
            return View("Form", model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Products/ToggleActive/5
    [HttpPost("ToggleActive/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var result = await catalogService.ToggleActiveAsync(id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // POST: /Admin/Products/Delete/5
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await catalogService.DeleteAsync(id);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}