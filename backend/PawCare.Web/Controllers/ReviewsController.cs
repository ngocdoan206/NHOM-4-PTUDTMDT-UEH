using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Gửi đánh giá dịch vụ/sản phẩm (F18). Điều kiện được đánh giá kiểm tra lại trong ReviewService.
[Authorize]
public class ReviewsController(ReviewService reviews) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReviewForm form, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await reviews.SubmitAsync(userId, form, cancellationToken);
        TempData[result.Ok ? "ReviewMessage" : "ReviewError"] = result.Message;

        // Quay về khối đánh giá của trang chi tiết mặt hàng
        var url = Url.Action("Details", "Products", new { id = form?.ProductId ?? 0 }) + "#danh-gia";
        return LocalRedirect(url);
    }
}
