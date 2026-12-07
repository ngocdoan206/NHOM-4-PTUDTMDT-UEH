using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;

namespace PawCare.Web.ViewComponents;

// Số món trong giỏ trên header, đọc từ CSDL; chưa đăng nhập thì không hiện
public class CartCountViewComponent(CartService cart) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Content(string.Empty);
        return View(await cart.CountAsync(userId));
    }
}
