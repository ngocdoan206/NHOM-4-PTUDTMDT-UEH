using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Lộ trình chăm sóc (F22): ai cũng dùng được, kể cả chưa đăng nhập
public class CareController(CareService care, IPetService petService) : Controller
{
    [HttpGet("/LoTrinh")]
    public async Task<IActionResult> Index(CareForm form, string go)
    {
        ViewBag.Form = form;
        // Khách đã đăng nhập được chọn nhanh thông tin từ hồ sơ bé
        ViewBag.Pets = User.Identity?.IsAuthenticated == true
            ? await petService.GetUserPetsAsync(User.FindFirstValue(ClaimTypes.NameIdentifier))
            : new List<PetListItemViewModel>();
        // Chưa bấm nút "Xem lộ trình" thì chỉ hiện form
        if (go == null) return View(new CareResultViewModel());
        var today = DateOnly.FromDateTime(BookingRules.Now());
        var result = await care.BuildAsync(form, today);
        if (result.Submitted && result.Errors.Count == 0)
            ViewBag.Map = CareMapLayout.Build(result.Milestones, result.StartDate, today);
        return View(result);
    }
}
