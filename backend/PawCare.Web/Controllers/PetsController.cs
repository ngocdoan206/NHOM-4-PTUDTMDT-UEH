using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F03: hồ sơ bé. Mọi truy vấn lọc theo chủ tài khoản nên khách không xem hay sửa được bé của người khác.
[Authorize]
public class PetsController : Controller
{
    private readonly IPetService _petService;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(IPetService petService, UserManager<ApplicationUser> userManager, ApplicationDbContext db)
    {
        _db = db;
        _petService = petService;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;

    // Chỉ hiện bé chưa bị xóa, mới thêm xếp trước
    public async Task<IActionResult> Index()
    {
        return View(await _petService.GetUserPetsAsync(CurrentUserId));
    }

    public async Task<IActionResult> Create()
    {
        return View(await _petService.BuildCreateFormAsync());
    }

    // Thêm bé: chủ sở hữu lấy từ tài khoản đang đăng nhập, không nhận từ biểu mẫu
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            // Kiểm tra giới hạn và tạo bé dưới cùng một khóa (xem PetLimits.TaoCoGioiHanAsync)
            var gioiHan = await PetLimits.TaoCoGioiHanAsync(_db, CurrentUserId, () => _petService.CreateAsync(CurrentUserId, model));
            if (gioiHan == null)
            {
                TempData["SuccessMessage"] = $"Đã thêm hồ sơ cho bé {model.Name.Trim()}.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, gioiHan);
        }

        model.SuggestedBreeds = await _petService.GetSuggestedBreedsAsync();
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var model = await _petService.BuildEditFormAsync(id, CurrentUserId);
        if (model == null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            model.SuggestedBreeds = await _petService.GetSuggestedBreedsAsync();
            return View(model);
        }

        if (!await _petService.UpdateAsync(id, CurrentUserId, model))
            return NotFound();

        TempData["SuccessMessage"] = $"Đã cập nhật hồ sơ bé {model.Name.Trim()}.";
        return RedirectToAction(nameof(Index));
    }

    // Xóa mềm: lịch hẹn và phiếu kết quả cũ vẫn trỏ tới bé này
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetActiveOwnedPetAsync(id, CurrentUserId);
        if (pet == null || !await _petService.SoftDeleteAsync(id, CurrentUserId))
            return NotFound();

        TempData["SuccessMessage"] = $"Đã xóa hồ sơ bé {pet.Name}.";
        return RedirectToAction(nameof(Index));
    }
}
