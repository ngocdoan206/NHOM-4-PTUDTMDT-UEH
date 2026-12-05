using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

[Authorize]
public class CartController(ICartService cartService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return View(await cartService.GetCartAsync(userId, cancellationToken));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await cartService.AddProductAsync(userId, productId, quantity, cancellationToken);
        TempData[result.Succeeded ? "CartSuccess" : "CartError"] = result.Message;

        return RedirectToAction(result.Succeeded ? nameof(Index) : "Details", result.Succeeded ? null : "Products",
            result.Succeeded ? null : new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int cartItemId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await cartService.RemoveItemAsync(userId, cartItemId, cancellationToken);
        TempData["CartSuccess"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }
}
