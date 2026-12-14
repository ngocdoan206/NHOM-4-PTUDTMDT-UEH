using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;

namespace PawCare.Web.Controllers;

// Đăng nhập nhanh bằng hộp thoại nổi (khi khách bấm "Thêm vào giỏ" lúc chưa đăng nhập, hoặc ở trang Thanh toán).
// Chỉ trả JSON; trang đăng nhập đầy đủ vẫn là AccountController. Cách kiểm tra mật khẩu giống trang đăng nhập đó.
public class DangNhapNhanhController(SignInManager<ApplicationUser> signInManager) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(string email, string password)
    {
        Response.Headers.CacheControl = "no-store";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return Json(new { ok = false, message = "Vui lòng nhập email và mật khẩu." });

        var result = await signInManager.PasswordSignInAsync(email.Trim(), password, isPersistent: false, lockoutOnFailure: false);
        if (result.Succeeded) return Json(new { ok = true });

        if (result.IsNotAllowed)
            return Json(new { ok = false, message = "Tài khoản chưa được phép đăng nhập." });

        return Json(new { ok = false, message = "Email hoặc mật khẩu không đúng." });
    }
}
