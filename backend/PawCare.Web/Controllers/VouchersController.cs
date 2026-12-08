using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F16: Admin xem danh sách, tạo mã mới và bật/tắt mã giảm giá
[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Vouchers")]
public class VouchersController(VoucherService vouchers) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var today = DateOnly.FromDateTime(BookingRules.Now());
        return View(await BuildAsync(new VoucherForm { StartDate = today, EndDate = today.AddDays(30) }));
    }

    [HttpPost("Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] VoucherForm form)
    {
        if (ModelState.IsValid)
        {
            var r = await vouchers.CreateAsync(form);
            if (r.Ok)
            {
                TempData["Success"] = r.Message;
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, r.Message);
        }
        return View("Index", await BuildAsync(form));
    }

    [HttpPost("Toggle/{id:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var r = await vouchers.ToggleAsync(id);
        TempData[r.Ok ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Index));
    }

    private async Task<VoucherAdminViewModel> BuildAsync(VoucherForm form) => new()
    {
        Vouchers = await vouchers.ListAsync(),
        Form = form,
        Now = BookingRules.Now()
    };
}
