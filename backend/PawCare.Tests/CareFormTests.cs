using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Tests;

// Kiểm tra dữ liệu nhập ở trang Lộ trình. Các lỗi này trả về trước khi chạm database nên dựng CareService không cần db.
public class CareFormTests
{
    private static readonly DateOnly Hom = new(2026, 12, 19);
    private static Task<CareResultViewModel> Build(CareForm f) => new CareService(null, null).BuildAsync(f, Hom);

    [Theory]
    [InlineData("6,5", 6.5)]
    [InlineData("6.5", 6.5)]
    [InlineData(" 12 ", 12)]
    public void CanNang_NhanCaDauPhayVaDauCham(string text, double kg)
    {
        Assert.True(CareService.TryParseWeight(text, out var v));
        Assert.Equal((decimal)kg, v);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("NaN")]
    [InlineData("1e5")]
    [InlineData("")]
    [InlineData(null)]
    public void CanNang_ChuVaSoKhongHopLeBiTuChoi(string text) => Assert.False(CareService.TryParseWeight(text, out _));

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("71")]
    [InlineData("100000")]
    [InlineData("x")]
    public async Task CanNang_NgoaiKhoang_LoiRiengODuoiO(string kg)
    {
        var vm = await Build(new CareForm { Species = PetSpecies.Cho, Breed = "Poodle", WeightText = kg });
        Assert.True(vm.FieldErrors.ContainsKey("WeightText"));
        Assert.Empty(vm.Milestones);
    }

    [Fact]
    public async Task Giong_BoTrong_BiTuChoi()
    {
        var vm = await Build(new CareForm { Species = PetSpecies.Cho, Breed = "  ", WeightText = "6,5" });
        Assert.Equal("Chọn giống để xem lộ trình.", vm.FieldErrors["Breed"]);
    }

    [Theory]
    [InlineData("Con rồng")]
    [InlineData("<script>alert(1)</script>")]
    public async Task Giong_NgoaiDanhSach_BiTuChoi(string giong)
    {
        var vm = await Build(new CareForm { Species = PetSpecies.Cho, Breed = giong, WeightText = "6,5" });
        Assert.Equal("Chọn giống trong danh sách.", vm.FieldErrors["Breed"]);
    }

    [Fact]
    public async Task Giong_CuaLoaiKhac_BiTuChoi()
    {
        // Poodle là giống chó, không hợp với loài Mèo
        var vm = await Build(new CareForm { Species = PetSpecies.Meo, Breed = "Poodle", WeightText = "4" });
        Assert.True(vm.FieldErrors.ContainsKey("Breed"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("meo-ngan")]   // nhóm của mèo, không dùng cho chó
    [InlineData("khong-co")]
    public async Task GiongKhac_BatBuocNhomLongDungLoai(string nhom)
    {
        var vm = await Build(new CareForm { Species = PetSpecies.Cho, Breed = CareBreeds.OtherBreed, Group = nhom, WeightText = "6" });
        Assert.Equal("Chọn nhóm lông.", vm.FieldErrors["Group"]);
    }

    [Fact]
    public async Task LoaiHoacLongNgoaiEnum_BiTuChoiKhongLoi500()
    {
        var vm = await Build(new CareForm { Species = (PetSpecies)99, Breed = "Poodle", WeightText = "6", Coat = (CoatLength)7 });
        Assert.NotEmpty(vm.Errors);
    }

    [Fact]
    public async Task NgayLamDepTuongLai_BiTuChoi()
    {
        var vm = await Build(new CareForm { Species = PetSpecies.Cho, Breed = "Poodle", WeightText = "6", LastDate = Hom.AddDays(1) });
        Assert.True(vm.FieldErrors.ContainsKey("LastDate"));
    }

    [Fact]
    public void UrlDatLich_CoHoSo_MangPetIdVaDichVuVaNgay()
    {
        var f = new CareForm { Species = PetSpecies.Meo, PetId = 7, Breed = "Mèo ta", WeightText = "4", Coat = CoatLength.Ngan };
        var url = CareService.DungUrlDatLich(f, 12, 4m, Hom);
        Assert.Equal("/Booking?serviceIds=12&petId=7&ngay=2026-12-19", url);
    }

    [Fact]
    public void UrlDatLich_NhapTay_MangLoaiGiongCanNangLongVaNhom()
    {
        var f = new CareForm { Species = PetSpecies.Cho, Breed = CareBreeds.OtherBreed, Group = "cho-xoan", Coat = CoatLength.Dai };
        var url = CareService.DungUrlDatLich(f, 5, 6.5m, Hom);
        Assert.Contains("serviceIds=5", url);
        Assert.Contains("species=1", url);
        Assert.Contains("weightKg=6.5", url);
        Assert.Contains("coat=2", url);
        Assert.Contains("group=cho-xoan", url);
        Assert.Contains("ngay=2026-12-19", url);
        Assert.DoesNotContain("petId", url);
    }
}
