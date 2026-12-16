using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

// Trang Thành viên: hạng, điểm, quyền lợi và đổi điểm lấy voucher
[Authorize]
public class ThanhVienController(LoyaltyService loyalty) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await loyalty.BuildPageAsync(UserId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiDiem(int diem)
    {
        var r = await loyalty.DoiDiemAsync(UserId, diem);
        TempData[r.Ok ? "TvThongBao" : "TvLoi"] = r.Message;
        return RedirectToAction(nameof(Index));
    }
}
