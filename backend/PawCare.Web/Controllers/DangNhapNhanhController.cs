using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

// Đăng nhập nhanh bằng hộp thoại nổi (khi khách bấm "Thêm vào giỏ" lúc chưa đăng nhập, hoặc ở trang Thanh toán).
// Chỉ trả JSON; trang đăng nhập đầy đủ vẫn là AccountController. Cách kiểm tra mật khẩu giống trang đăng nhập đó.
public class DangNhapNhanhController(SignInManager<ApplicationUser> signInManager, KhoaDangNhap khoa) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(string email, string password)
    {
        Response.Headers.CacheControl = "no-store";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return Json(new { ok = false, message = "Vui lòng nhập email và mật khẩu." });

        var ketQua = await khoa.KiemTraAsync(email.Trim(), password);
        if (ketQua.BiKhoa) return TraLoiBiKhoa(ketQua.SoPhutConLai);
        if (!ketQua.Dung) return Json(new { ok = false, message = "Email hoặc mật khẩu không đúng." });

        var result = await signInManager.PasswordSignInAsync(ketQua.User, password, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded) return Json(new { ok = true });
        if (result.IsLockedOut) return TraLoiBiKhoa((await khoa.BiKhoaAsync(ketQua.User)).SoPhutConLai);

        // Đúng mật khẩu nhưng chưa xác thực email
        return Json(new { ok = false, message = "Tài khoản chưa được phép đăng nhập." });
    }

    private JsonResult TraLoiBiKhoa(int soPhut) => Json(new { ok = false, message = KhoaDangNhap.ThongBao(soPhut) });
}
