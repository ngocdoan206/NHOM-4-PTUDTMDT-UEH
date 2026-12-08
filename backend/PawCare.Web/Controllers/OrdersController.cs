using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

// Đơn của tôi (F12): xem lịch sử, chi tiết và hủy đơn
[Authorize]
public class OrdersController(OrderService orders) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(OrderStatus? status) =>
        View(await orders.ListAsync(UserId, status));

    public async Task<IActionResult> Details(string code)
    {
        var vm = await orders.GetDetailAsync(UserId, code);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string code)
    {
        var r = await orders.CancelAsync(UserId, code);
        TempData[r.Ok ? "OrderMessage" : "OrderError"] = r.Message;
        return RedirectToAction(nameof(Details), new { code });
    }
}
