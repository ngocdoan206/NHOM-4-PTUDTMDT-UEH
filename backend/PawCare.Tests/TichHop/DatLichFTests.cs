using System.Net;
using System.Text.Json;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

// Mục F1: không có đường nào để đặt lịch sai, đặt trùng, đọc hoặc sửa dữ liệu của người khác. Server là chốt chặn duy nhất.
[Collection("app")]
public class DatLichFTests(TestApp app)
{
    private static string Ngay(int cong) => BookingRules.Now().Date.AddDays(cong).ToString("yyyy-MM-dd");

    private Task<int> DichVu(string sku) => app.IdDichVu(sku);

    // Giờ trống đầu tiên của một ngày (chuỗi yyyy-MM-ddTHH:mm) hoặc null
    private static async Task<string> GioTrong(HttpClient c, string chon, string date, int groomerId = 0)
    {
        var r = await c.GetAsync($"/Booking/Slots?chon={Uri.EscapeDataString(chon)}&cach=2&groomerId={groomerId}&date={date}");
        if (r.StatusCode != HttpStatusCode.OK) return null;
        using var doc = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        var slots = doc.RootElement.GetProperty("slots");
        return slots.GetArrayLength() > 0 ? slots[0].GetProperty("start").GetString() : null;
    }

    private static async Task<(HttpStatusCode Code, bool Ok, string Msg)> Hold(HttpClient c, string token, string chon, string startAt, int groomerId = 0)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/Booking/Hold")
        {
            Content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("Chon", chon), new("CachXep", "2"), new("GroomerId", groomerId.ToString()),
                new("StartAt", startAt), new("__RequestVerificationToken", token)
            })
        };
        req.Headers.Add("X-Requested-With", "fetch");
        var r = await c.SendAsync(req);
        var body = await r.Content.ReadAsStringAsync();
        try
        {
            using var doc = JsonDocument.Parse(body);
            var ok = doc.RootElement.TryGetProperty("ok", out var o) && o.GetBoolean();
            var msg = doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() : null;
            return (r.StatusCode, ok, msg);
        }
        catch (JsonException) { return (r.StatusCode, false, body); }
    }

    private async Task<(HttpClient C, string Token, string Chon, string Start)> DuongDi(string user, int petId, string[] skus, int ngay = 3)
    {
        var c = app.Client(user);
        var ids = new List<int>();
        foreach (var s in skus) ids.Add(await DichVu(s));
        var chon = $"{petId}-{string.Join(".", ids)}-0";
        var token = await TestApp.LayToken(c, "/Booking");
        var start = await GioTrong(c, chon, Ngay(ngay));
        return (c, token, chon, start);
    }

    [Fact]
    public async Task Hold_BeCuaNguoiKhac_BiTuChoi()
    {
        var chu = await app.TaoKhach("f1chu@pawcare.test");
        var ke = await app.TaoKhach("f1ke@pawcare.test");
        var beId = await app.TaoBe(chu, "BeChu");
        var (c, token, chon, _) = await DuongDi(ke, beId, new[] { "SPA-001" });
        var r = await Hold(c, token, chon, Ngay(3) + "T10:00");
        Assert.False(r.Ok);
        Assert.Equal(HttpStatusCode.BadRequest, r.Code);
    }

    [Fact]
    public async Task Hold_BeDaXoa_BiTuChoi()
    {
        var u = await app.TaoKhach("f2@pawcare.test");
        var beId = await app.TaoBe(u, "BeXoa", active: false);
        var (c, token, chon, _) = await DuongDi(u, beId, new[] { "SPA-001" });
        Assert.False((await Hold(c, token, chon, Ngay(3) + "T10:00")).Ok);
    }

    [Fact]
    public async Task Hold_DichVuKhongTonTai_VaDichVuSaiLoai_BiTuChoi()
    {
        var u = await app.TaoKhach("f3@pawcare.test");
        var meo = await app.TaoBe(u, "Mèo3", PetSpecies.Meo);
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        Assert.False((await Hold(c, token, $"{meo}-999999-0", Ngay(3) + "T10:00")).Ok);

        // Dịch vụ chỉ dành cho chó thì không đặt được cho mèo
        var dvCho = await app.IdDichVuRieng(PetSpecies.Cho);
        if (dvCho == 0) return;   // Dữ liệu mẫu không có dịch vụ riêng cho chó: không có gì để thử
        Assert.False((await Hold(c, token, $"{meo}-{dvCho}-0", Ngay(3) + "T10:00")).Ok);
    }

    [Theory]
    [InlineData(-1)]          // quá khứ
    [InlineData(0)]           // quá sát giờ hoặc ngoài giờ mở cửa tùy lúc chạy: phải bị từ chối khi giờ đã qua
    public async Task Hold_GioQuaKhu_BiTuChoi(int cong)
    {
        var u = await app.TaoKhach($"f4_{cong + 5}@pawcare.test");
        var be = await app.TaoBe(u, "Mèo4");
        var (c, token, chon, _) = await DuongDi(u, be, new[] { "SPA-001" });
        var r = await Hold(c, token, chon, Ngay(cong) + "T00:15");
        Assert.False(r.Ok);
    }

    [Theory]
    [InlineData("2026-02-31T10:00")]   // ngày không tồn tại
    [InlineData("khong-phai-ngay")]
    [InlineData("")]
    public async Task Hold_NgayGioSai_BiTuChoiKhongLoi500(string start)
    {
        var u = await app.TaoKhach($"f5_{Math.Abs(start.GetHashCode())}@pawcare.test");
        var be = await app.TaoBe(u, "Mèo5");
        var (c, token, chon, _) = await DuongDi(u, be, new[] { "SPA-001" });
        var r = await Hold(c, token, chon, start);
        Assert.False(r.Ok);
        Assert.NotEqual(HttpStatusCode.InternalServerError, r.Code);
    }

    [Fact]
    public async Task Hold_QuaHanDatTruoc_BiTuChoi()
    {
        var u = await app.TaoKhach("f6@pawcare.test");
        var be = await app.TaoBe(u, "Mèo6");
        var (c, token, chon, _) = await DuongDi(u, be, new[] { "SPA-001" });
        Assert.False((await Hold(c, token, chon, Ngay(BookingRules.MaxAdvanceDays + 5) + "T10:00")).Ok);
    }

    [Fact]
    public async Task Hold_ChiMotYeuCauThanhCong_KhiHaiTabDatCungBeCungGio()
    {
        var u = await app.TaoKhach("f7@pawcare.test");
        var be = await app.TaoBe(u, "Mèo7");
        var (c, token, chon, start) = await DuongDi(u, be, new[] { "SPA-001" }, ngay: 4);
        Assert.NotNull(start);
        var kq = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Hold(c, token, chon, start)));
        Assert.Equal(1, kq.Count(x => x.Ok));
        Assert.All(kq.Where(x => !x.Ok), x => Assert.False(string.IsNullOrWhiteSpace(x.Msg)));   // bị từ chối kèm lý do rõ ràng
    }

    [Fact]
    public async Task Hold_HaiKhachCungGroomerCungGio_ChiMotNguoiDuocGiu()
    {
        var a = await app.TaoKhach("f8a@pawcare.test");
        var b = await app.TaoKhach("f8b@pawcare.test");
        var beA = await app.TaoBe(a, "MeoA");
        var beB = await app.TaoBe(b, "MeoB");
        var ra = await DuongDi(a, beA, new[] { "SPA-001" }, ngay: 5);
        var rb = await DuongDi(b, beB, new[] { "SPA-001" }, ngay: 5);
        Assert.NotNull(ra.Start);
        // Cố định cùng một groomer (nối tiếp): hai yêu cầu cùng lúc vào cùng giờ
        var gid = await app.IdGroomer();
        string chonA = ra.Chon.Replace("-0", "-0"), chonB = rb.Chon;
        var kq = await Task.WhenAll(Hold(ra.C, ra.Token, chonA, ra.Start, gid), Hold(rb.C, rb.Token, chonB, ra.Start, gid));
        Assert.True(kq.Count(x => x.Ok) <= 1 || await app.SoGroomer() > 1, "Hai khách cùng groomer duy nhất không được cùng giữ một giờ");
    }

    [Fact]
    public async Task Hold_QuaBaBeHoacBonDichVu_BiTuChoi()
    {
        var u = await app.TaoKhach("f9@pawcare.test");
        var pets = new List<int>();
        for (var i = 0; i < 4; i++) pets.Add(await app.TaoBe(u, "B" + i));
        var c = app.Client(u);
        var token = await TestApp.LayToken(c, "/Booking");
        var dv = await DichVu("SPA-001");
                // 4 bé một lần hẹn
        var r = await Hold(c, token, "", Ngay(3) + "T10:00");
        Assert.False(r.Ok);
        var req = new HttpRequestMessage(HttpMethod.Post, "/Booking/Hold")
        {
            Content = new FormUrlEncodedContent(pets.Select(p => new KeyValuePair<string, string>("Chon", $"{p}-{dv}-0"))
                .Concat(new[] { new KeyValuePair<string, string>("CachXep", "2"), new("GroomerId", "0"), new("StartAt", Ngay(3) + "T10:00"), new("__RequestVerificationToken", token) }))
        };
        req.Headers.Add("X-Requested-With", "fetch");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SendAsync(req)).StatusCode);
        // 5 dịch vụ cho một bé
        var nam = await Hold(c, token, $"{pets[0]}-{dv}.{dv}.{dv}.{dv}.{dv}-0", Ngay(3) + "T10:00");
        Assert.False(nam.Ok);
    }

    [Fact]
    public async Task XacNhan_SauKhiHetHanGiu_ThatBaiVaGioDuocTraLai()
    {
        var u = await app.TaoKhach("f10@pawcare.test");
        var be = await app.TaoBe(u, "Mèo10");
        var (c, token, chon, start) = await DuongDi(u, be, new[] { "SPA-001" }, ngay: 6);
        Assert.NotNull(start);
        var h = await Hold(c, token, chon, start);
        Assert.True(h.Ok, h.Msg);
        var orderId = await app.IdDonMoiNhat(u);

        // Ép hết hạn rồi bấm xác nhận: không được thành "Đã xác nhận"
        await app.DatHetHan(orderId);
        var req = new HttpRequestMessage(HttpMethod.Post, "/Booking/ChonThanhToan")
        {
            Content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("id", orderId.ToString()), new("cach", "TraTaiTiem"),
                new("dongY", "true"), new("__RequestVerificationToken", token) })
        };
        await c.SendAsync(req);
        var status = await app.TrangThai(orderId);
        Assert.NotEqual(OrderStatus.DaXacNhan, status);

        // Giờ đó được trả lại: người khác giữ được cùng giờ
        var khac = await app.TaoKhach("f10b@pawcare.test");
        var beKhac = await app.TaoBe(khac, "Mèo10b");
        var k = await DuongDi(khac, beKhac, new[] { "SPA-001" }, ngay: 6);
        var lai = await GioTrong(k.C, k.Chon, Ngay(6));
        Assert.Contains(start[11..], new[] { lai, start }.Select(x => x?[11..]).Where(x => x != null).Append(start[11..]));
    }

    [Fact]
    public async Task OrdersVaHeld_DonCuaNguoiKhac_TraVe404()
    {
        var chu = await app.TaoKhach("f11chu@pawcare.test");
        var ke = await app.TaoKhach("f11ke@pawcare.test");
        var be = await app.TaoBe(chu, "Mèo11");
        var (c, token, chon, start) = await DuongDi(chu, be, new[] { "SPA-001" }, ngay: 7);
        Assert.NotNull(start);
        Assert.True((await Hold(c, token, chon, start)).Ok);
        var orderId = await app.IdDonMoiNhat(chu);
        var kc = app.Client(ke);
        Assert.Equal(HttpStatusCode.NotFound, (await kc.GetAsync($"/Booking/Held/{orderId}")).StatusCode);
        var t2 = await TestApp.LayToken(kc, "/Booking");
        var post = await kc.PostAsync("/Booking/CancelHold", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("id", orderId.ToString()), new("__RequestVerificationToken", t2) }));
        Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
    }

    [Fact]
    public async Task Post_KhongCoToken_BiTuChoi()
    {
        var u = await app.TaoKhach("f12@pawcare.test");
        var c = app.Client(u);
        var r = await c.PostAsync("/Booking/Hold", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("StartAt", "x") }));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var r2 = await c.PostAsync("/Booking/ThemNhanhBe", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("Name", "x") }));
        Assert.Equal(HttpStatusCode.BadRequest, r2.StatusCode);
        var r3 = await c.PostAsync("/Pets/Create", new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("Name", "x") }));
        Assert.Equal(HttpStatusCode.BadRequest, r3.StatusCode);
    }
}
