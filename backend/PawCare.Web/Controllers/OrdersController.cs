using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

// Đơn của tôi (F12): xem lịch sử, chi tiết và hủy đơn
[Authorize]
public class OrdersController(OrderService orders, ReviewService reviews) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(OrderStatus? status) =>
        View(await orders.ListAsync(UserId, status));

    public async Task<IActionResult> Details(string code)
    {
        var vm = await orders.GetDetailAsync(UserId, code);
        if (vm == null) return NotFound();
        // F18: đánh dấu mặt hàng đã đánh giá cho đơn này để trang hiện "Đã đánh giá"
        vm.ReviewedProductIds = await reviews.GetReviewedProductIdsAsync(UserId, vm.Order.Id);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string code)
    {
        var r = await orders.CancelAsync(UserId, code);
        TempData[r.Ok ? "OrderMessage" : "OrderError"] = r.Message;
        return RedirectToAction(nameof(Details), new { code });
    }
}
