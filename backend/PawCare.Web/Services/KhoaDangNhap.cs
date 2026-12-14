using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Kết quả so mật khẩu khi đăng nhập. SoPhutConLai > 0 nghĩa là email đang bị tạm khóa.
public record KetQuaMatKhau(ApplicationUser User, bool Dung, int SoPhutConLai)
{
    public bool BiKhoa => SoPhutConLai > 0;
}

// Tạm khóa đăng nhập khi nhập sai mật khẩu nhiều lần, dùng chung cho trang Đăng nhập và hộp đăng nhập nổi.
public class KhoaDangNhap(UserManager<ApplicationUser> userManager, IMemoryCache cache, TimeProvider timeProvider)
{
    public const int SoLanSaiToiDa = 5;
    public static readonly TimeSpan ThoiGianKhoa = TimeSpan.FromMinutes(15);

    public static void CauHinh(LockoutOptions o)
    {
        o.MaxFailedAccessAttempts = SoLanSaiToiDa;
        o.DefaultLockoutTimeSpan = ThoiGianKhoa;
        o.AllowedForNewUsers = true;
    }

    public static string ThongBao(int soPhut) =>
        $"Tài khoản tạm khóa do nhập sai mật khẩu nhiều lần. Vui lòng thử lại sau {soPhut} phút.";

    // Số phút còn lại, làm tròn lên; 0 nếu đã hết khóa
    public int SoPhutConLai(DateTimeOffset? khoaDen)
    {
        var con = (khoaDen ?? DateTimeOffset.MinValue) - timeProvider.GetUtcNow();
        return con > TimeSpan.Zero ? (int)Math.Ceiling(con.TotalMinutes) : 0;
    }

    public async Task<KetQuaMatKhau> KiemTraAsync(string email, string matKhau)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null) return new(null, false, DemEmailLa(email));

        // Đang khóa thì chặn, kể cả khi mật khẩu đúng
        if (await userManager.IsLockedOutAsync(user)) return await BiKhoaAsync(user);

        if (await userManager.CheckPasswordAsync(user, matKhau))
        {
            await userManager.ResetAccessFailedCountAsync(user);
            return new(user, true, 0);
        }

        await userManager.AccessFailedAsync(user);
        return await userManager.IsLockedOutAsync(user) ? await BiKhoaAsync(user) : new(user, false, 0);
    }

    public async Task<KetQuaMatKhau> BiKhoaAsync(ApplicationUser user) =>
        new(user, false, Math.Max(1, SoPhutConLai(await userManager.GetLockoutEndDateAsync(user))));

    // Email không có tài khoản cũng "bị khóa" y hệt sau 5 lần sai (chỉ đếm trong bộ nhớ),
    // để thông báo khóa không cho biết email nào đã đăng ký.
    private int DemEmailLa(string email)
    {
        var khoa = "dang-nhap-sai:" + userManager.NormalizeEmail(email);
        var (soLan, khoaDen) = cache.TryGetValue(khoa, out (int, DateTimeOffset?) cu) ? cu : (0, null);
        if (SoPhutConLai(khoaDen) > 0) return SoPhutConLai(khoaDen);

        soLan++;
        khoaDen = soLan >= SoLanSaiToiDa ? timeProvider.GetUtcNow() + ThoiGianKhoa : null;
        cache.Set(khoa, (khoaDen == null ? soLan : 0, khoaDen), ThoiGianKhoa);
        return SoPhutConLai(khoaDen);
    }
}
