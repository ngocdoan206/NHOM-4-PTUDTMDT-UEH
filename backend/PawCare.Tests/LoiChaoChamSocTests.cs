using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests;

// Dải chào Trang chủ: hạn chăm sóc tính theo đúng chu kỳ của trang Lộ trình, dòng chữ chọn theo trạng thái
public class LoiChaoChamSocTests
{
    private static readonly DateOnly Nay = new(2026, 12, 21);

    // Poodle: tắm mỗi 28 ngày, cắt tỉa mỗi 42 ngày; cachNgay là số ngày kể từ lần chăm sóc cuối
    private static BeChamSoc Be(int? cachNgay, string giong = "Poodle", int id = 1, string ten = "Mochi") =>
        new(id, ten, PetSpecies.Cho, giong, CoatLength.Ngan, cachNgay is { } n ? Nay.AddDays(-n) : null);

    private static string Dong(int? cachNgay) =>
        LoiChaoChamSoc.Dong(LoiChaoChamSoc.TinhHan(Be(cachNgay), Nay), Nay);

    [Theory]
    [InlineData(28, "Mochi đến hạn tắm hôm nay")]                  // 0 ngày
    [InlineData(27, "Mochi sắp đến hạn tắm, còn 1 ngày")]          // ranh giới 1
    [InlineData(21, "Mochi sắp đến hạn tắm, còn 7 ngày")]          // ranh giới 7
    [InlineData(29, "Mochi đã quá hạn tắm 1 ngày")]
    [InlineData(41, "Mochi đã quá hạn tắm 13 ngày")]
    public void Dong_TheoSoNgayConLai(int cachNgay, string mongDoi) => Assert.Equal(mongDoi, Dong(cachNgay));

    [Theory]
    [InlineData(20)]    // còn 8 ngày: chưa nhắc
    [InlineData(0)]
    public void Dong_ConXaHan_An(int cachNgay) => Assert.Null(Dong(cachNgay));

    [Theory]
    [InlineData(42 + 1, "Mochi đã quá hạn cắt tỉa 1 ngày")]          // qua mốc cắt tỉa
    [InlineData(42 + 30, "Mochi đã quá hạn cắt tỉa 30 ngày")]        // quá hạn 30: vẫn nói theo ngày
    [InlineData(42 + 31, "Mochi hơn 2 tháng chưa được cắt tỉa")]     // quá hạn 31: nói theo tháng (73 ngày / 30)
    [InlineData(360, "Mochi hơn 1 năm chưa được cắt tỉa")]           // 12 tháng
    [InlineData(359, "Mochi hơn 11 tháng chưa được cắt tỉa")]
    [InlineData(800, "Mochi hơn 2 năm chưa được cắt tỉa")]
    public void Dong_QuaHan(int cachNgay, string mongDoi) => Assert.Equal(mongDoi, Dong(cachNgay));

    [Fact]
    public void ChuaCoLichSu_MoiDatLanDau_NutChiGhiDatLich()
    {
        var han = LoiChaoChamSoc.TinhHan(Be(null), Nay);
        Assert.Equal("Đặt lịch lần đầu cho Mochi", LoiChaoChamSoc.Dong(han, Nay));
        Assert.Equal("Đặt lịch", LoiChaoChamSoc.Nut(han));
        Assert.Equal("Đặt lịch cho Mochi", LoiChaoChamSoc.Nut(LoiChaoChamSoc.TinhHan(Be(30), Nay)));
    }

    [Fact]
    public void NhieuBe_ChonBeQuaHanLauNhat_BeChuaCoLichSuDungSau()
    {
        var chon = LoiChaoChamSoc.Chon([Be(null, id: 1), Be(5, id: 2), Be(60, id: 3), Be(30, id: 4)], Nay);
        Assert.Equal(3, chon.Be.Id);
        Assert.Null(LoiChaoChamSoc.Chon([], Nay));
    }

    [Theory]
    [InlineData("Nguyễn Văn An", "An")]
    [InlineData("  Khách demo ", "demo")]
    [InlineData("Lan", "Lan")]
    [InlineData("", "bạn")]
    [InlineData(null, "bạn")]
    public void TenGoi_LayTuCuoi(string hoTen, string mongDoi) => Assert.Equal(mongDoi, LoiChaoChamSoc.TenGoi(hoTen));
}
