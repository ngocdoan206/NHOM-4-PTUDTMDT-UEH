using System.ComponentModel.DataAnnotations;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Tests;

// Kiểm thử tuổi của bé: hàm tính tuổi duy nhất của PetService, cách ghi tuổi khi sửa hồ sơ và kiểm tra biểu mẫu
public class PetTuoiTests
{
    private static readonly DateOnly Ngay = new(2026, 12, 19);

    [Fact]
    public void TinhTuoi_ChuaGhiTuoi_LaChuaRo()
    {
        Assert.Equal("Chưa rõ tuổi", PetService.TinhTuoi(null, null, Ngay));
    }

    [Theory]
    [InlineData(0, "Dưới 1 tháng tuổi")]
    [InlineData(1, "1 tháng tuổi")]
    [InlineData(11, "11 tháng tuổi")]
    [InlineData(12, "1 tuổi")]
    [InlineData(27, "2 tuổi 3 tháng")]
    [InlineData(360, "30 tuổi")]
    public void TinhTuoi_DinhDangTheoSoThang(int thang, string mongDoi)
    {
        Assert.Equal(mongDoi, PetService.TinhTuoi(thang, Ngay, Ngay));
    }

    [Fact]
    public void TinhSoThang_TangTheoThangTron()
    {
        // Ghi 2 tuổi (24 tháng) ngày 15/06/2026
        var ghi = new DateOnly(2026, 6, 15);
        Assert.Equal(24, PetService.TinhSoThang(24, ghi, new DateOnly(2026, 7, 14)));  // chưa đủ một tháng
        Assert.Equal(25, PetService.TinhSoThang(24, ghi, new DateOnly(2026, 7, 15)));  // đủ một tháng
        Assert.Equal(30, PetService.TinhSoThang(24, ghi, new DateOnly(2026, 12, 19))); // 6 tháng tròn
        Assert.Equal("2 tuổi 6 tháng", PetService.TinhTuoi(24, ghi, new DateOnly(2026, 12, 19)));
    }

    [Fact]
    public void TinhSoThang_NgayGhiOTuongLai_KhongGiamTuoi()
    {
        Assert.Equal(24, PetService.TinhSoThang(24, new DateOnly(2027, 1, 1), Ngay));
    }

    [Fact]
    public void GhiTuoi_BeMoi_GhiThangVaNgayGhi()
    {
        var pet = new Pet();
        PetService.GhiTuoi(pet, new PetFormViewModel { AgeYears = 2, AgeMonths = 3 }, Ngay);
        Assert.Equal(27, pet.AgeMonthsAtRecord);
        Assert.Equal(Ngay, pet.AgeRecordedOn);
    }

    [Fact]
    public void GhiTuoi_SuaNhungKhongDoiTuoi_GiuNguyenMocGhi()
    {
        var mocCu = new DateOnly(2026, 6, 15);
        var pet = new Pet { AgeMonthsAtRecord = 24, AgeRecordedOn = mocCu };
        // Hôm nay bé 30 tháng = 2 năm 6 tháng; biểu mẫu mở lên đã điền sẵn đúng số này
        PetService.GhiTuoi(pet, new PetFormViewModel { AgeYears = 2, AgeMonths = 6 }, Ngay);
        Assert.Equal(24, pet.AgeMonthsAtRecord);
        Assert.Equal(mocCu, pet.AgeRecordedOn);
    }

    [Fact]
    public void GhiTuoi_DoiTuoi_DatLaiMocGhi()
    {
        var pet = new Pet { AgeMonthsAtRecord = 24, AgeRecordedOn = new DateOnly(2026, 6, 15) };
        PetService.GhiTuoi(pet, new PetFormViewModel { AgeYears = 5, AgeMonths = 0 }, Ngay);
        Assert.Equal(60, pet.AgeMonthsAtRecord);
        Assert.Equal(Ngay, pet.AgeRecordedOn);
    }

    [Fact]
    public void GhiTuoi_ChuaRoTuoi_XoaTuoi()
    {
        var pet = new Pet { AgeMonthsAtRecord = 24, AgeRecordedOn = new DateOnly(2026, 6, 15) };
        PetService.GhiTuoi(pet, new PetFormViewModel { AgeYears = 2, AgeMonths = 0, AgeUnknown = true }, Ngay);
        Assert.Null(pet.AgeMonthsAtRecord);
        Assert.Null(pet.AgeRecordedOn);
    }

    [Fact]
    public void GhiTuoi_BoTrongCaHaiO_LaChuaRo()
    {
        var pet = new Pet();
        PetService.GhiTuoi(pet, new PetFormViewModel(), Ngay);
        Assert.Null(pet.AgeMonthsAtRecord);
    }

    // ---- Kiểm tra biểu mẫu

    private static List<ValidationResult> KiemTra(PetFormViewModel vm)
    {
        var kq = new List<ValidationResult>();
        Validator.TryValidateObject(vm, new ValidationContext(vm), kq, validateAllProperties: true);
        return kq;
    }

    private static PetFormViewModel HopLe() => new() { Name = "Bông", WeightKg = 5m };

    [Fact]
    public void BieuMau_TuoiHopLe_KhongLoi()
    {
        var vm = HopLe();
        vm.AgeYears = 30;
        vm.AgeMonths = 0;
        Assert.Empty(KiemTra(vm));
    }

    [Theory]
    [InlineData(31, 0)]   // quá 30 năm
    [InlineData(-1, 0)]
    [InlineData(2, 12)]   // tháng chỉ 0–11
    [InlineData(2, -1)]
    public void BieuMau_TuoiNgoaiKhoang_BaoLoi(int nam, int thang)
    {
        var vm = HopLe();
        vm.AgeYears = nam;
        vm.AgeMonths = thang;
        Assert.NotEmpty(KiemTra(vm));
    }

    [Fact]
    public void BieuMau_ChuaRoTuoi_BoQuaGiaTriTuoi()
    {
        var vm = HopLe();
        vm.AgeUnknown = true;
        vm.AgeYears = 30;
        vm.AgeMonths = 11;
        Assert.Empty(KiemTra(vm));
    }

    [Fact]
    public void BieuMau_TongTuoiTren360Thang_BaoLoi()
    {
        var vm = HopLe();
        vm.AgeYears = 30;
        vm.AgeMonths = 1;
        Assert.Contains(KiemTra(vm), r => r.MemberNames.Contains(nameof(PetFormViewModel.AgeYears)));
    }
}
