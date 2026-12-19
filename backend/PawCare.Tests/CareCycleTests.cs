using PawCare.Web.Services;

namespace PawCare.Tests;

// Chu kỳ tham khảo theo nhóm lông: số ngày giữa các mốc và mốc đầu tiên
public class CareCycleTests
{
    private static readonly DateOnly Bd = new(2026, 12, 19);

    [Theory]
    [InlineData("cho-ngan", 28, 0)]
    [InlineData("cho-xoan", 28, 42)]
    [InlineData("cho-dai", 28, 42)]
    [InlineData("cho-kep", 35, 0)]
    [InlineData("meo-ngan", 42, 0)]
    [InlineData("meo-dai", 35, 56)]
    public void NhomLong_DungSoNgay(string key, int tam, int tia)
    {
        var g = new[] { CareBreeds.DogShort, CareBreeds.DogCurly, CareBreeds.DogLong, CareBreeds.DogDouble, CareBreeds.CatShort, CareBreeds.CatLong }
            .Single(x => x.Key == key);
        Assert.Equal(tam, g.BathDays);
        Assert.Equal(tia, g.TrimDays);
        Assert.NotNull(g.BathRange);
        Assert.Equal(tia > 0, g.TrimRange != null);
    }

    [Theory]
    [InlineData("cho-ngan", 28, false)]
    [InlineData("cho-xoan", 28, false)]
    [InlineData("cho-kep", 35, false)]
    [InlineData("meo-ngan", 42, false)]
    [InlineData("meo-dai", 35, false)]
    public void MocDauTien_LaNgayTamSauMotChuKy(string key, int ngay, bool tia)
    {
        var g = CareBreeds.All.First(b => b.Group.Key == key).Group;
        var first = CareService.SinhNgay(g, Bd, restarted: false).First();
        Assert.Equal(Bd.AddDays(ngay), first.Key);
        Assert.Equal(tia, first.Value);
    }

    [Fact]
    public void ChoXoan_NgayCatTiaGopMocTam_KhongLapNgay()
    {
        // Tắm 28, 56, 84; cắt tỉa 42, 84: ngày 84 là cắt tỉa (đã gồm tắm), không có hai mốc cùng ngày
        var ds = CareService.SinhNgay(CareBreeds.DogCurly, Bd, false);
        Assert.False(ds[Bd.AddDays(28)]);
        Assert.True(ds[Bd.AddDays(42)]);
        Assert.True(ds[Bd.AddDays(84)]);
    }

    [Fact]
    public void TinhLaiTuHomNay_MocTamDauLaChinhHomNay()
    {
        Assert.Equal(Bd, CareService.SinhNgay(CareBreeds.CatShort, Bd, restarted: true).First().Key);
    }
}
