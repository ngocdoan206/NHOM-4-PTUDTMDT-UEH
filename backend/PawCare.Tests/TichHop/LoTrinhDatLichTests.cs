using System.Net;
using PawCare.Web.Models;

namespace PawCare.Tests.TichHop;

[Collection("app")]
public class LoTrinhDatLichTests(TestApp app)
{
    [Fact]
    public async Task LoTrinh_BeCuaNguoiKhac_BiBoQuaKhongLoDuLieu()
    {
        var chu = await app.TaoKhach("chu1@pawcare.test");
        var ke = await app.TaoKhach("ke1@pawcare.test");
        var beId = await app.TaoBe(chu, "BeBiMat123", PetSpecies.Meo, 4m);

        var c = app.Client(ke);
        var html = await c.Html($"/LoTrinh?go=1&PetId={beId}&Species=2&Breed=M%C3%A8o%20ta&WeightText=4&Coat=1");
        Assert.DoesNotContain("BeBiMat123", html);
        Assert.DoesNotContain($"petId={beId}", html);        // nút Đặt lịch không mang petId của người khác
        Assert.Contains("species=2", html);                  // chuyển sang luồng nhập tay
    }

    [Fact]
    public async Task LoTrinh_BeCuaMinh_NutDatLichMangPetIdDichVuVaNgay()
    {
        var chu = await app.TaoKhach("chu2@pawcare.test");
        var beId = await app.TaoBe(chu, "Miu", PetSpecies.Meo, 4m, CoatLength.Ngan);

        var html = await app.Client(chu).Html($"/LoTrinh?go=1&PetId={beId}&Species=2&Breed=M%C3%A8o%20ta&WeightText=4&Coat=1");
        Assert.Contains($"petId={beId}", html);
        Assert.Contains("serviceIds=", html);
        Assert.Contains("ngay=", html);
    }

    [Fact]
    public async Task LoTrinh_CanNangLechHoSo_BoPetId()
    {
        var chu = await app.TaoKhach("chu3@pawcare.test");
        var beId = await app.TaoBe(chu, "Miu3", PetSpecies.Meo, 4m);
        var html = await app.Client(chu).Html($"/LoTrinh?go=1&PetId={beId}&Species=2&Breed=M%C3%A8o%20ta&WeightText=9&Coat=1");
        Assert.DoesNotContain($"petId={beId}", html);
    }

    [Fact]
    public async Task LoTrinh_GiongNgoaiDanhSach_BaoLoiDuoiO_KhongCoMoc()
    {
        var html = await app.Client().Html("/LoTrinh?go=1&Species=1&Breed=Con%20rong&WeightText=6");
        Assert.Contains("Chọn giống trong danh sách.", html);
        Assert.DoesNotContain("lt-ban-do-khu", html);
    }

    [Fact]
    public async Task LoTrinh_CanNang6Phay5Va6Cham5_DeuRaLoTrinh()
    {
        var a = await app.Client().Html("/LoTrinh?go=1&Species=1&Breed=Poodle&WeightText=6%2C5");
        var b = await app.Client().Html("/LoTrinh?go=1&Species=1&Breed=Poodle&WeightText=6.5");
        Assert.Contains("lt-ban-do-khu", a);
        Assert.Contains("lt-ban-do-khu", b);
    }

    [Fact]
    public async Task DatLich_BeCuaNguoiKhac_KhongDuocChonSan()
    {
        var chu = await app.TaoKhach("chu4@pawcare.test");
        var ke = await app.TaoKhach("ke4@pawcare.test");
        var beId = await app.TaoBe(chu, "BeNguoiKhac987", PetSpecies.Meo, 4m);
        var html = await app.Client(ke).Html($"/Booking?petId={beId}&serviceIds=1");
        Assert.DoesNotContain("BeNguoiKhac987", html);
    }

    [Fact]
    public async Task DatLich_ChuaDangNhap_ChuyenDangNhapGiuNguyenChuoiTruyVan()
    {
        var r = await app.Client().GetAsync("/Booking?species=1&weightKg=6.5&coat=2&breed=Poodle&ngay=2026-12-25");
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var dich = Uri.UnescapeDataString(r.Headers.Location!.OriginalString);
        Assert.Contains("ReturnUrl=/Booking?species=1&weightKg=6.5&coat=2&breed=Poodle&ngay=2026-12-25", dich);
    }

    [Fact]
    public async Task DatLich_NhapTay_MoSanThemNhanhBeVaCanNangKhongCoSoMacDinh()
    {
        var u = await app.TaoKhach("moi5@pawcare.test");
        var co = await app.Client(u).Html("/Booking?species=1&weightKg=6.5&coat=2&breed=Poodle");
        Assert.Contains("value=\"6.5\"", co);
        Assert.Contains("value=\"Poodle\"", co);
        var khong = await app.Client(u).Html("/Booking");
        Assert.DoesNotMatch("id=\"qa-weight\"[^>]*value=", khong);
    }

    [Fact]
    public async Task DatLich_NgayQuaKhu_KhongChonSanVaBaoMotDong()
    {
        var u = await app.TaoKhach("moi6@pawcare.test");
        var html = await app.Client(u).Html("/Booking?ngay=2020-01-01");
        Assert.Contains("Ngày bạn chọn không đặt được", html);
    }
}

[Collection("app")]
public class NguonThamKhaoTests(TestApp app)
{
    [Fact]
    public async Task LoTrinh_CoKhoiNguonThamKhao_LienKetMoTabMoiVaChuAn()
    {
        var html = await app.Client().Html("/LoTrinh");
        Assert.Contains("Nguồn tham khảo", html);
        Assert.Contains("rel=\"noopener noreferrer\"", html);
        Assert.Contains("(mở trong tab mới)", html);
        foreach (var s in PawCare.Web.Services.CareSources.All) Assert.Contains(s.Url, html);
    }
}
