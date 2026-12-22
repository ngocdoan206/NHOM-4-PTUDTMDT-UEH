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
        if (r.Ok)
        {
            // Thẻ thông báo cần từng số liệu riêng; TempData không chứa decimal nên đổi sang số nguyên (đồng)
            TempData["TvDoiDiem"] = diem;
            TempData["TvDoiMa"] = r.Voucher.Code;
            TempData["TvDoiGiam"] = (int)r.Voucher.Value;
            TempData["TvDoiTu"] = (int)r.Voucher.MinOrder;
        }
        else TempData["TvLoi"] = r.Message;
        return RedirectToAction(nameof(Index));
    }
}
