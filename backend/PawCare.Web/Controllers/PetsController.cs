using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F03: Quản lý hồ sơ bé (/Pets) — bắt buộc đăng nhập
[Authorize]
[Route("Pets")]
public class PetsController(IPetService petService, UserManager<ApplicationUser> userManager) : Controller
{
    private string CurrentUserId => userManager.GetUserId(User);

    // GET: /Pets
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var pets = await petService.GetUserPetsAsync(CurrentUserId);
        return View(pets);
    }

    // GET: /Pets/Create
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        var vm = await petService.BuildCreateFormAsync();
        return View("Form", vm);
    }

    // POST: /Pets/Create
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.SuggestedBreeds = await petService.GetSuggestedBreedsAsync();
            return View("Form", model);
        }

        await petService.CreateAsync(CurrentUserId, model);
        TempData["SuccessMessage"] = $"Đã thêm hồ sơ bé {model.Name.Trim()} thành công.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Pets/Edit/5
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var vm = await petService.BuildEditFormAsync(id, CurrentUserId);
        if (vm == null)
            return NotFound(); // Trả về 404 nếu hồ sơ không tồn tại, đã ẩn hoặc thuộc tài khoản khác

        return View("Form", vm);
    }

    // POST: /Pets/Edit/5
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.SuggestedBreeds = await petService.GetSuggestedBreedsAsync();
            return View("Form", model);
        }

        bool updated = await petService.UpdateAsync(id, CurrentUserId, model);
        if (!updated)
            return NotFound();

        TempData["SuccessMessage"] = $"Đã cập nhật thông tin bé {model.Name.Trim()}.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Pets/Delete/5
    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await petService.SoftDeleteAsync(id, CurrentUserId);
        if (!deleted)
            return NotFound();

        TempData["SuccessMessage"] = "Đã xóa hồ sơ bé khỏi danh sách (lịch sử chăm sóc vẫn được lưu giữ).";
        return RedirectToAction(nameof(Index));
    }
}