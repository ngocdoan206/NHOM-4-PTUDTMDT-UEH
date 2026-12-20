using Microsoft.EntityFrameworkCore;
using System.Net;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

// Mục F1: quyền sở hữu, dữ liệu nhập, chuyển hướng, XSS và giới hạn chống lạm dụng
[Collection("app")]
public class BaoMatTests(TestApp app)
{
    private static FormUrlEncodedContent Form(string token, params (string, string)[] kv) =>
        new(kv.Select(x => new KeyValuePair<string, string>(x.Item1, x.Item2)).Append(new("__RequestVerificationToken", token)));

    // ---------- Quyền sở hữu ----------
    [Fact]
    public async Task Pets_SuaVaXoaBeCuaNguoiKhac_404()
    {
        var chu = await app.TaoKhach("s1chu@pawcare.test");
        var ke = await app.TaoKhach("s1ke@pawcare.test");
        var be = await app.TaoBe(chu, "BeS1");
        var c = app.Client(ke);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/Pets/Edit/{be}")).StatusCode);
        var token = await TestApp.LayToken(c, "/Pets/Create");
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync("/Pets/Delete/" + be, Form(token))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync("/Pets/Edit/" + be, Form(token, ("Id", be.ToString()), ("Name", "Hack"), ("Species", "1"),
            ("WeightKg", "5"), ("Coat", "1"), ("AgeUnknown", "true")))).StatusCode);
        Assert.Equal(1, await app.SoBeDangHoatDong(chu));   // bé của chủ không bị xóa
    }

    [Fact]
    public async Task Orders_DonCuaNguoiKhac_404()
    {
        var chu = await app.TaoKhach("s2chu@pawcare.test");
        var ke = await app.TaoKhach("s2ke@pawcare.test");
        var ma = "T2-" + Guid.NewGuid().ToString("N")[..8];
        await app.WithDb(async db =>
        {
            db.Orders.Add(new Order { Code = ma, UserId = chu, Status = OrderStatus.DaXacNhan, Total = 100000m, Subtotal = 100000m, CreatedAt = DateTime.Now });
            return await db.SaveChangesAsync();
        });
        var c = app.Client(ke);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/Orders/Details?code=" + ma)).StatusCode);
        var token = await TestApp.LayToken(c, "/Booking");
        // Hủy đơn của người khác: bị bỏ qua (chuyển về trang chi tiết rồi 404), đơn không đổi trạng thái
        await c.PostAsync("/Orders/Cancel?code=" + ma, Form(token));
        var tt = await app.WithDb(db => db.Orders.Where(o => o.Code == ma).Select(o => o.Status).FirstAsync());
        Assert.Equal(OrderStatus.DaXacNhan, tt);
        Assert.Equal(HttpStatusCode.OK, (await app.Client(chu).GetAsync("/Orders/Details?code=" + ma)).StatusCode);   // chủ đơn vẫn xem được
    }

    // ---------- Dữ liệu nhập của hồ sơ bé ----------
    [Theory]
    [InlineData("", "5", "0", "0")]                       // tên rỗng
    [InlineData("   ", "5", "0", "0")]                    // tên toàn khoảng trắng
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", "5", "0", "0")]   // quá 50 ký tự
    [InlineData("Bé", "-1", "0", "0")]
    [InlineData("Bé", "0", "0", "0")]
    [InlineData("Bé", "abc", "0", "0")]
    [InlineData("Bé", "100000", "0", "0")]
    [InlineData("Bé", "1e5", "0", "0")]
    [InlineData("Bé", "NaN", "0", "0")]
    [InlineData("Bé", "5", "31", "0")]                    // tuổi ngoài 0-30 năm
    [InlineData("Bé", "5", "0", "12")]                    // tháng ngoài 0-11
    [InlineData("Bé", "5", "30", "5")]                    // tổng quá 30 năm
    public async Task Pets_TaoVoiDuLieuSai_BaoLoiKhongLuuKhongLoi500(string ten, string kg, string nam, string thang)
    {
        var u = await app.TaoKhach($"s3_{Guid.NewGuid():N}@pawcare.test");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Pets/Create");
        var r = await c.PostAsync("/Pets/Create", Form(token, ("Name", ten), ("Species", "1"), ("WeightKg", kg), ("Coat", "1"), ("AgeYears", nam), ("AgeMonths", thang)));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);       // vẽ lại form kèm lỗi (không 302, không 500)
        Assert.Equal(0, await app.SoBeDangHoatDong(u));
    }

    [Theory]
    [InlineData("Con rồng", "1")]       // loài ngoài danh sách
    [InlineData("Poodle", "9")]
    public async Task Pets_LoaiHoacLongNgoaiEnum_BiTuChoi(string giong, string loai)
    {
        var u = await app.TaoKhach($"s4_{Guid.NewGuid():N}@pawcare.test");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Pets/Create");
        var r = await c.PostAsync("/Pets/Create", Form(token, ("Name", "Bé"), ("Species", loai == "9" ? "9" : "1"), ("Breed", giong), ("WeightKg", "5"), ("Coat", "7"), ("AgeUnknown", "true")));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(0, await app.SoBeDangHoatDong(u));
    }

    // ---------- XSS ----------
    [Fact]
    public async Task TenBeChuaScript_DuocMaHoaKhiIn()
    {
        var u = await app.TaoKhach("s5@pawcare.test");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Pets/Create");
        await c.PostAsync("/Pets/Create", Form(token, ("Name", "<script>alert('x')</script>\""), ("Species", "1"), ("WeightKg", "5"), ("Coat", "1"), ("AgeUnknown", "true")));
        foreach (var url in new[] { "/Pets", "/Booking", "/LoTrinh" })
        {
            var html = await c.GetStringAsync(url);
            Assert.DoesNotContain("<script>alert('x')", html);
        }
    }

    // ---------- Chuyển hướng ----------
    [Theory]
    [InlineData("//evil.com")]
    [InlineData("https://evil.com")]
    [InlineData("/\\evil.com")]
    [InlineData("http://evil.com/Booking")]
    public async Task Login_ReturnUrlNgoai_KhongChuyenRaNgoai(string returnUrl)
    {
        var email = $"s6_{Guid.NewGuid():N}@pawcare.test";
        await app.TaoKhach(email);
        var c = app.Client();
        var token = await TestApp.LayToken(c, "/Account/Login");
        var r = await c.PostAsync("/Account/Login?returnUrl=" + Uri.EscapeDataString(returnUrl),
            Form(token, ("Email", email), ("Password", TestApp.MatKhauTest)));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var loc = r.Headers.Location!.OriginalString;
        Assert.DoesNotContain("evil.com", loc);
        Assert.StartsWith("/", loc);
        Assert.False(loc.StartsWith("//"));
    }

    [Fact]
    public async Task Login_ReturnUrlNoiBo_QuayLaiDungTrangKemChuoiTruyVan()
    {
        var email = $"s7_{Guid.NewGuid():N}@pawcare.test";
        await app.TaoKhach(email);
        var c = app.Client();
        var token = await TestApp.LayToken(c, "/Account/Login");
        var dich = "/Booking?species=1&weightKg=6.5&coat=2&breed=Poodle&ngay=2026-12-25";
        var r = await c.PostAsync("/Account/Login?returnUrl=" + Uri.EscapeDataString(dich), Form(token, ("Email", email), ("Password", TestApp.MatKhauTest)));
        Assert.Equal(dich, r.Headers.Location!.OriginalString);
    }

    // ---------- Giới hạn chống lạm dụng ----------
    [Fact]
    public async Task Pets_VuotMuoiBe_BiChan()
    {
        var u = await app.TaoKhach("s8@pawcare.test");
        for (var i = 0; i < PetLimits.MaxActivePets; i++)
            await app.WithDb(async db => { db.Pets.Add(new Pet { OwnerId = u, Name = "B" + i, Species = PetSpecies.Cho, WeightKg = 5, Coat = CoatLength.Ngan, IsActive = true, CreatedAt = DateTime.Now.AddHours(-1) }); return await db.SaveChangesAsync(); });
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Pets/Create");
        await c.PostAsync("/Pets/Create", Form(token, ("Name", "Thứ 11"), ("Species", "1"), ("WeightKg", "5"), ("Coat", "1"), ("AgeUnknown", "true")));
        Assert.Equal(PetLimits.MaxActivePets, await app.SoBeDangHoatDong(u));
        var q = await c.PostAsync("/Booking/ThemNhanhBe", Form(token, ("Name", "Thứ 11"), ("Species", "1"), ("WeightKg", "5"), ("Coat", "1")));
        Assert.Equal(HttpStatusCode.BadRequest, q.StatusCode);
    }

    [Fact]
    public async Task ThemNhanhBe_TaoLienTuc_ChiNhanNamLanMoiPhut()
    {
        var u = await app.TaoKhach("s9@pawcare.test");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        var ok = 0;
        for (var i = 0; i < 8; i++)
        {
            var r = await c.PostAsync("/Booking/ThemNhanhBe", Form(token, ("Name", "Nhanh" + i), ("Species", "1"), ("WeightKg", "5"), ("Coat", "1")));
            if (r.StatusCode == HttpStatusCode.OK) ok++;
        }
        Assert.Equal(PetLimits.MaxCreatesPerMinute, ok);
    }

    // Rà soát web (mục 6): nhiều yêu cầu song song của cùng tài khoản không được vượt giới hạn bé
    [Fact]
    public async Task ThemNhanhBe_SongSong_KhongVuotGioiHan10Be()
    {
        var u = await app.TaoKhach("s12@pawcare.test");
        for (var i = 0; i < PetLimits.MaxActivePets - 2; i++)
            await app.WithDb(async db => { db.Pets.Add(new Pet { OwnerId = u, Name = "C" + i, Species = PetSpecies.Cho, WeightKg = 5, Coat = CoatLength.Ngan, IsActive = true, CreatedAt = DateTime.Now.AddHours(-1) }); return await db.SaveChangesAsync(); });
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        var kq = await Task.WhenAll(Enumerable.Range(0, 6).Select(i =>
            c.PostAsync("/Booking/ThemNhanhBe", Form(token, ("Name", "Dong" + i), ("Species", "1"), ("WeightKg", "5"), ("Coat", "1")))));
        Assert.Equal(2, kq.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(PetLimits.MaxActivePets, await app.SoBeDangHoatDong(u));
    }

    [Theory]
    [InlineData("Con rồng", null, "breed")]
    [InlineData("Giống khác / giống lai", null, "group")]
    [InlineData("Giống khác / giống lai", "meo-ngan", "group")]
    public async Task ThemNhanhBe_GiongNgoaiDanhSachHoacThieuNhom_BiTuChoi(string giong, string nhom, string truong)
    {
        var u = await app.TaoKhach($"s10_{Guid.NewGuid():N}@pawcare.test");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        var kv = new List<(string, string)> { ("Name", "Bé"), ("Species", "1"), ("WeightKg", "5"), ("Coat", "1"), ("Breed", giong) };
        if (nhom != null) kv.Add(("Group", nhom));
        var r = await c.PostAsync("/Booking/ThemNhanhBe", Form(token, kv.ToArray()));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains($"\"field\":\"{truong}\"", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ThemNhanhBe_GiongLaiCoNhom_LuuVaoHoSo()
    {
        var u = await app.TaoKhach("s11@pawcare.test");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        var r = await c.PostAsync("/Booking/ThemNhanhBe", Form(token, ("Name", "Lai"), ("Species", "1"), ("WeightKg", "6,5"), ("Coat", "2"),
            ("Breed", CareBreeds.OtherBreed), ("Group", "cho-xoan")));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var breed = await app.WithDb(db => Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstAsync(
            System.Linq.Queryable.Select(System.Linq.Queryable.Where(db.Pets, p => p.OwnerId == u), p => p.Breed)));
        Assert.Equal(CareBreeds.OtherBreed, breed);
    }
}
