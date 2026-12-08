using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Lộ trình chăm sóc (F22): ai cũng dùng được, kể cả chưa đăng nhập
public class CareController(CareService care) : Controller
{
    [HttpGet("/LoTrinh")]
    public async Task<IActionResult> Index(CareForm form, string go)
    {
        ViewBag.Form = form;
        // Chưa bấm nút "Xem lộ trình" thì chỉ hiện form
        if (go == null) return View(new CareResultViewModel());
        var today = DateOnly.FromDateTime(BookingRules.Now());
        return View(await care.BuildAsync(form, today));
    }
}
