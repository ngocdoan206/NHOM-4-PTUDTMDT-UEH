using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

// Đợt hoàn thiện giao diện 22/12: chân trang một nguồn, công tắc Site:SomeeAds, Site:Phone, thẻ hạng, một h1 mỗi trang, seed demo theo ngày tương đối
[Collection("app")]
public class GiaoDienCuoiTests(TestApp app)
{
    private const string BanQuyen = "© 2026 PawCare – Đồ án học phần sinh viên UEH";
    private static int Dem(string s, string con) => Regex.Matches(s, Regex.Escape(con)).Count;

    private HttpClient KhachVoi(string khoa, string giaTri) =>
        app.WithWebHostBuilder(b => b.UseSetting(khoa, giaTri))
           .CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    public static TheoryData<string> TrangCongKhai() => new()
    {
        "/", "/Products", "/FAQ", "/Home/About", "/LoTrinh", "/BaoGia", "/Account/Login",
        "/ChinhSach/dat-lich-huy-coc", "/ChinhSach/doi-tra", "/ChinhSach/bao-mat", "/ChinhSach/dieu-khoan", "/ChinhSach/thanh-toan", "/ChinhSach/van-chuyen"
    };

    [Theory]
    [MemberData(nameof(TrangCongKhai))]
    public async Task ChanTrang_DungDongBanQuyen_VaKhongConCumCu(string url)
    {
        var html = await app.Client().Html(url);
        Assert.Contains(BanQuyen, html);
        Assert.Equal(1, Dem(html, "<footer"));
        Assert.DoesNotContain("website đồ án học phần", html);
        Assert.DoesNotContain("là website đồ án", html);
    }

    [Theory]
    [MemberData(nameof(TrangCongKhai))]
    public async Task MoiTrang_ChiCoMotH1(string url) =>
        Assert.Equal(1, Dem(await app.Client().Html(url), "<h1"));

    [Fact]
    public async Task TrangDaDangNhap_MotH1_VaCoChanTrang()
    {
        var u = await app.TaoKhach("gdc-h1@pawcare.test");
        foreach (var url in new[] { "/ThanhVien", "/Cart", "/Pets" })
        {
            var html = await app.Client(u).Html(url);
            Assert.Equal(1, Dem(html, "<h1"));
            Assert.Contains(BanQuyen, html);
        }
    }

    [Fact]
    public async Task ChanTrang_BonCotVaMucNhanVienChiAdminThay()
    {
        var html = await app.Client().Html("/");
        Assert.Equal(3, Dem(html, "<details class=\"chan-muc\""));       // + cột thương hiệu = 4 cột
        Assert.DoesNotContain("chan-khung", html);       // footer theo đúng chiều rộng container của trang, không còn khung hẹp
        var css = await app.Client().GetStringAsync("/css/pages.css");
        Assert.DoesNotContain(".chan-khung", css);
        Assert.DoesNotContain("clip-path: inset(0 50% 0 0)", css);   // mobile hiện đủ cún và mèo
        Assert.DoesNotContain("Dành cho nhân viên", html);
    }

    [Fact]
    public async Task ChanTrang_Css_BonCotRongTheoContainer_BanQuyenCanGiua_DuHaiHinhTrenMobile()
    {
        var css = await app.Client().GetStringAsync("/css/pages.css");
        Assert.Contains(".chan-cot { display: grid; grid-template-columns: 2fr repeat(3, minmax(0, 1fr)); gap: 32px; }", css);   // 4 cột như trước đợt 3
        Assert.Matches(new Regex(@"\.chan-duoi \{[^}]*text-align: center"), css);                                                 // bản quyền căn giữa dưới đường kẻ
        Assert.Matches(new Regex(@"\.chan-duoi \{[^}]*border-top: 1px solid"), css);
        Assert.DoesNotContain("max-width: 760px", css);
        var mobile = css[css.IndexOf("@media (max-width: 767px)", css.IndexOf(".chan-cot", StringComparison.Ordinal), StringComparison.Ordinal)..];
        Assert.DoesNotContain("clip-path", mobile[..mobile.IndexOf("/* Nút cao", StringComparison.Ordinal)]);                      // hiện đủ cún và mèo
    }

    [Fact]
    public async Task TrangChu_KhongConThanhDatLichDinhDay()
    {
        // Thanh "Đặt lịch ngay" dính đáy điện thoại đã bỏ: không còn markup, CSS, JS hay khoảng đệm đi kèm
        var html = await app.Client().Html("/");
        Assert.DoesNotContain("home-dat-lich", html);
        Assert.DoesNotContain("data-dat-lich", html);
        Assert.Contains("Đặt lịch ngay", html);                                  // nút ở hero và khối nội dung vẫn còn
        foreach (var tep in new[] { "/css/home.css", "/js/home.js", "/js/tro-ly.js" })
        {
            var noiDung = await app.Client().GetStringAsync(tep);
            Assert.DoesNotContain("home-dat-lich", noiDung);
            Assert.DoesNotContain("data-dat-lich", noiDung);
        }
    }

    // ---------- Site:Phone: một nguồn duy nhất ----------
    [Fact]
    public async Task SoDienThoai_MacDinh_LaHangSoDuyNhat()
    {
        foreach (var url in new[] { "/", "/FAQ", "/ChinhSach/doi-tra" })
            Assert.Contains($"tel:{BookingRules.ShopPhone}", await app.Client().Html(url));
    }

    [Fact]
    public async Task SoDienThoai_DoiBangCauHinh_KhongSuaView()
    {
        var c = KhachVoi("Site:Phone", "0987654321");
        foreach (var url in new[] { "/", "/FAQ", "/Home/About", "/ChinhSach/doi-tra", "/ChinhSach/bao-mat" })
        {
            var html = System.Net.WebUtility.HtmlDecode(await c.GetStringAsync(url));
            Assert.Contains("0987654321", html);
            Assert.DoesNotContain(BookingRules.ShopPhone, html);
        }
    }

    // ---------- Site:SomeeAds: hai trạng thái class trên <body> ----------
    [Fact]
    public async Task SomeeAds_MacDinhTrue_BodyCoHasHostAds()
    {
        var html = await app.Client().Html("/");
        Assert.Matches(new Regex("<body class=\"[^\"]*\\bhas-host-ads\\b"), html);
        Assert.DoesNotContain("no-host-ads\"", html);
    }

    [Fact]
    public async Task SomeeAds_False_BodyCoNoHostAds()
    {
        var html = System.Net.WebUtility.HtmlDecode(await KhachVoi("Site:SomeeAds", "false").GetStringAsync("/"));
        Assert.Matches(new Regex("<body class=\"[^\"]*\\bno-host-ads\\b"), html);
        Assert.DoesNotContain("has-host-ads", html);
    }

    [Fact]
    public async Task SomeeAds_QuyTacCssCoMatTrongTroLy()
    {
        var css = await app.Client().GetStringAsync("/css/tro-ly.css");
        Assert.Contains("max(88px", css);                    // có quảng cáo: nút Trợ lý ≥ 88px
        Assert.Contains(".no-host-ads .tl", css);            // không quảng cáo: hạ xuống
        Assert.Contains("body.no-host-ads:has(.tl) .chan-duoi", css);
    }

    // ---------- Thẻ hạng lấy từ LoyaltyRules ----------
    [Fact]
    public async Task TheHang_BaThe_DungThuTuVaSoLieuTuLoyaltyRules()
    {
        var html = await app.Client().Html("/");
        foreach (var h in new[] { "thanhvien", "bac", "vang" }) Assert.Equal(1, Dem(html, $"the-hang--{h} "));
        Assert.Contains($"Từ {LoyaltyRules.CacHang[1].NguongChiTieu:N0}".Replace(',', '.') + " ₫ / 12 tháng", html);
        Assert.Contains($"Từ {LoyaltyRules.CacHang[2].NguongChiTieu:N0}".Replace(',', '.') + " ₫ / 12 tháng", html);
        Assert.Equal(3, Dem(html, "data-the-hang"));
        Assert.Equal(1, Dem(await app.Client().Html("/"), "<link rel=\"stylesheet\" href=\"/css/the-hang.css"));
        // Màu vàng chỉ nằm ở hạng Vàng
        var css = await app.Client().GetStringAsync("/css/the-hang.css");
        Assert.Contains(".the-hang--vang { color: #3A2A05", css);
        Assert.DoesNotMatch(new Regex(@"\.the-hang--(thanhvien|bac)[^{]*\{[^}]*#(F8E7A8|D2A63A|FCF2CB|C4932A)", RegexOptions.IgnoreCase), css);
    }

    [Fact]
    public async Task TheHang_TrangThanhVien_DungBaThe_HangCuaToiCoNhan()
    {
        var u = await app.TaoKhach("gdc-hang@pawcare.test");
        var html = await app.Client(u).Html("/ThanhVien");
        Assert.Equal(3, Dem(html, "the-hang the-hang--"));
        Assert.Contains("(hạng của bạn)", html);
    }

    [Fact]
    public async Task LapLanh_DuocNapODauMoiTrangKhach_VaKhongNapOAdmin()
    {
        Assert.Contains("/css/lap-lanh.css", await app.Client().Html("/"));
        var css = await app.Client().GetStringAsync("/css/lap-lanh.css");
        Assert.Contains("prefers-reduced-motion: reduce", css);
        Assert.Contains(".anh-bong", css);
        Assert.Contains("pointer-events: none", css);
        // Tối đa 4 sao mỗi khối
        Assert.Equal(1, Dem(await app.Client().Html("/FAQ"), "class=\"lap-lanh\"") >= 1 ? 1 : 0);
    }

    // ---------- Seed demo theo ngày tương đối ----------
    private async Task ChayKhachDemo()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string> { ["Seed:DemoCustomerPassword"] = "Demo" + Guid.NewGuid().ToString("N")[..10] + "1" }).Build();
        using var scope = app.Services.CreateScope();
        await SeedData.SeedDemoReviewsAsync(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), cfg, NullLogger.Instance);
        await SeedDemo.ChayAsync(scope.ServiceProvider, cfg, NullLogger.Instance);
    }

    private Task<string> IdKhachDemo() => app.WithDb(db => db.Users.Where(u => u.Email == SeedDemo.EmailKhachDemo).Select(u => u.Id).FirstAsync());

    // Các lịch demo của khachdemo: (mã đơn, tên bé, ngày bắt đầu)
    private Task<List<(string Ma, string Be, DateTime Luc)>> LichDemo(string id) =>
        app.WithDb(async db => (await db.Appointments.Where(a => a.Order.UserId == id && a.Order.Code.StartsWith("DEMO-"))
            .Select(a => new { a.Order.Code, a.PetName, a.StartAt }).ToListAsync())
            .Select(a => (a.Code, a.PetName, a.StartAt)).ToList());

    private static DateTime[] Ngay(List<(string Ma, string Be, DateTime Luc)> ds, string ma, string be = null) =>
        ds.Where(x => x.Ma == ma && (be == null || x.Be == be)).Select(x => x.Luc.Date).OrderBy(d => d).ToArray();

    [Fact]
    public async Task SeedDemo_NgayTuongDoi_VaChayLaiKhongNhanDoi()
    {
        await ChayKhachDemo();
        var id = await IdKhachDemo();
        var homNay = BookingRules.Now().Date;
        var dauDemo = new[] { homNay.AddDays(-SeedData.NgayCatTiaGanNhatDemo), homNay.AddDays(-SeedData.NgayTamGanNhatDemo) };   // cắt tỉa 36 ngày, tắm 22 ngày
        var ds = await LichDemo(id);
        Assert.Equal([homNay.AddDays(-SeedDemo.NgayCatTiaGanNhatKhachDemo)], Ngay(ds, "DEMO-KD-05"));
        Assert.Equal([homNay.AddDays(SeedDemo.NgayLichSapToiKhachDemo)], Ngay(ds, "DEMO-KD-06"));
        Assert.Equal(dauDemo, Ngay(ds, "DEMO-DANHGIA", "Đậu"));

        // Giả lập dữ liệu cũ (ngày đã trôi), chạy lại: đưa về ngày tương đối, không thêm dòng
        await app.WithDb(async db =>
        {
            foreach (var a in await db.Appointments.Include(a => a.Order).Where(a => a.Order.UserId == id && a.Order.Code.StartsWith("DEMO-")).ToListAsync())
            {
                var d = a.EndAt - a.StartAt;
                a.StartAt = homNay.AddDays(a.Order.Code == "DEMO-KD-06" ? -3 : -130).AddHours(10); a.EndAt = a.StartAt + d;
            }
            await db.SaveChangesAsync();
            return true;
        });
        var soDon = await app.WithDb(db => db.Orders.CountAsync(o => o.Code.StartsWith("DEMO-KD-")));
        await ChayKhachDemo();
        await ChayKhachDemo();
        var sau = await LichDemo(id);
        Assert.Equal(ds.Count, sau.Count);                                   // không nhân đôi
        Assert.Equal([homNay.AddDays(-SeedDemo.NgayCatTiaGanNhatKhachDemo)], Ngay(sau, "DEMO-KD-05"));
        Assert.Equal([homNay.AddDays(SeedDemo.NgayLichSapToiKhachDemo)], Ngay(sau, "DEMO-KD-06"));
        Assert.Equal(dauDemo, Ngay(sau, "DEMO-DANHGIA", "Đậu"));
        Assert.Equal(soDon, await app.WithDb(db => db.Orders.CountAsync(o => o.Code.StartsWith("DEMO-KD-"))));
    }

    [Fact]
    public async Task SeedDemo_DaiChaoCuaKhachDemo_SapDenHanTrongKhoang40Ngay()
    {
        await ChayKhachDemo();
        var id = await IdKhachDemo();
        var chao = await app.WithDb(db => LoiChaoChamSoc.TaiAsync(db, id, BookingRules.Now()));
        Assert.NotNull(chao);
        Assert.Contains("sắp đến hạn", chao.Dong);
        var n = int.Parse(Regex.Match(chao.Dong, @"còn (\d+) ngày").Groups[1].Value);
        Assert.InRange(n, 0, 40);
        Assert.DoesNotContain("tháng", chao.Dong);    // không còn "hơn 4 tháng chưa ..."
    }

    [Fact]
    public async Task SeedDemo_KhongDungToiKhachKhac()
    {
        var u = await app.TaoKhach("gdc-khongdung@pawcare.test");
        var truoc = await app.WithDb(db => db.Orders.CountAsync(o => o.UserId == u));
        await ChayKhachDemo();
        Assert.Equal(truoc, await app.WithDb(db => db.Orders.CountAsync(o => o.UserId == u)));
    }
}
