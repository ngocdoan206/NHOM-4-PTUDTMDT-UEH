using PawCare.Web.Services;
using Xunit;

namespace PawCare.Tests;

// Vị trí đường "giờ hiện tại" trên lưới lịch Admin: cùng công thức, cùng giờ bắt đầu lưới và px/giờ với trục giờ
public class LuoiGioLichTests
{
    private const int BatDau = 8 * 60, KetThuc = 19 * 60;   // lưới mặc định 08:00–19:00, 72px mỗi giờ

    [Theory]
    [InlineData(8, 0, 0)]
    [InlineData(12, 30, 324)]    // 4,5 giờ x 72
    [InlineData(15, 25, 534)]    // 7 giờ 25 phút = 445 phút x 1,2 (trước đây vẽ lệch ~45 phút)
    [InlineData(18, 59, 790)]    // 659 phút x 1,2 = 790,8 -> 790
    public void ViTri_TrongKhung_TinhTheoGioBatDauLuoi(int gio, int phut, int pxMongDoi)
    {
        var vt = LuoiGioLich.ViTriGioHienTai(new DateTime(2026, 12, 22, gio, phut, 0), BatDau, KetThuc);
        Assert.Equal(pxMongDoi, vt);
    }

    [Theory]
    [InlineData(7, 59)]
    [InlineData(19, 0)]
    [InlineData(23, 30)]
    public void ViTri_NgoaiKhung_LaNull(int gio, int phut)
        => Assert.Null(LuoiGioLich.ViTriGioHienTai(new DateTime(2026, 12, 22, gio, phut, 0), BatDau, KetThuc));

    [Fact]
    public void ViTri_GioBatDauLuoiKhac_DoiGoc()
    {
        // Lưới mở rộng từ 07:00: 15:25 cách gốc 505 phút
        Assert.Equal(606, LuoiGioLich.ViTriGioHienTai(new DateTime(2026, 12, 22, 15, 25, 0), 7 * 60, KetThuc));
    }

    [Fact]
    public void ViTri_TuUtc_DungGioVietNam()
    {
        // 08:25 UTC = 15:25 giờ Việt Nam (UTC+7); nếu dùng nhầm giờ UTC thì 08:25 chỉ cách gốc 25 phút
        var utc = new DateTime(2026, 12, 22, 8, 25, 0, DateTimeKind.Utc);
        Assert.Equal(534, LuoiGioLich.ViTriGioHienTaiTuUtc(utc, BatDau, KetThuc));
        Assert.NotEqual(LuoiGioLich.ViTriGioHienTai(utc, BatDau, KetThuc), LuoiGioLich.ViTriGioHienTaiTuUtc(utc, BatDau, KetThuc));
        // 17:00 UTC = 00:00 hôm sau giờ Việt Nam: ngoài khung lưới
        Assert.Null(LuoiGioLich.ViTriGioHienTaiTuUtc(new DateTime(2026, 12, 22, 17, 0, 0, DateTimeKind.Utc), BatDau, KetThuc));
    }
}
