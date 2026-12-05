using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;

namespace PawCare.Web.ViewComponents;

// Số lượng hiển thị trên biểu tượng giỏ hàng ở header (Quy định F09: giỏ lưu trên máy chủ theo tài khoản).
// Khách chưa đăng nhập không có giỏ nên hiển thị 0.
public class CartCountViewComponent(ApplicationDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var userId = UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var count = 0;
        if (userId != null)
        {
            count = await db.CartItems
                .Where(c => c.UserId == userId)
                .SumAsync(c => (int?)c.Quantity) ?? 0;
        }
        return View(count);
    }
}
