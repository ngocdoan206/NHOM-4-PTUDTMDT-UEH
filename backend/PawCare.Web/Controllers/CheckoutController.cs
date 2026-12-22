using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Đặt hàng sản phẩm (F10): phải đăng nhập
[Authorize]
public class CheckoutController(CheckoutService checkout, VnPayService vnPay) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index()
    {
        var vm = await checkout.BuildPageAsync(UserId);
        return Guard(vm) ?? View(vm);
    }

    // Máy chủ tính phí giao, giảm giá (F16) và tổng tiền theo khu vực và mã khách chọn; trang không gửi giá lên
    [HttpGet]
    public async Task<IActionResult> Fee(int zoneId, string voucherCode, FulfillmentMethod method = FulfillmentMethod.GiaoTanNoi)
    {
        var q = await checkout.QuoteAsync(UserId, zoneId, voucherCode, method);
        Response.Headers.CacheControl = "no-store";
        return Json(new
        {
            fee = q.Fee, subtotal = q.Subtotal, discount = q.Discount, total = q.Total,
            voucherOk = q.VoucherOk, voucherMessage = q.VoucherMessage,
            feeGoc = q.FeeGoc, diem = q.GoiY.Diem
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Place(CheckoutForm form)
    {
        // Chưa cài khóa VNPay thì không cho tạo đơn VNPay (trang đã ẩn lựa chọn này, đây là chốt chặn phía máy chủ)
        if (form.PaymentMethod == PaymentMethod.VNPay && !vnPay.IsConfigured)
            ModelState.AddModelError(string.Empty, "Thanh toán VNPay tạm thời chưa khả dụng. Vui lòng chọn COD.");

        // Lấy tại tiệm: không cần địa chỉ và khu vực nên bỏ lỗi của hai ô này (khóa ModelState có thể kèm tiền tố "form.")
        if (form.FulfillmentMethod == FulfillmentMethod.LayTaiTiem)
        {
            foreach (var key in ModelState.Keys
                         .Where(k => k.EndsWith(nameof(CheckoutForm.ShippingAddress), StringComparison.OrdinalIgnoreCase)
                                  || k.EndsWith(nameof(CheckoutForm.ShippingZoneId), StringComparison.OrdinalIgnoreCase))
                         .ToList())
            {
                ModelState.Remove(key);
            }
        }

        if (ModelState.IsValid)
        {
            var r = await checkout.PlaceAsync(UserId, form);
            if (r.Ok) return RedirectToAction(nameof(Done), new { code = r.Code });
            ModelState.AddModelError(string.Empty, r.Message);
        }
        var vm = await checkout.BuildPageAsync(UserId, form);
        return Guard(vm) ?? View("Index", vm);
    }

        // Trang đơn vừa đặt dùng chung với chi tiết đơn (F12)
    public IActionResult Done(string code) =>
        RedirectToAction("Details", "Orders", new { code });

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
