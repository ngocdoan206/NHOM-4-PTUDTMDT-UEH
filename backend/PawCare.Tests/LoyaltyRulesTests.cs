using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests;

// Kiểm thử quy tắc khách hàng thân thiết (hàm thuần, không cần CSDL)
public class LoyaltyRulesTests
{
    [Theory]
    [InlineData(0, HangThanhVien.ThanhVien)]
    [InlineData(4_999_999, HangThanhVien.ThanhVien)]
    [InlineData(5_000_000, HangThanhVien.Bac)]
    [InlineData(9_999_999, HangThanhVien.Bac)]
    [InlineData(10_000_000, HangThanhVien.Vang)]
    public void HangTheoChiTieu_DungNguong(long chiTieu, HangThanhVien mong)
    {
        Assert.Equal(mong, LoyaltyRules.HangTheoChiTieu(chiTieu).Hang);
    }

    [Fact]
    public void DiemTichLuy_VidoTaiLieu_1250000()
    {
        Assert.Equal(1250, LoyaltyRules.DiemTichLuy(1_250_000m, LoyaltyRules.ThongTin(HangThanhVien.ThanhVien)));
        Assert.Equal(1500, LoyaltyRules.DiemTichLuy(1_250_000m, LoyaltyRules.ThongTin(HangThanhVien.Bac)));
        Assert.Equal(1875, LoyaltyRules.DiemTichLuy(1_250_000m, LoyaltyRules.ThongTin(HangThanhVien.Vang)));
    }

    [Fact]
    public void DiemTichLuy_LamTronXuongVaKhongAm()
    {
        var tv = LoyaltyRules.ThongTin(HangThanhVien.ThanhVien);
        Assert.Equal(1, LoyaltyRules.DiemTichLuy(1_999m, tv));
        Assert.Equal(0, LoyaltyRules.DiemTichLuy(999m, tv));
        Assert.Equal(0, LoyaltyRules.DiemTichLuy(-5m, tv));
        Assert.Equal(1, LoyaltyRules.DiemTichLuy(1_000m, LoyaltyRules.ThongTin(HangThanhVien.Bac)));   // 1,2 điểm làm tròn xuống
    }

    [Fact]
    public void GiaTriVoucher_MotTramDiemMuoiNghinDong_DonToiThieuNamLan()
    {
        Assert.Equal(10_000m, LoyaltyRules.GiaTriVoucher(100));
        Assert.Equal(500_000m, LoyaltyRules.GiaTriVoucher(5000));
        Assert.Equal(50_000m, LoyaltyRules.DonToiThieuVoucher(100));
    }

    [Fact]
    public void DonToiThieu_DamBaoMucGiamKhongQuaHaiMuoiPhanTram()
    {
        foreach (var diem in new[] { 100, 500, 1000, 5000 })
            Assert.True(LoyaltyRules.GiaTriVoucher(diem) <= LoyaltyRules.DonToiThieuVoucher(diem) * 20 / 100m);
    }

    [Theory]
    [InlineData(100, null)]
    [InlineData(5000, null)]
    [InlineData(300, null)]
    [InlineData(50, "tối thiểu")]
    [InlineData(150, "bội số")]
    [InlineData(5100, "tối đa")]
    public void KiemTraSoDiemDoi_TheoQuyDinh(int diem, string loiChua)
    {
        var loi = LoyaltyRules.KiemTraSoDiemDoi(diem);
        if (loiChua == null) Assert.Null(loi);
        else Assert.Contains(loiChua, loi);
    }

    [Fact]
    public void PhiGiaoSauUuDai_MienPhiTuHangBac()
    {
        Assert.Equal(30_000m, LoyaltyRules.PhiGiaoSauUuDai(30_000m, LoyaltyRules.ThongTin(HangThanhVien.ThanhVien)));
        Assert.Equal(0m, LoyaltyRules.PhiGiaoSauUuDai(30_000m, LoyaltyRules.ThongTin(HangThanhVien.Bac)));
        Assert.Equal(0m, LoyaltyRules.PhiGiaoSauUuDai(30_000m, LoyaltyRules.ThongTin(HangThanhVien.Vang)));
    }

    [Fact]
    public void HangTiepTheo_HangCaoNhatLaNull()
    {
        Assert.Equal(HangThanhVien.Bac, LoyaltyRules.HangTiepTheo(LoyaltyRules.ThongTin(HangThanhVien.ThanhVien)).Hang);
        Assert.Null(LoyaltyRules.HangTiepTheo(LoyaltyRules.ThongTin(HangThanhVien.Vang)));
    }

    [Fact]
    public void NamHang_TinhTuLucDatHang()
    {
        var tu = new DateTime(2026, 3, 10);
        Assert.Equal(1, LoyaltyRules.NamHang(tu, new DateTime(2026, 3, 10)));
        Assert.Equal(1, LoyaltyRules.NamHang(tu, new DateTime(2027, 3, 9)));
        Assert.Equal(2, LoyaltyRules.NamHang(tu, new DateTime(2027, 3, 10)));
        Assert.Equal(3, LoyaltyRules.NamHang(tu, new DateTime(2029, 1, 1)));
    }

    [Fact]
    public void MaVoucherNgauNhien_MuoiKyTuKhongTrungNhau()
    {
        var a = LoyaltyRules.MaVoucherNgauNhien();
        var b = LoyaltyRules.MaVoucherNgauNhien();
        Assert.Equal(10, a.Length);
        Assert.NotEqual(a, b);
        Assert.DoesNotContain(a, c => "01OI".Contains(c));
    }
}
