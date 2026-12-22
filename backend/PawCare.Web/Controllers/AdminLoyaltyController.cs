using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Data;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Admin: xem sổ cái điểm của khách, điều chỉnh tay và thu hồi điểm của đơn bị hoàn tiền
[Authorize(Roles = SeedData.AdminRole)]
[Route("Admin/Diem")]
public class AdminLoyaltyController(LoyaltyService loyalty) : Controller
{
    private string NguoiLam => User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "admin";
    private string NguoiLamId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet("")]
    public async Task<IActionResult> Index(string q, string sort, string dir, string hang, int page = 1) =>
        View(await loyalty.TimKhachAsync(new AdminDiemQuery(q, sort, dir, hang, page)));

    [HttpGet("Khach/{userId}")]
    public async Task<IActionResult> Details(string userId)
    {
        var vm = await loyalty.ChiTietAsync(userId);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost("DieuChinh"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DieuChinh(string userId, int diem, string lyDo)
    {
        var r = await loyalty.DieuChinhAsync(userId, diem, lyDo, NguoiLam, NguoiLamId);
        TempData[r.Ok ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Details), new { userId });
    }

    [HttpPost("ThuHoi"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ThuHoi(string userId, string maDon, string lyDo, decimal? soTienTraLai)
    {
        var r = await loyalty.ThuHoiDonAsync(userId, maDon, lyDo, NguoiLam, soTienTraLai);
        TempData[r.Ok ? "Success" : "Error"] = r.Message;
        return RedirectToAction(nameof(Details), new { userId });
    }
}
