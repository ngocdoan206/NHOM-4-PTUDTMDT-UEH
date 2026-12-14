using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Controllers;

public class AccountController : Controller
{
    // Thông báo chung cho mọi trường hợp không lấy được tài khoản chờ xác thực,
    // để không tiết lộ email nào đã tồn tại hay đã xác thực.
    private const string ThongBaoMaKhongHopLe = "Mã xác thực không đúng hoặc đã hết hạn. Vui lòng gửi lại mã.";
    private const string ThongBaoGuiLaiChung = "Nếu email này đang chờ xác thực, mã mới đã được gửi tới hộp thư.";
    private const string ThongBaoDoiEmailLoi = "Không thể dùng email này. Vui lòng kiểm tra lại hoặc nhập email khác.";

    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly EmailOtpService _otp;
    private readonly KhoaDangNhap _khoa;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        EmailOtpService otp,
        KhoaDangNhap khoa)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _otp = otp;
        _khoa = khoa;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            // Admin đã đăng nhập thì vào thẳng trang quản trị
            if (User.IsInRole("Admin"))
            {
                return Redirect("/Admin");
            }
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginInputModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInputModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Chỉ so mật khẩu, chưa xét xác thực email. (CheckPasswordSignInAsync không dùng được ở đây:
        // với RequireConfirmedAccount nó trả về NotAllowed trước khi so mật khẩu.)
        // Sai mật khẩu thì không lộ trạng thái tài khoản. Sai 5 lần thì tạm khóa.
        var ketQua = await _khoa.KiemTraAsync(model.Email, model.Password);
        if (ketQua.BiKhoa)
        {
            return LoiBiKhoa(model, ketQua.SoPhutConLai);
        }
        if (!ketQua.Dung)
        {
            return LoiDangNhapChung(model);
        }
        var user = ketQua.User;

        // Đúng mật khẩu nhưng chưa xác thực email: gửi mã (có tính giới hạn) rồi chuyển sang trang nhập mã
        if (!user.EmailConfirmed)
        {
            HttpContext.Session.SetString(EmailOtpService.KhoaPhienEmail, user.Email);
            var guiMa = await _otp.GuiMaMoiAsync(user);
            DatThongBaoGui(guiMa);
            return RedirectToAction(nameof(XacThucEmail), new { returnUrl });
        }

        // Đã xác thực và đúng mật khẩu: đăng nhập bình thường (kiểm tra mật khẩu lần nữa bên trong PasswordSignInAsync)
        var dangNhap = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (dangNhap.IsLockedOut)
        {
            return LoiBiKhoa(model, (await _khoa.BiKhoaAsync(user)).SoPhutConLai);
        }
        if (!dangNhap.Succeeded)
        {
            return LoiDangNhapChung(model);
        }

        bool isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            // Admin chỉ quay lại đúng trang quản trị đang mở dở; các địa chỉ khác (trang chủ, Đặt lịch...) đều vào trang quản trị
            if (!isAdmin || returnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
            {
                return LocalRedirect(returnUrl);
            }
        }

        if (isAdmin)
        {
            return Redirect("/Admin");
        }

        return RedirectToAction("Index", "Home");
    }

    // Không nói rõ sai email hay sai mật khẩu; hiện ngay dưới ô mật khẩu, email đã nhập được giữ lại
    private IActionResult LoiDangNhapChung(LoginInputModel model)
    {
        ModelState.AddModelError(nameof(LoginInputModel.Password), "Email hoặc mật khẩu chưa đúng.");
        return View(model);
    }

    private IActionResult LoiBiKhoa(LoginInputModel model, int soPhut)
    {
        ModelState.AddModelError(nameof(LoginInputModel.Password), KhoaDangNhap.ThongBao(soPhut));
        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult XacThucEmail(string returnUrl = null)
    {
        var email = HttpContext.Session.GetString(EmailOtpService.KhoaPhienEmail);
        if (string.IsNullOrEmpty(email))
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var model = new XacThucEmailViewModel
        {
            Email = email,
            ReturnUrl = returnUrl,
            // Giây chờ trước khi được gửi lại: lấy từ lần gửi trước (nếu bị chặn), mặc định 60 giây
            GiayCho = TempData["GiayCho"] as int? ?? (int)EmailOtpService.ChoGiuaHaiLanGui.TotalSeconds
        };
        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacThucEmail(XacThucEmailViewModel model)
    {
        var email = HttpContext.Session.GetString(EmailOtpService.KhoaPhienEmail);
        if (string.IsNullOrEmpty(email))
        {
            return RedirectToAction(nameof(Login), new { returnUrl = model.ReturnUrl });
        }

        model.Email = email;
        model.GiayCho = (int)EmailOtpService.ChoGiuaHaiLanGui.TotalSeconds;

        if (!Regex.IsMatch(model.Code ?? "", @"^\d{6}$"))
        {
            ModelState.AddModelError(nameof(model.Code), "Vui lòng nhập đủ 6 chữ số.");
            return View(model);
        }

        var user = await TaiTaiKhoanChoXacThucAsync();
        if (user == null)
        {
            ModelState.AddModelError(nameof(model.Code), ThongBaoMaKhongHopLe);
            return View(model);
        }

        var ketQua = await _otp.XacNhanAsync(user, model.Code);
        if (!ketQua.ThanhCong)
        {
            ModelState.AddModelError(nameof(model.Code), ketQua.ThongBao);
            return View(model);
        }

        user.EmailConfirmed = true;
        await _userManager.UpdateAsync(user);
        HttpContext.Session.Remove(EmailOtpService.KhoaPhienEmail);

        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["ThongBao"] = "Đã xác thực email. Chào mừng bạn đến với PawCare!";

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuiLaiMaXacThuc(string returnUrl = null)
    {
        var email = HttpContext.Session.GetString(EmailOtpService.KhoaPhienEmail);
        if (string.IsNullOrEmpty(email))
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var user = await TaiTaiKhoanChoXacThucAsync();
        if (user == null)
        {
            // Trả lời giống như gửi thành công để không lộ tài khoản
            TempData["ThongBao"] = ThongBaoGuiLaiChung;
            return RedirectToAction(nameof(XacThucEmail), new { returnUrl });
        }

        DatThongBaoGui(await _otp.GuiMaMoiAsync(user));
        return RedirectToAction(nameof(XacThucEmail), new { returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiEmailXacThuc(string newEmail, string returnUrl = null)
    {
        var email = HttpContext.Session.GetString(EmailOtpService.KhoaPhienEmail);
        if (string.IsNullOrEmpty(email))
        {
            return RedirectToAction(nameof(Login), new { returnUrl });
        }

        var user = await TaiTaiKhoanChoXacThucAsync();
        var emailMoi = (newEmail ?? "").Trim();

        // Email trùng và email sai định dạng dùng cùng một câu, không tiết lộ email nào đã tồn tại
        bool hopLe = new EmailAddressAttribute().IsValid(emailMoi);
        if (user == null || !hopLe || await _userManager.FindByEmailAsync(emailMoi) != null)
        {
            TempData["LoiGui"] = ThongBaoDoiEmailLoi;
            return RedirectToAction(nameof(XacThucEmail), new { returnUrl });
        }

        await _userManager.SetEmailAsync(user, emailMoi);
        await _userManager.SetUserNameAsync(user, emailMoi);
        await _userManager.UpdateAsync(user);

        // Mã gửi tới email cũ không còn dùng được nữa
        await _otp.VoHieuHoaMaHienCoAsync(user.Id);
        HttpContext.Session.SetString(EmailOtpService.KhoaPhienEmail, emailMoi);

        DatThongBaoGui(await _otp.GuiMaMoiAsync(user));
        return RedirectToAction(nameof(XacThucEmail), new { returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToAction("Index", "Home");
    }

    // Tài khoản đang chờ xác thực theo email lưu trong Session; null nếu không tồn tại hoặc đã xác thực
    private async Task<ApplicationUser> TaiTaiKhoanChoXacThucAsync()
    {
        var email = HttpContext.Session.GetString(EmailOtpService.KhoaPhienEmail);
        if (string.IsNullOrEmpty(email)) return null;

        var user = await _userManager.FindByEmailAsync(email);
        return user is { EmailConfirmed: false } ? user : null;
    }

    // Đưa kết quả gửi mã ra trang xác thực: thông báo thành công, hoặc lỗi/cooldown kèm số giây chờ
    private void DatThongBaoGui(KetQuaGuiMa ketQua)
    {
        if (ketQua.ThanhCong)
        {
            TempData["ThongBao"] = "Đã gửi mã xác thực tới email của bạn. Mã cũ (nếu có) không còn hiệu lực.";
            return;
        }

        TempData["LoiGui"] = ketQua.ThongBao;
        if (ketQua.ConLaiGiay > 0)
        {
            TempData["GiayCho"] = ketQua.ConLaiGiay;
        }
    }
}

public class LoginInputModel
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Định dạng email không hợp lệ.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Ghi nhớ đăng nhập")]
    public bool RememberMe { get; set; }
}

// Dữ liệu trang xác thực email (Bước 4)
public class XacThucEmailViewModel
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string ReturnUrl { get; set; }

    // Số giây còn phải chờ trước khi bấm "Gửi lại mã"
    public int GiayCho { get; set; } = 60;
}
