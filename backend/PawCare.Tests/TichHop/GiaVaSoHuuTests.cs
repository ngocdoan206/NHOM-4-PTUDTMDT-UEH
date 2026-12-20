using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

// Mục 2: giá tính lại ở server, quyền sở hữu voucher/điểm/đơn, đua giờ một groomer, hết hạn giữ giờ
[Collection("app")]
public class GiaVaSoHuuTests(TestApp app)
{
    private static string Ngay(int cong) => BookingRules.Now().Date.AddDays(cong).ToString("yyyy-MM-dd");
    private static FormUrlEncodedContent Form(string token, params (string, string)[] kv) =>
        new(kv.Select(x => new KeyValuePair<string, string>(x.Item1, x.Item2)).Append(new("__RequestVerificationToken", token)));

    private async Task<string> GioDau(HttpClient c, string chon, string date)
    {
        var r = await c.GetAsync($"/Booking/Slots?chon={Uri.EscapeDataString(chon)}&cach=2&groomerId=0&date={date}");
        using var doc = System.Text.Json.JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        var s = doc.RootElement.GetProperty("slots");
        return s.GetArrayLength() > 0 ? s[0].GetProperty("start").GetString() : null;
    }

    // Giờ trống đầu tiên từ một ngày trở đi (groomer duy nhất có thể nghỉ hoặc không có ca ngày đó)
    private async Task<string> GioDauTu(HttpClient c, string chon, int tuNgay)
    {
        for (var n = tuNgay; n < tuNgay + 14 && n <= BookingRules.MaxAdvanceDays; n++)
            if (await GioDau(c, chon, Ngay(n)) is { } s) return s;
        return null;
    }

    private static async Task<(bool Ok, string Msg)> Giu(HttpClient c, string token, string chon, string start, params (string, string)[] them)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/Booking/Hold")
        { Content = Form(token, new[] { ("Chon", chon), ("CachXep", "2"), ("GroomerId", "0"), ("StartAt", start) }.Concat(them).ToArray()) };
        req.Headers.Add("X-Requested-With", "fetch");
        var r = await c.SendAsync(req);
        using var doc = System.Text.Json.JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        return (doc.RootElement.TryGetProperty("ok", out var o) && o.GetBoolean(), doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() : null);
    }

    // ---------- 2a. Giá ----------
    [Fact]
    public async Task Hold_GiaGuiTuTrinhDuyet_BiBoQua_GiaLayTuDatabase()
    {
        var u = await app.TaoKhach("g1@pawcare.test");
        var be = await app.TaoBe(u, "Mèo", PetSpecies.Meo, 4m);
        var dv = await app.IdDichVu("SPA-001");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        var chon = $"{be}-{dv}-0";
        var start = await GioDau(c, chon, Ngay(9));
        Assert.NotNull(start);
        var kq = await Giu(c, token, chon, start, ("Price", "1"), ("Subtotal", "1"), ("Total", "1"), ("Discount", "99999"), ("DepositAmount", "0"), ("VoucherCode", "KHONGCO"));

        Assert.True(kq.Ok, kq.Msg);
        using var scope = app.Services.CreateScope();
        var gia = await scope.ServiceProvider.GetRequiredService<IPricingService>().CalculateServiceQuoteAsync(dv, PetSpecies.Meo, 4m, CoatLength.Ngan);
        var (sub, tot, giam, gialich) = await app.WithDb(async db =>
        {
            var o = await db.Orders.Where(x => x.UserId == u).OrderByDescending(x => x.Id).Include(x => x.Appointments).FirstAsync();
            return (o.Subtotal, o.Total, o.Discount, o.Appointments.Sum(a => a.Price));
        });
        Assert.True(gia.Success);
        Assert.Equal(gia.TotalPrice, sub);
        Assert.Equal(gia.TotalPrice, gialich);
        Assert.Equal(sub, tot);
        Assert.Equal(0m, giam);
    }

    [Fact]
    public async Task Hold_DoiGiaTrongDatabase_DonMoiTinhGiaMoi()
    {
        var u = await app.TaoKhach("g2@pawcare.test");
        var be = await app.TaoBe(u, "Mèo", PetSpecies.Meo, 4m);
        var dv = await app.IdDichVu("SPA-001");
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        var chon = $"{be}-{dv}-0";
        var start = await GioDau(c, chon, Ngay(10));
        var giaCu = await app.WithDb(db => db.Products.Where(p => p.Id == dv).Select(p => p.Price).FirstAsync());
        await app.WithDb(db => db.Products.Where(p => p.Id == dv).ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, giaCu + 50000m)));
        try
        {
            using var scope = app.Services.CreateScope();
            var moi = await scope.ServiceProvider.GetRequiredService<IPricingService>().CalculateServiceQuoteAsync(dv, PetSpecies.Meo, 4m, CoatLength.Ngan);
            Assert.True((await Giu(c, token, chon, start)).Ok);
            var sub = await app.WithDb(db => db.Orders.Where(o => o.UserId == u).OrderByDescending(o => o.Id).Select(o => o.Subtotal).FirstAsync());
            Assert.Equal(moi.TotalPrice, sub);
        }
        finally { await app.WithDb(db => db.Products.Where(p => p.Id == dv).ExecuteUpdateAsync(s => s.SetProperty(p => p.Price, giaCu))); }
    }

    // ---------- 2a và 2b. Voucher ----------
    private async Task<(int OrderId, HttpClient C, string Token)> DonDangGiu(string user, int ngay)
    {
        var be = await app.TaoBe(user, "Mèo", PetSpecies.Meo, 4m);
        var dv = await app.IdDichVu("SPA-001");
        var c = app.Client(user);
        var token = await TestApp.LayToken(c, "/Booking");
        var chon = $"{be}-{dv}-0";
        var start = await GioDau(c, chon, Ngay(ngay));
        Assert.True((await Giu(c, token, chon, start)).Ok);
        return (await app.IdDonMoiNhat(user), c, token);
    }

    private Task TaoVoucher(string ma, string chuY = null) => app.WithDb(async db =>
    {
        db.Vouchers.Add(new Voucher { Code = ma, DiscountType = DiscountType.PhanTram, Value = 10, MinOrder = 0, StartAt = DateTime.Now.AddDays(-1), EndAt = DateTime.Now.AddDays(30), IsActive = true, OwnerUserId = chuY, Source = chuY == null ? VoucherSource.Admin : VoucherSource.Loyalty });
        return await db.SaveChangesAsync();
    });

    [Fact]
    public async Task ApDungMa_TongTienDoServerTinh_BoQuaGiamGiaVaTongGuiLen()
    {
        var ma = "V10" + Guid.NewGuid().ToString("N")[..6].ToUpper();
        await TaoVoucher(ma);
        var u = await app.TaoKhach("g3@pawcare.test");
        var (id, c, token) = await DonDangGiu(u, 11);
        var r = await c.PostAsync("/Booking/ApDungMa", Form(token, ("id", id.ToString()), ("voucherCode", ma), ("Discount", "99999"), ("Total", "1"), ("Subtotal", "1")));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);
        var (sub, giam, tot, vId) = await app.WithDb(db => db.Orders.Where(o => o.Id == id).Select(o => new { o.Subtotal, o.Discount, o.Total, o.VoucherId }).FirstAsync().ContinueWith(t => (t.Result.Subtotal, t.Result.Discount, t.Result.Total, t.Result.VoucherId)));
        Assert.NotNull(vId);
        Assert.Equal(Math.Round(sub * 0.10m, 0), giam);     // 10% của tạm tính do server tính
        Assert.Equal(sub - giam, tot);
    }

    [Fact]
    public async Task ApDungMa_VaoDonCuaNguoiKhac_KhongDoiDonVaKhongTieuLuot()
    {
        var ma = "VK" + Guid.NewGuid().ToString("N")[..6].ToUpper();
        await TaoVoucher(ma);
        var chu = await app.TaoKhach("g4chu@pawcare.test");
        var ke = await app.TaoKhach("g4ke@pawcare.test");
        var (id, _, _) = await DonDangGiu(chu, 12);
        var kc = app.Client(ke);
        var token = await TestApp.LayToken(kc, "/Booking");
        await kc.PostAsync("/Booking/ApDungMa", Form(token, ("id", id.ToString()), ("voucherCode", ma)));
        await kc.PostAsync("/Booking/BoMa", Form(token, ("id", id.ToString())));
        var (vId, giam, dung) = await app.WithDb(async db => (
            await db.Orders.Where(o => o.Id == id).Select(o => o.VoucherId).FirstAsync(),
            await db.Orders.Where(o => o.Id == id).Select(o => o.Discount).FirstAsync(),
            await db.Vouchers.Where(v => v.Code == ma).Select(v => v.UsedCount).FirstAsync()));
        Assert.Null(vId);
        Assert.Equal(0m, giam);
        Assert.Equal(0, dung);
    }

    [Fact]
    public async Task ApDungMa_VoucherDoiDiemCuaNguoiKhac_BiTuChoi()
    {
        var chu = await app.TaoKhach("g5chu@pawcare.test");
        var ke = await app.TaoKhach("g5ke@pawcare.test");
        var ma = "VD" + Guid.NewGuid().ToString("N")[..6].ToUpper();
        await TaoVoucher(ma, chuY: chu);
        var (id, c, token) = await DonDangGiu(ke, 13);
        await c.PostAsync("/Booking/ApDungMa", Form(token, ("id", id.ToString()), ("voucherCode", ma)));
        Assert.Null(await app.WithDb(db => db.Orders.Where(o => o.Id == id).Select(o => o.VoucherId).FirstAsync()));
    }

    [Fact]
    public async Task DoiDiem_KhachKhongCoDiem_KhongTaoVoucherVaKhongDongDenSoCaiNguoiKhac()
    {
        var chu = await app.TaoKhach("g6chu@pawcare.test");
        var ke = await app.TaoKhach("g6ke@pawcare.test");
        var truoc = await app.WithDb(db => db.LoyaltyTransactions.CountAsync(t => t.UserId == chu));
        var c = app.Client(ke);
        var token = await TestApp.LayToken(c, "/ThanhVien");
        await c.PostAsync("/ThanhVien/DoiDiem", Form(token, ("diem", "100"), ("userId", chu)));
        Assert.Equal(truoc, await app.WithDb(db => db.LoyaltyTransactions.CountAsync(t => t.UserId == chu)));
        Assert.Equal(0, await app.WithDb(db => db.Vouchers.CountAsync(v => v.OwnerUserId == ke || v.OwnerUserId == chu)));
    }

    [Fact]
    public async Task TrangQuanTriVoucherVaDiem_KhachThuong_KhongVaoDuoc()
    {
        var u = await app.TaoKhach("g7@pawcare.test");
        var c = app.Client(u);
        foreach (var url in new[] { "/Admin/Vouchers", "/Admin" })
            Assert.NotEqual(HttpStatusCode.OK, (await c.GetAsync(url)).StatusCode);
    }

    // ---------- 2e. Hủy đơn của người khác giống đơn không tồn tại ----------
    [Fact]
    public async Task HuyDon_CuaNguoiKhac_CungPhanHoiVoiDonKhongTonTai()
    {
        var chu = await app.TaoKhach("g8chu@pawcare.test");
        var ke = await app.TaoKhach("g8ke@pawcare.test");
        var ma = "G8-" + Guid.NewGuid().ToString("N")[..8];
        await app.WithDb(async db => { db.Orders.Add(new Order { Code = ma, UserId = chu, Status = OrderStatus.DaXacNhan, Total = 1000m, Subtotal = 1000m, CreatedAt = DateTime.Now }); return await db.SaveChangesAsync(); });
        using var scope = app.Services.CreateScope();
        var orders = scope.ServiceProvider.GetRequiredService<OrderService>();
        var khac = await orders.CancelAsync(ke, ma);
        var khongCo = await orders.CancelAsync(ke, "KHONG-CO-DON-NAY");
        Assert.Equal(khongCo.Ok, khac.Ok);
        Assert.Equal(khongCo.Message, khac.Message);
        // Trang chi tiết cũng cùng kiểu: 404 cho cả hai
        var c = app.Client(ke);
        Assert.Equal((await c.GetAsync("/Orders/Details?code=KHONG-CO-DON-NAY")).StatusCode, (await c.GetAsync("/Orders/Details?code=" + ma)).StatusCode);
    }

    // ---------- 2c. Đua giờ đúng một groomer ----------
    [Fact]
    public async Task DuaGio_MotGroomer_HaiKhachCungGio_ChiMotNguoiGiuDuoc()
    {
        var khoiPhuc = await app.ChiMotGroomer("SPA-001");
        try
        {
            var a = await app.TaoKhach("g9a@pawcare.test");
            var b = await app.TaoKhach("g9b@pawcare.test");
            var beA = await app.TaoBe(a, "MeoA", PetSpecies.Meo, 4m);
            var beB = await app.TaoBe(b, "MeoB", PetSpecies.Meo, 4m);
            var dv = await app.IdDichVu("SPA-001");
            var ca = app.Client(a); var cb = app.Client(b);
            var ta = await TestApp.LayToken(ca, "/Booking"); var tb = await TestApp.LayToken(cb, "/Booking");
            var start = await GioDauTu(ca, $"{beA}-{dv}-0", 8);
            Assert.NotNull(start);
            var kq = await Task.WhenAll(Giu(ca, ta, $"{beA}-{dv}-0", start), Giu(cb, tb, $"{beB}-{dv}-0", start));
            Assert.Equal(1, kq.Count(x => x.Ok));
            Assert.All(kq.Where(x => !x.Ok), x => Assert.False(string.IsNullOrWhiteSpace(x.Msg)));
        }
        finally { await khoiPhuc(); }
    }

    // ---------- 2d. Hết hạn giữ giờ thì giờ được trả lại ----------
    [Fact]
    public async Task HetHanGiuGio_KhachKhacGiuDuocDungGioDoNgaySau()
    {
        var khoiPhuc = await app.ChiMotGroomer("SPA-001");
        try
        {
            var a = await app.TaoKhach("g10a@pawcare.test");
            var b = await app.TaoKhach("g10b@pawcare.test");
            var beA = await app.TaoBe(a, "MeoA", PetSpecies.Meo, 4m);
            var beB = await app.TaoBe(b, "MeoB", PetSpecies.Meo, 4m);
            var dv = await app.IdDichVu("SPA-001");
            var ca = app.Client(a); var cb = app.Client(b);
            var ta = await TestApp.LayToken(ca, "/Booking"); var tb = await TestApp.LayToken(cb, "/Booking");
            var start = await GioDauTu(ca, $"{beA}-{dv}-0", 8);
            var h1 = await Giu(ca, ta, $"{beA}-{dv}-0", start); Assert.True(h1.Ok, h1.Msg + " start=" + start);
            Assert.False((await Giu(cb, tb, $"{beB}-{dv}-0", start)).Ok);       // còn giữ: người khác không giữ được

            await app.DatHetHan(await app.IdDonMoiNhat(a));                     // ép hết hạn 10 phút
            Assert.True((await Giu(cb, tb, $"{beB}-{dv}-0", start)).Ok);        // giờ được trả lại ngay
        }
        finally { await khoiPhuc(); }
    }
}
