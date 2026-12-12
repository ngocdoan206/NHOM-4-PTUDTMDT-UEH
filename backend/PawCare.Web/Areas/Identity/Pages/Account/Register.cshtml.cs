#nullable enable
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly EmailOtpService _otp;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            EmailOtpService otp)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _otp = otp;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
            [StringLength(100, ErrorMessage = "Họ và tên không được vượt quá {1} ký tự.")]
            [Display(Name = "Họ và tên")]
            public string FullName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập địa chỉ email.")]
            [EmailAddress(ErrorMessage = "Địa chỉ email không đúng định dạng.")]
            [Display(Name = "Email")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
            [SoDienThoaiVN] // Quy tắc chung (Helpers/PhoneHelper): nhận 0912…, +84 912…, 84912…
            [Display(Name = "Số điện thoại")]
            public string PhoneNumber { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
            [StringLength(100, ErrorMessage = "Mật khẩu phải có từ {2} đến {1} ký tự.", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Mật khẩu")]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
            [DataType(DataType.Password)]
            [Display(Name = "Xác nhận mật khẩu")]
            [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            if (ModelState.IsValid)
            {
                var email = Input.Email.Trim();
                var existingUser = await _userManager.FindByEmailAsync(email);
                if (existingUser != null)
                {
                    // Không tiết lộ email đã tồn tại: vẫn chuyển sang trang xác thực với câu chung.
                    // Nếu tài khoản đó chưa xác thực thì gửi mã (kết quả không hiển thị để không lộ thông tin).
                    HttpContext.Session.SetString(EmailOtpService.KhoaPhienEmail, email);
                    if (!existingUser.EmailConfirmed)
                    {
                        await _otp.GuiMaMoiAsync(existingUser);
                    }
                    return LocalRedirect(Url.Action("XacThucEmail", "Account", new { returnUrl }) ?? "/");
                }

                var user = new ApplicationUser
                {
                    FullName = Input.FullName.Trim(),
                    PhoneNumber = PhoneHelper.Normalize(Input.PhoneNumber) // Lưu dạng 0xxxxxxxxx
                };

                await _userStore.SetUserNameAsync(user, email, CancellationToken.None);
                await _emailStore.SetEmailAsync(user, email, CancellationToken.None);

                // EmailConfirmed mặc định là false: tài khoản phải xác thực bằng mã OTP mới đăng nhập được
                var result = await _userManager.CreateAsync(user, Input.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Khách hàng mới đã tạo tài khoản, chờ xác thực email.");
                    HttpContext.Session.SetString(EmailOtpService.KhoaPhienEmail, email);
                    var guiMa = await _otp.GuiMaMoiAsync(user);
                    if (!guiMa.ThanhCong)
                    {
                        TempData["LoiGui"] = guiMa.ThongBao;
                    }
                    return LocalRedirect(Url.Action("XacThucEmail", "Account", new { returnUrl }) ?? "/");
                }

                // Câu lỗi lấy từ VietnameseIdentityErrorDescriber / LetterPasswordValidator, hiện ngay dưới đúng ô
                foreach (var error in result.Errors)
                {
                    var key = error.Code switch
                    {
                        "DuplicateUserName" or "DuplicateEmail" or "InvalidEmail" or "InvalidUserName" => "Input.Email",
                        _ when error.Code.StartsWith("Password") => "Input.Password",
                        _ => string.Empty
                    };
                    var message = error.Code is "DuplicateUserName" or "DuplicateEmail" ? "Email này đã được đăng ký." : error.Description;
                    ModelState.AddModelError(key, message);
                }
            }

            return Page();
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("Hệ thống yêu cầu lưu trữ hỗ trợ email.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}