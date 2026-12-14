using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Controllers;

// F03: hồ sơ bé. Mọi truy vấn lọc theo chủ tài khoản nên khách không xem hay sửa được bé của người khác.
[Authorize]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;

    // Chỉ hiện bé chưa bị xóa, mới thêm xếp trước
    public async Task<IActionResult> Index()
    {
        var pets = await _db.Pets
            .Where(p => p.OwnerId == CurrentUserId && p.IsActive)
            .OrderByDescending(p => p.Id)
            .ToListAsync();
        return View(pets);
    }

    public IActionResult Create()
    {
        return View(new Pet { Species = PetSpecies.Cho, Coat = CoatLength.Ngan });
    }

    // Thêm bé: chủ sở hữu lấy từ tài khoản đang đăng nhập, không nhận từ biểu mẫu
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet pet)
    {
        ModelState.Remove(nameof(Pet.OwnerId));
        ModelState.Remove(nameof(Pet.Owner));
        ValidatePetBusinessRules(pet);

        if (!ModelState.IsValid)
            return View(pet);

        pet.OwnerId = CurrentUserId;
        pet.IsActive = true;
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã thêm hồ sơ cho bé {pet.Name}.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _db.Pets
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == CurrentUserId && p.IsActive);

        if (pet == null)
            return NotFound();

        return View(pet);
    }

    // Chỉ chép các trường được phép sửa sang bản ghi đang có
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pet form)
    {
        if (id != form.Id)
            return NotFound();

        var pet = await _db.Pets
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == CurrentUserId && p.IsActive);

        if (pet == null)
            return NotFound();

        ModelState.Remove(nameof(Pet.OwnerId));
        ModelState.Remove(nameof(Pet.Owner));
        ValidatePetBusinessRules(form);

        if (!ModelState.IsValid)
            return View(form);

        pet.Name = form.Name.Trim();
        pet.Species = form.Species;
        pet.Breed = string.IsNullOrWhiteSpace(form.Breed) ? null : form.Breed.Trim();
        pet.WeightKg = form.WeightKg;
        pet.Coat = form.Coat;
        pet.BirthDate = form.BirthDate;
        pet.Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();

        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã cập nhật hồ sơ bé {pet.Name}.";
        return RedirectToAction(nameof(Index));
    }

    // Xóa mềm: lịch hẹn và phiếu kết quả cũ vẫn trỏ tới bé này
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _db.Pets
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == CurrentUserId && p.IsActive);

        if (pet == null)
            return NotFound();

        pet.IsActive = false;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã xóa hồ sơ bé {pet.Name}.";
        return RedirectToAction(nameof(Index));
    }

    // Quy tắc nhập: có tên, cân nặng 1–70 kg, ngày sinh không ở tương lai
    private void ValidatePetBusinessRules(Pet pet)
    {
        if (string.IsNullOrWhiteSpace(pet.Name))
            ModelState.AddModelError(nameof(Pet.Name), "Vui lòng nhập tên thú cưng.");

        if (pet.WeightKg < 1m || pet.WeightKg > 70m)
            ModelState.AddModelError(nameof(Pet.WeightKg), "Cân nặng phải từ 1 kg đến 70 kg.");

        if (pet.BirthDate.HasValue && pet.BirthDate.Value > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(Pet.BirthDate), "Ngày sinh không được ở tương lai.");
    }
}
