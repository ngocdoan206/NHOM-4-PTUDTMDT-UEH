using Microsoft.AspNetCore.Identity;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Quy tắc mật khẩu nhóm đã chốt: tối thiểu 8 ký tự, có ít nhất 1 chữ cái và 1 chữ số.
// Identity chỉ có sẵn "bắt chữ thường"/"bắt chữ hoa" nên thêm bộ kiểm tra riêng cho "có chữ cái" (hoa hay thường đều được).
// Chỉ chạy khi tạo hoặc đổi mật khẩu; tài khoản cũ đăng nhập không qua bước này.
public class LetterPasswordValidator : IPasswordValidator<ApplicationUser>
{
    public const string Code = "PasswordRequiresLetter";

    public Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string password)
    {
        if (!string.IsNullOrEmpty(password) && password.Any(char.IsLetter))
            return Task.FromResult(IdentityResult.Success);

        return Task.FromResult(IdentityResult.Failed(new IdentityError
        {
            Code = Code,
            Description = "Mật khẩu phải có ít nhất một chữ cái."
        }));
    }
}
