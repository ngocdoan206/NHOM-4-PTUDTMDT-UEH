using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Lộ trình chăm sóc (F22): ai cũng dùng được, kể cả chưa đăng nhập
public class CareController(CareService care, IPetService petService) : Controller
{
    [HttpGet("/LoTrinh")]
    public async Task<IActionResult> Index(CareForm form, string go, string hs)
    {
        var dangNhap = User.Identity?.IsAuthenticated == true;
        var userId = dangNhap ? User.FindFirstValue(ClaimTypes.NameIdentifier) : null;
        var pets = dangNhap ? await petService.GetUserPetsAsync(userId) : new List<PetListItemViewModel>();

        // petId chỉ được giữ khi bé thuộc tài khoản đang đăng nhập, còn hoạt động và dữ liệu trên form khớp hồ sơ
        // (giá ở Đặt lịch tính theo hồ sơ nên phải trùng với giá trên mốc). Sai thì bỏ qua, không báo lỗi.
        if (form.PetId != null)
        {
            var pet = pets.FirstOrDefault(p => p.Id == form.PetId);
            var kg = decimal.TryParse(form.WeightText?.Trim().Replace(',', '.'), System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : -1m;
            if (pet == null || pet.Species != form.Species || pet.Coat != form.Coat || pet.WeightKg != kg) form.PetId = null;
        }

        ViewBag.Form = form;
        ViewBag.Pets = pets;
        // Bé từ hồ sơ có giống trống hoặc không có trong danh sách: để trống ô Giống kèm lời nhắc
        ViewBag.NhacGiong = hs == "1" && go == null;
        // Chưa bấm nút "Xem lộ trình" thì chỉ hiện form
        if (go == null) return View(new CareResultViewModel());
        var today = DateOnly.FromDateTime(BookingRules.Now());
        var result = await care.BuildAsync(form, today);
        if (result.Submitted && result.Errors.Count == 0 && result.FieldErrors.Count == 0)
            ViewBag.Map = CareMapLayout.Build(result.Milestones, result.StartDate, today);
        return View(result);
    }
}
