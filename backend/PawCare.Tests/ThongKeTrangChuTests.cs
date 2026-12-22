using PawCare.Web.Services;

namespace PawCare.Tests;

// Khối "PawCare trong vài con số": chỉ hiện mục đạt ngưỡng; dưới 3 mục đạt thì ẩn cả khối
public class ThongKeTrangChuTests
{
    [Fact]
    public void NamMucDatNguong_HienDu_DungThuTu_DinhDangKieuViet()
    {
        var ds = ThongKeTrangChu.Chon(soBe: 1234, diemTrungBinh: 4.86, soDanhGia: 25, soDichVu: 12, soGroomer: 4, soGiong: 20);
        Assert.Equal(["12", "4", "20", "4,9", "1.234"], ds.Select(m => m.Chu));
        Assert.Equal(["dịch vụ chăm sóc", "groomer đang hoạt động", "giống chó, mèo", "điểm đánh giá", "bé đã được chăm sóc"], ds.Select(m => m.Nhan));
        Assert.Equal(1, ds[3].SoThapPhan);
        Assert.All(ds, m => Assert.False(string.IsNullOrWhiteSpace(m.Phu)));   // mỗi ô có dòng mô tả thứ hai
        Assert.Equal("từ 25 lượt đánh giá", ds[3].Phu);
    }

    [Theory]
    [InlineData(29, 4.9, 5, 1, 1, 1, 4)]     // bé chưa đủ 30: còn 4 ô
    [InlineData(30, 4.9, 5, 1, 1, 1, 5)]     // đúng ngưỡng thì hiện
    [InlineData(30, 4.9, 4, 1, 1, 1, 4)]     // điểm đánh giá chỉ hiện từ 5 lượt
    [InlineData(30, 4.9, 5, 0, 1, 1, 4)]     // không có dịch vụ: bỏ ô dịch vụ
    public void MucChuaDatNguong_BiBo(int be, double diem, int soDanhGia, int dichVu, int groomer, int giong, int mongDoi) =>
        Assert.Equal(mongDoi, ThongKeTrangChu.Chon(be, diem, soDanhGia, dichVu, groomer, giong).Count);

    [Theory]
    [InlineData(29, 4.9, 4, 1, 1, 0)]        // chỉ 2 ô đạt
    [InlineData(0, 0, 0, 0, 0, 0)]
    [InlineData(100, 4.9, 3, 0, 1, 0)]       // bé + groomer: 2 ô
    public void DuoiBaMucDat_AnCaKhoi(int be, double diem, int soDanhGia, int dichVu, int groomer, int giong) =>
        Assert.Empty(ThongKeTrangChu.Chon(be, diem, soDanhGia, dichVu, groomer, giong));

    [Fact]
    public void BaMucDat_HienKhoi() =>
        Assert.Equal(3, ThongKeTrangChu.Chon(0, 0, 0, 7, 3, 12).Count);

    [Fact]
    public void Nguong_GomMotCho() =>
        Assert.Equal((30, 5, 1, 1, 1, 3), (ThongKeTrangChu.NguongBe, ThongKeTrangChu.NguongDanhGia, ThongKeTrangChu.NguongDichVu,
            ThongKeTrangChu.NguongGroomer, ThongKeTrangChu.NguongGiong, ThongKeTrangChu.ToiThieuMuc));
}
