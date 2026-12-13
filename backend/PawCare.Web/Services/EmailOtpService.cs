using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Kết quả khi gửi mã OTP
public class KetQuaGuiMa
{
    public bool ThanhCong { get; init; }
    public string ThongBao { get; init; } = "";

    // Số giây còn phải chờ trước khi gửi lại (khi bị chặn do cooldown)
    public int ConLaiGiay { get; init; }
}

// Kết quả khi kiểm tra mã OTP
public class KetQuaXacNhanMa
{
    public bool ThanhCong { get; init; }
    public string ThongBao { get; init; } = "";
}

// Sinh, băm, kiểm tra mã OTP xác thực email và giới hạn gửi / nhập sai.
// Tiền và quy tắc nghiệp vụ đều nằm ở máy chủ; trình duyệt không quyết định gì.
public class EmailOtpService
{
    // Khóa Session lưu email đang chờ xác thực (không lưu mã)
    public const string KhoaPhienEmail = "EmailChoXacThuc";

    public const int SoChuSo = 6;
    public static readonly TimeSpan HanMa = TimeSpan.FromMinutes(10);
    public const int SoLanNhapSaiToiDa = 5;
    public static readonly TimeSpan ChoGiuaHaiLanGui = TimeSpan.FromSeconds(60);
    public const int SoLanGuiToiDaMoiGio = 5;

    private static readonly TimeSpan CuaSoGioi = TimeSpan.FromHours(1);
    private static readonly TimeSpan GiuLichSu = TimeSpan.FromHours(24);

    public const string ThongBaoGuiLoi = "Chưa gửi được email xác thực, vui lòng thử lại sau.";
    public const string ThongBaoGioiHan = "Bạn đã yêu cầu gửi mã quá nhiều lần. Vui lòng thử lại sau khi hết giờ.";

    private readonly ApplicationDbContext _db;
    private readonly IEmailSender _email;
    private readonly TimeProvider _time;

    public EmailOtpService(ApplicationDbContext db, IEmailSender email, TimeProvider time)
    {
        _db = db;
        _email = email;
        _time = time;
    }

    // Sinh mã mới, gửi email, rồi mới lưu. Mã cũ bị vô hiệu sau khi mã mới gửi thành công.
    public async Task<KetQuaGuiMa> GuiMaMoiAsync(ApplicationUser user)
    {
        var now = _time.GetUtcNow().UtcDateTime;

        // Cooldown: giữa hai lần gửi phải cách nhau ít nhất 60 giây
        var lanGuiGanNhat = await _db.EmailOtps
            .Where(o => o.UserId == user.Id)
            .OrderByDescending(o => o.ThoiDiemGui)
            .Select(o => (DateTime?)o.ThoiDiemGui)
            .FirstOrDefaultAsync();

        if (lanGuiGanNhat.HasValue)
        {
            var conLai = lanGuiGanNhat.Value + ChoGiuaHaiLanGui - now;
            if (conLai > TimeSpan.Zero)
            {
                var giay = (int)Math.Ceiling(conLai.TotalSeconds);
                return new KetQuaGuiMa
                {
                    ThanhCong = false,
                    ConLaiGiay = giay,
                    ThongBao = $"Vui lòng đợi {giay} giây trước khi gửi lại mã."
                };
            }
        }

        // Giới hạn: tối đa 5 lần gửi trong một giờ gần nhất (cửa sổ trượt)
        var mocTu = now - CuaSoGioi;
        var soLanGioNay = await _db.EmailOtps
            .CountAsync(o => o.UserId == user.Id && o.ThoiDiemGui > mocTu);
        if (soLanGioNay >= SoLanGuiToiDaMoiGio)
        {
            return new KetQuaGuiMa { ThanhCong = false, ThongBao = ThongBaoGioiHan };
        }

        var ma = SinhMa();
        var muoi = RandomNumberGenerator.GetBytes(16);

        // Gửi trước, lưu sau: nếu gửi lỗi thì mã cũ (nếu còn) vẫn dùng được
        var guiDuoc = await _email.GuiMaXacThucAsync(user.Email, ma);
        if (!guiDuoc)
        {
            return new KetQuaGuiMa { ThanhCong = false, ThongBao = ThongBaoGuiLoi };
        }

        // Mã mới làm mã cũ mất hiệu lực; dọn bớt lịch sử quá 24 giờ
        await _db.EmailOtps
            .Where(o => o.UserId == user.Id && !o.DaDung)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.DaDung, true));

        var mocDonDep = now - GiuLichSu;
        await _db.EmailOtps
            .Where(o => o.UserId == user.Id && o.ThoiDiemGui < mocDonDep)
            .ExecuteDeleteAsync();

        _db.EmailOtps.Add(new EmailOtp
        {
            UserId = user.Id,
            MaBam = BamMa(ma, muoi),
            MuoiNgauNhien = muoi,
            ThoiDiemGui = now,
            HetHanLuc = now + HanMa,
            SoLanNhapSai = 0,
            DaDung = false
        });
        await _db.SaveChangesAsync();

        return new KetQuaGuiMa { ThanhCong = true, ThongBao = "Đã gửi mã xác thực tới email của bạn." };
    }

    // Kiểm tra mã người dùng nhập. Sai quá 5 lần hoặc hết hạn thì mã bị vô hiệu.
    public async Task<KetQuaXacNhanMa> XacNhanAsync(ApplicationUser user, string ma)
    {
        var now = _time.GetUtcNow().UtcDateTime;

        var dangHoatDong = await _db.EmailOtps
            .Where(o => o.UserId == user.Id && !o.DaDung)
            .OrderByDescending(o => o.ThoiDiemGui)
            .FirstOrDefaultAsync();

        if (dangHoatDong == null)
        {
            return new KetQuaXacNhanMa { ThongBao = "Chưa có mã hợp lệ. Vui lòng gửi lại mã." };
        }

        if (now >= dangHoatDong.HetHanLuc)
        {
            dangHoatDong.DaDung = true;
            await _db.SaveChangesAsync();
            return new KetQuaXacNhanMa { ThongBao = "Mã xác thực đã hết hạn. Vui lòng gửi lại mã." };
        }

        if (!SoKhop(dangHoatDong, ma))
        {
            dangHoatDong.SoLanNhapSai++;
            if (dangHoatDong.SoLanNhapSai >= SoLanNhapSaiToiDa)
            {
                dangHoatDong.DaDung = true;
                await _db.SaveChangesAsync();
                return new KetQuaXacNhanMa
                {
                    ThongBao = "Bạn đã nhập sai 5 lần nên mã đã bị vô hiệu. Vui lòng gửi lại mã."
                };
            }

            await _db.SaveChangesAsync();
            var conLai = SoLanNhapSaiToiDa - dangHoatDong.SoLanNhapSai;
            return new KetQuaXacNhanMa { ThongBao = $"Mã chưa đúng. Bạn còn {conLai} lần nhập." };
        }

        dangHoatDong.DaDung = true;
        await _db.SaveChangesAsync();
        return new KetQuaXacNhanMa { ThanhCong = true, ThongBao = "Đã xác thực email." };
    }

    // Vô hiệu mọi mã đang hoạt động (dùng khi đổi email)
    public async Task VoHieuHoaMaHienCoAsync(string userId)
    {
        await _db.EmailOtps
            .Where(o => o.UserId == userId && !o.DaDung)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.DaDung, true));
    }

    // Mã 6 chữ số ngẫu nhiên an toàn, có cả số 0 đầu
    public static string SinhMa()
    {
        return RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
    }

    // SHA-256 của (muối + mã). Không bao giờ lưu mã gốc.
    public static byte[] BamMa(string ma, byte[] muoi)
    {
        var maBytes = Encoding.UTF8.GetBytes(ma);
        var dauVao = new byte[muoi.Length + maBytes.Length];
        Buffer.BlockCopy(muoi, 0, dauVao, 0, muoi.Length);
        Buffer.BlockCopy(maBytes, 0, dauVao, muoi.Length, maBytes.Length);
        return SHA256.HashData(dauVao);
    }

    // So sánh bản băm theo thời gian hằng số để tránh lộ thông tin qua thời gian phản hồi
    private static bool SoKhop(EmailOtp otp, string ma)
    {
        if (string.IsNullOrEmpty(ma) || ma.Length != SoChuSo) return false;
        var bamNhap = BamMa(ma, otp.MuoiNgauNhien);
        return CryptographicOperations.FixedTimeEquals(bamNhap, otp.MaBam);
    }
}
