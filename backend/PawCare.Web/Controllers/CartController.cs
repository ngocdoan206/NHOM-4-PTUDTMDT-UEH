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

    public async Task<IActionResult> Index() => View(await cart.GetAsync(UserId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1, string returnUrl = null)
    {
        Notify(await cart.AddAsync(UserId, productId, quantity));
        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        Notify(await cart.UpdateAsync(UserId, productId, quantity));
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        Notify(await cart.RemoveAsync(UserId, productId));
        return RedirectToAction(nameof(Index));
    }

    // Đưa kết quả vào TempData để trang giỏ hiện thông báo
    private void Notify(CartResult r) => TempData[r.Ok ? "CartMessage" : "CartError"] = r.Message;
}
