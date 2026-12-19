using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Tests;

// Kiểm thử bố cục bản đồ lộ trình (hàm thuần, không đụng công thức lộ trình)
public class CareMapLayoutTests
{
    private static readonly DateOnly Hom = new(2026, 12, 19);

    private static CareMilestone Moc(int ngay, bool tia = false, bool next = false, bool past = false, bool outside = false, decimal gia = 180000m) => new()
    {
        Date = Hom.AddDays(ngay), IsGrooming = tia, Title = tia ? "Cắt tỉa + tắm" : "Tắm", ServiceName = "DV", Price = gia,
        Next = next, Past = past, Outside = outside, BookUrl = "/Booking"
    };

    [Theory]
    [InlineData(-3, 0)]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(30, 0)]
    [InlineData(31, 1)]
    [InlineData(60, 1)]
    [InlineData(61, 2)]
    [InlineData(90, 2)]
    [InlineData(120, 2)]
    public void ChangCuaNgay_ChiaBaChangMoiChang30Ngay(int ngay, int mong)
    {
        Assert.Equal(mong, CareMapLayout.ChangCuaNgay(ngay));
    }

    [Fact]
    public void Build_CoCoVaQuaODauVaCuoi()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true), Moc(28), Moc(42, tia: true) }, Hom, Hom);
        Assert.Equal(MapNodeKind.Start, lay.Nodes.First().Kind);
        Assert.Equal(MapNodeKind.End, lay.Nodes.Last().Kind);
        Assert.Equal(5, lay.Nodes.Count);
        Assert.Equal(3, lay.Stages.Count);
        Assert.Equal(3 * 380 + 2 * 18, lay.Height);
    }

    [Fact]
    public void Build_MocXaNhatNamOChangDungSoNgay()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true), Moc(45), Moc(84) }, Hom, Hom);
        var theoChang = lay.Nodes.Where(n => n.Milestone != null).Select(n => n.Stage).ToList();
        Assert.Equal(new[] { 0, 1, 2 }, theoChang);
    }

    [Fact]
    public void Build_ChiMotMocKeTiepDuocDanhDauVaToHon()
    {
        var lay = CareMapLayout.Build(new[] { Moc(-10, past: true), Moc(14, next: true), Moc(28) }, Hom.AddDays(-30), Hom);
        var next = lay.Nodes.Where(n => n.Next).ToList();
        Assert.Single(next);
        Assert.Equal(112, next[0].Size);
        Assert.StartsWith("còn 14 ngày", next[0].L3);
        Assert.Contains(lay.Nodes, n => n.Past);
    }

    [Fact]
    public void Build_BoQuaMocNgoaiKhung90Ngay()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true), Moc(100, outside: true) }, Hom, Hom);
        Assert.DoesNotContain(lay.Nodes, n => n.Milestone is { Outside: true });
    }

    [Fact]
    public void Build_ChangChanDiNguocTuPhaiSangTrai()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true), Moc(40), Moc(50), Moc(70) }, Hom, Hom);
        var chang2 = lay.Nodes.Where(n => n.Stage == 1).OrderBy(n => n.Day).ToList();
        Assert.True(chang2[0].X > chang2[1].X);
    }

    [Fact]
    public void Build_DuongBatDauBangMVaDiQuaTamCacMoc()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true), Moc(42, tia: true) }, Hom, Hom);
        Assert.StartsWith("M", lay.PathD);
        // Mọi tâm mốc xuất hiện làm điểm cuối của một đoạn cong
        foreach (var n in lay.Nodes)
            Assert.Contains(n.X.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " " + n.Y.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), lay.PathD);
    }

    [Fact]
    public void Build_ChangRongVanCoDuong()
    {
        // Mèo lông ngắn: mốc ở ngày 42 và 84, chặng 1 chỉ có cờ xuất phát
        var lay = CareMapLayout.Build(new[] { Moc(42, next: true), Moc(84) }, Hom, Hom);
        Assert.Equal(3, lay.Stages.Count);
        Assert.Contains("C", lay.PathD);
    }

    [Fact]
    public void Build_TienMoiChangLaTongGiaCacMocTrongChang()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true, gia: 100000m), Moc(28, gia: 200000m), Moc(42, gia: 300000m) }, Hom, Hom);
        Assert.Equal(300000m, lay.Stages[0].Cost);
        Assert.Equal(300000m, lay.Stages[1].Cost);
        Assert.Equal(0m, lay.Stages[2].Cost);
    }

    [Fact]
    public void Build_NhanKhoangNgayTheoMocBatDau()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true) }, Hom, Hom);
        Assert.Equal("20/12 – 18/01", lay.Stages[0].Range);
        Assert.Equal("19/03", lay.Nodes.Last().L1);
    }

    [Fact]
    public void Build_MocBatDauKhacHomNay_GhiLanLamGanNhat()
    {
        var lay = CareMapLayout.Build(new[] { Moc(14, next: true) }, Hom.AddDays(-20), Hom);
        Assert.Equal("Lần làm gần nhất", lay.Nodes.First().L1);
    }
}
