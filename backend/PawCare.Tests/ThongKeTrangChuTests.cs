using PawCare.Web.Services;

namespace PawCare.Tests;

// Dải số liệu Trang chủ: chỉ hiện mục đạt ngưỡng; dưới 2 mục đạt thì ẩn cả dải
public class ThongKeTrangChuTests
{
    [Fact]
    public void BaMucDatNguong_HienDu_DinhDangKieuViet()
    {
        var ds = ThongKeTrangChu.Chon(1234, 4.86, 25, 12);
        Assert.Equal(["1.234", "4,9", "12"], ds.Select(m => m.Chu));
        Assert.Equal(["bé đã được chăm sóc", "điểm đánh giá trung bình", "dịch vụ chăm sóc"], ds.Select(m => m.Nhan));
        Assert.Equal(1, ds[1].SoThapPhan);
    }

    [Theory]
    [InlineData(29, 4.9, 10, 3, 2)]     // bé chưa đủ 30: còn 2 mục
    [InlineData(30, 4.9, 9, 3, 2)]      // đánh giá chưa đủ 10 lượt
    [InlineData(30, 4.9, 10, 2, 2)]     // dịch vụ chưa đủ 3
    [InlineData(30, 4.9, 10, 3, 3)]     // đúng ngưỡng thì hiện
    public void MucChuaDatNguong_BiBo(int be, double diem, int soDanhGia, int dichVu, int mongDoi) =>
        Assert.Equal(mongDoi, ThongKeTrangChu.Chon(be, diem, soDanhGia, dichVu).Count);

    [Theory]
    [InlineData(29, 4.9, 9, 3)]         // chỉ 1 mục đạt
    [InlineData(0, 0, 0, 0)]
    [InlineData(100, 4.9, 3, 1)]
    public void DuoiHaiMucDat_AnCaDai(int be, double diem, int soDanhGia, int dichVu) =>
        Assert.Empty(ThongKeTrangChu.Chon(be, diem, soDanhGia, dichVu));

    [Fact]
    public void Nguong_GomMotCho() =>
        Assert.Equal((30, 10, 3, 2), (ThongKeTrangChu.NguongBe, ThongKeTrangChu.NguongDanhGia, ThongKeTrangChu.NguongDichVu, ThongKeTrangChu.ToiThieuMuc));
}
