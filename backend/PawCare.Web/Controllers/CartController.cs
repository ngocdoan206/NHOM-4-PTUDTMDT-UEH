using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

// Giỏ hàng (F09): phải đăng nhập. Mọi thao tác đổi dữ liệu đều là POST có chống giả mạo form.
[Authorize]
public class CartController(CartService cart) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Yêu cầu do JavaScript gửi (shop.js đặt tiêu đề này); form thường không có thì vẫn chuyển trang như cũ
    private bool IsFetch => Request.Headers["X-Requested-With"] == "fetch";

    public async Task<IActionResult> Index() => View(await cart.GetAsync(UserId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string returnUrl = null)
    {
        var result = await cart.AddAsync(UserId, productId, quantity);

        // Gửi bằng fetch (shop.js): trả JSON gồm kết quả, thông báo và số lượng trong giỏ để trang cập nhật mà không tải lại
        if (IsFetch)
        {
            Response.Headers.CacheControl = "no-store";
            return Json(new { ok = result.Ok, message = result.Message, count = await cart.CountAsync(UserId) });
        }

        Notify(result);
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var result = await cart.UpdateAsync(UserId, productId, quantity);
        if (IsFetch) return await CartJsonAsync(result, productId);

        Notify(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        var result = await cart.RemoveAsync(UserId, productId);
        if (IsFetch) return await CartJsonAsync(result, productId);

        Notify(result);
        return RedirectToAction(nameof(Index));
    }

    // Kết quả đổi số lượng hoặc xóa dòng cho shop-cart.js: số liệu mới của dòng và của cả giỏ, mọi con số do máy chủ tính
    private async Task<IActionResult> CartJsonAsync(CartResult result, int productId)
    {
        var vm = await cart.GetAsync(UserId);
        var line = vm.Lines.FirstOrDefault(l => l.ProductId == productId);
        Response.Headers.CacheControl = "no-store";
        return Json(new
        {
            ok = result.Ok,
            message = result.Message,
            quantity = line?.Quantity ?? 0,
            lineTotal = line?.LineTotal ?? 0m,
            subtotal = vm.Subtotal,
            diem = vm.GoiY.Diem,
            count = vm.Lines.Sum(l => l.Quantity),
            lines = vm.Lines.Count,
            hasProblem = vm.HasProblem
        });
    }

    // Đưa kết quả vào TempData để trang giỏ hiện thông báo
    private void Notify(CartResult r) => TempData[r.Ok ? "CartMessage" : "CartError"] = r.Message;
}
