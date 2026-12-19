using PawCare.Web.Services;

namespace PawCare.Tests;

// Kiểm thử các hàng rào của chương trình thân thiết: quà Vàng, thu hồi điểm một phần, điều chỉnh tay của admin (hàm thuần)
public class LoyaltyHardeningTests
{
    // ---- E1: quà hạng Vàng chỉ tặng sau thời gian chờ đổi trả

    [Fact]
    public void NgayTangQuaVang_SauBayNgayKeTuKhiLenHang()
    {
        var lenHang = new DateTime(2026, 12, 1, 10, 0, 0);
        Assert.Equal(new DateTime(2026, 12, 8, 10, 0, 0), LoyaltyRules.NgayTangQuaVang(lenHang));
    }

    // ---- E3, E4: số điểm thu hồi

    [Fact]
    public void DiemThuHoi_TraCaDon_ThuDuSoDiemThucNhan()
    {
        Assert.Equal(1250, LoyaltyRules.DiemThuHoi(1250, 1_250_000m, 0m, 1_250_000m));
    }

    [Fact]
    public void DiemThuHoi_KhachTungTraNo_ChiThuPhanConLaiCuaDon()
    {
        // Khách nợ 50, đơn cộng 120: đã trừ 50 vào nợ, còn 70 trong lô. Thu hồi cả đơn phải lấy đúng 70, không thêm nợ.
        var diemRong = 120 - 50;
        Assert.Equal(70, LoyaltyRules.DiemThuHoi(diemRong, 120_000m, 0m, 120_000m));
    }

    [Fact]
    public void DiemThuHoi_TraMotPhan_TheoTiLeLamTronLen()
    {
        Assert.Equal(250, LoyaltyRules.DiemThuHoi(1000, 1_000_000m, 0m, 250_000m));
        Assert.Equal(34, LoyaltyRules.DiemThuHoi(100, 300_000m, 0m, 100_000m));   // 33,33 làm tròn lên
    }

    [Fact]
    public void DiemThuHoi_NhieuLanTraMotPhan_CongLaiDungBangSoDiem()
    {
        // Ba lần trả 100.000 ₫ rồi trả nốt phần còn lại: tổng điểm thu đúng bằng số điểm đơn thực nhận, không dư không thiếu
        const int diem = 100;
        const decimal tien = 300_000m;
        var tong = 0;
        decimal daTra = 0;
        foreach (var lan in new[] { 100_000m, 100_000m, 100_000m })
        {
            tong += LoyaltyRules.DiemThuHoi(diem, tien, daTra, lan);
            daTra += lan;
        }
        Assert.Equal(diem, tong);
    }

    [Fact]
    public void DiemThuHoi_TraNotPhanConLai_ThuNotDiemChuaThu()
    {
        var lan1 = LoyaltyRules.DiemThuHoi(1000, 1_000_000m, 0m, 250_000m);
        var lan2 = LoyaltyRules.DiemThuHoi(1000, 1_000_000m, 250_000m, 750_000m);
        Assert.Equal(1000, lan1 + lan2);
    }

    [Theory]
    [InlineData(0, 100_000, 0, 100_000)]       // Đơn không có điểm thực nhận
    [InlineData(100, 0, 0, 100_000)]           // Đơn không có tiền tính điểm (không được chia cho 0)
    [InlineData(100, 100_000, 0, 0)]           // Trả lại 0 đồng
    [InlineData(100, 100_000, 100_000, 50_000)] // Đã thu hồi hết từ trước
    public void DiemThuHoi_DauVaoKhongHopLe_TraKhong(int diemRong, long tien, long daTra, long traLan)
    {
        Assert.Equal(0, LoyaltyRules.DiemThuHoi(diemRong, tien, daTra, traLan));
    }

    // ---- E5: hàng rào điều chỉnh tay

    [Fact]
    public void KiemTraDieuChinh_HopLe_TraNull()
    {
        Assert.Null(LoyaltyRules.KiemTraDieuChinh(1000, "Bù điểm do lỗi đơn PC123", 0, false));
    }

    [Fact]
    public void KiemTraDieuChinh_TuChinhChoMinh_BiChan()
    {
        Assert.NotNull(LoyaltyRules.KiemTraDieuChinh(100, "Cộng cho tài khoản của mình", 0, true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5001)]
    [InlineData(-5001)]
    public void KiemTraDieuChinh_SoDiemNgoaiGioiHanMotLan_BiChan(int diem)
    {
        Assert.NotNull(LoyaltyRules.KiemTraDieuChinh(diem, "Lý do đủ dài nhiều ký tự", 0, false));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ngắn quá")]            // 8 ký tự, dưới mức 10
    [InlineData("         ")]
    public void KiemTraDieuChinh_LyDoDuoiMuoiKyTu_BiChan(string lyDo)
    {
        Assert.NotNull(LoyaltyRules.KiemTraDieuChinh(100, lyDo, 0, false));
    }

    [Fact]
    public void KiemTraDieuChinh_VuotHanMuc24Gio_BiChan()
    {
        // Đã chỉnh 8.000 điểm trong 24 giờ: thêm 2.000 vừa đủ 10.000, thêm 2.001 thì vượt
        Assert.Null(LoyaltyRules.KiemTraDieuChinh(2000, "Lý do đủ dài nhiều ký tự", 8000, false));
        Assert.NotNull(LoyaltyRules.KiemTraDieuChinh(2001, "Lý do đủ dài nhiều ký tự", 8000, false));
        Assert.NotNull(LoyaltyRules.KiemTraDieuChinh(-2001, "Lý do đủ dài nhiều ký tự", 8000, false));
    }

    [Fact]
    public void DiemCongTay_MacDinhDungDuocNgay()
    {
        Assert.Equal(0, LoyaltyRules.DiemCongTayChoNgay);
    }
}
