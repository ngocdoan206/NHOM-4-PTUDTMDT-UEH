using PawCare.Web.Services;

namespace PawCare.Tests;

public class ChuDeGiangSinhTests
{
    [Theory]
    [InlineData("2026-12-20T23:59:00", false)]
    [InlineData("2026-12-21T00:00:00", true)]
    [InlineData("2027-01-05T23:59:00", true)]
    [InlineData("2027-01-06T00:00:00", false)]
    [InlineData("2027-12-24T10:00:00", false)]
    public void DangBat_DungKhoangNgay(string luc, bool mongDoi) =>
        Assert.Equal(mongDoi, ChuDeGiangSinh.DangBat(DateTime.Parse(luc)));
}
