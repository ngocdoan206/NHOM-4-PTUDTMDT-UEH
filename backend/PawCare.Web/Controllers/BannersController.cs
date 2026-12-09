using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F19: Admin quản lý banner trang chủ (danh sách, tạo, sửa, bật/tắt)
[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Banners")]
public class BannersController(ApplicationDbContext db, IWebHostEnvironment env) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var now = BookingRules.Now();
        var banners = await db.Banners.AsNoTracking()
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Id)
            .ToListAsync();
        var rows = banners.Select(b =>
        {
            var label = !b.IsActive ? "Đã tắt"
                : b.EndAt != null && b.EndAt <= now ? "Hết hạn"
                : b.StartAt != null && b.StartAt > now ? "Chưa đến ngày"
                : "Đang hiện";
            return new BannerRowViewModel { Banner = b, StatusLabel = label, IsShowing = label == "Đang hiện" };
        }).ToList();
        return View(rows);
    }

    [HttpGet("Create")]
    public IActionResult Create() => View("Form", new BannerForm());

    [HttpPost("Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BannerForm form)
    {
        CheckImageExists(form);
        if (!ModelState.IsValid) return View("Form", form);

        var banner = new Banner { IsActive = true };
        form.ApplyTo(banner);
        db.Banners.Add(banner);
        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Đã tạo banner \"{banner.Title}\".";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var banner = await db.Banners.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        if (banner == null) return NotFound();
        return View("Form", BannerForm.From(banner));
    }

    [HttpPost("Edit/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BannerForm form)
    {
        var banner = await db.Banners.FindAsync(id);
        if (banner == null) return NotFound();

        form.Id = id;
        CheckImageExists(form);
        if (!ModelState.IsValid) return View("Form", form);

        form.ApplyTo(banner);
        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Đã cập nhật banner \"{banner.Title}\".";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Toggle/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var banner = await db.Banners.FindAsync(id);
        if (banner == null) return NotFound();
        banner.IsActive = !banner.IsActive;
        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = banner.IsActive ? $"Đã bật banner \"{banner.Title}\"." : $"Đã tắt banner \"{banner.Title}\".";
        return RedirectToAction(nameof(Index));
    }

    // Ảnh phải là file có thật trong wwwroot (chặn cả đường dẫn thoát ra ngoài wwwroot như /../)
    private void CheckImageExists(BannerForm form)
    {
        if (string.IsNullOrWhiteSpace(form.ImageUrl) || ModelState[nameof(BannerForm.ImageUrl)]?.Errors.Count > 0) return;

        var root = Path.GetFullPath(env.WebRootPath);
        var fullPath = Path.GetFullPath(Path.Combine(root, form.ImageUrl.Trim().TrimStart('/')));
        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(fullPath))
            ModelState.AddModelError(nameof(BannerForm.ImageUrl), "Không tìm thấy ảnh này trong wwwroot, ví dụ đúng: /images/pages/banner-trangchu.jpg.");
    }
}
