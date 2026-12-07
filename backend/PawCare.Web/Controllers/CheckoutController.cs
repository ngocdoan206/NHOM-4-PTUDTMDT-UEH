using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Đặt hàng sản phẩm (F10): phải đăng nhập
[Authorize]
public class CheckoutController(CheckoutService checkout) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var vm = await checkout.BuildPageAsync(UserId);
        return Guard(vm) ?? View(vm);
    }

    // Máy chủ tính phí giao và tổng tiền theo khu vực khách chọn; trang không gửi giá lên
    [HttpGet]
    public async Task<IActionResult> Fee(int zoneId)
    {
        var q = await checkout.QuoteAsync(UserId, zoneId);
        if (q == null) return NotFound();
        return Json(new { fee = q.Value.Fee, subtotal = q.Value.Subtotal, total = q.Value.Total });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Place(CheckoutForm form)
    {
        if (ModelState.IsValid)
        {
            var r = await checkout.PlaceAsync(UserId, form);
            if (r.Ok) return RedirectToAction(nameof(Done), new { code = r.Code });
            ModelState.AddModelError(string.Empty, r.Message);
        }
        var vm = await checkout.BuildPageAsync(UserId, form);
        return Guard(vm) ?? View("Index", vm);
    }

    // Trang đơn vừa đặt: chỉ chủ đơn xem được, người khác nhận 404
    public async Task<IActionResult> Done(string code)
    {
        var order = await checkout.GetOrderAsync(UserId, code);
        return order == null ? NotFound() : View(order);
    }

    // Giỏ trống hoặc có dòng lỗi thì quay về giỏ hàng
    private IActionResult Guard(CheckoutPageViewModel vm)
    {
        if (vm.Cart.Lines.Count == 0)
        {
            TempData["CartError"] = "Giỏ hàng của bạn đang trống.";
            return RedirectToAction("Index", "Cart");
        }
        if (vm.Cart.HasProblem)
        {
            TempData["CartError"] = "Vui lòng xử lý các sản phẩm báo lỗi trước khi đặt hàng.";
            return RedirectToAction("Index", "Cart");
        }
        return null;
    }
}
