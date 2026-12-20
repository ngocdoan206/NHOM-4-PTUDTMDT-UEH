using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Tests.TichHop;

// Rà soát web (mục 12): SEO cơ bản và một thẻ h1 ở trang tài khoản. Địa chỉ gốc trong test lấy từ appsettings.Development.json (Site:BaseUrl).
[Collection("app")]
public class SeoTests(TestApp app)
{
    private const string Goc = "http://localhost:5211";

    private static int DemH1(string html) => Regex.Matches(html, "<h1[\\s>]", RegexOptions.IgnoreCase).Count;

    [Theory]
    [InlineData("/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task TrangTaiKhoan_CoDungMotH1(string url)
    {
        var c = app.Client();
        var r = await c.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(1, DemH1(await r.Content.ReadAsStringAsync()));
    }

    // Trang Xác thực email chỉ mở được khi đang có email chờ xác thực trong phiên, nên kiểm tra trực tiếp mã nguồn view
    [Fact]
    public void TrangXacThucEmail_CoDungMotH1()
    {
        var thuMuc = AppContext.BaseDirectory;
        while (thuMuc != null && !File.Exists(Path.Combine(thuMuc, "PawCare.slnx"))) thuMuc = Path.GetDirectoryName(thuMuc);
        Assert.NotNull(thuMuc);
        var view = File.ReadAllText(Path.Combine(thuMuc!, "PawCare.Web", "Views", "Account", "XacThucEmail.cshtml"));
        Assert.Equal(1, DemH1(view));
    }

    [Fact]
    public async Task Robots_200_KhongLietKeDuongDanQuanTri_CoSitemap()
    {
        var r = await app.Client().GetAsync("/robots.txt");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.StartsWith("text/plain", r.Content.Headers.ContentType!.ToString());
        var noiDung = await r.Content.ReadAsStringAsync();
        Assert.DoesNotContain("admin", noiDung, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Disallow", noiDung);
        Assert.Contains($"Sitemap: {Goc}/sitemap.xml", noiDung);
    }

    [Fact]
    public async Task Sitemap_LaXmlHopLe_ChiCoTrangCongKhai()
    {
        var c = app.Client();
        var r = await c.GetAsync("/sitemap.xml");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var doc = XDocument.Parse(await r.Content.ReadAsStringAsync());   // không phải XML hợp lệ thì ném lỗi
        var ns = doc.Root!.Name.Namespace;
        var loc = doc.Descendants(ns + "loc").Select(x => x.Value).ToList();

        Assert.Contains($"{Goc}/", loc);
        Assert.Contains($"{Goc}/Products", loc);
        Assert.Contains($"{Goc}/LoTrinh", loc);
        Assert.Contains(loc, u => u.StartsWith($"{Goc}/Products/Details/"));
        Assert.Contains(loc, u => u.StartsWith($"{Goc}/ChinhSach/"));
        Assert.All(loc, u => Assert.StartsWith(Goc + "/", u));
        foreach (var rieng in new[] { "/Account", "/Cart", "/Checkout", "/Orders", "/Booking", "/Admin", "/Pets", "/ThanhVien", "/Identity" })
            Assert.DoesNotContain(loc, u => u.StartsWith(Goc + rieng, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Sitemap_ChiLietKeSanPhamDangBan()
    {
        var an = await app.WithDb(async db =>
        {
            var p = db.Products.First(x => x.IsActive);
            p.IsActive = false;
            await db.SaveChangesAsync();
            return p.Id;
        });
        try
        {
            var xml = await app.Client().GetStringAsync("/sitemap.xml");
            Assert.DoesNotContain($"/Products/Details/{an}<", xml);
        }
        finally
        {
            await app.WithDb(db => db.Products.Where(x => x.Id == an).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, true)));
        }
    }

    [Fact]
    public async Task TrangCongKhai_CoMoTaRieng_Canonical_VaOpenGraph()
    {
        var html = await app.Client().Html("/Products");
        Assert.Contains("<meta name=\"description\" content=\"Bảng dịch vụ", html);
        Assert.Contains($"<link rel=\"canonical\" href=\"{Goc}/Products\"", html);
        Assert.Contains("property=\"og:title\"", html);
        Assert.Contains("property=\"og:description\"", html);
        Assert.Contains("property=\"og:type\" content=\"website\"", html);
        Assert.Contains($"property=\"og:url\" content=\"{Goc}/Products\"", html);
        Assert.DoesNotContain("noindex", html);
        Assert.Contains("<html lang=\"vi\"", html);
    }

    [Fact]
    public async Task TrangKhongCoMoTaRieng_DungMoTaMacDinh()
    {
        var html = await app.Client().Html("/Account/Login");
        Assert.Contains("<meta name=\"description\" content=\"PawCare: tiệm spa", html);
    }

    [Fact]
    public async Task CanonicalKhongTinHeaderHost()
    {
        var c = app.Client();
        var req = new HttpRequestMessage(HttpMethod.Get, "/Products");
        req.Headers.Host = "ke-xau.example";
        var html = System.Net.WebUtility.HtmlDecode(await (await c.SendAsync(req)).Content.ReadAsStringAsync());
        Assert.DoesNotContain("ke-xau.example", html);
        Assert.Contains($"href=\"{Goc}/Products\"", html);
    }

    [Fact]
    public async Task TrangRiengTu_Cart_Login_Admin_CoNoindex_KhongCanonical()
    {
        var khach = await app.TaoKhach("seo1@pawcare.test");
        var c = app.Client(khach);
        foreach (var url in new[] { "/Cart", "/Account/Login", "/Pets" })
        {
            // Đã đăng nhập thì /Account/Login chuyển đi nơi khác nên trang đăng nhập đọc bằng client chưa đăng nhập
            var html = await (url == "/Account/Login" ? app.Client() : c).Html(url);
            Assert.Contains("<meta name=\"robots\" content=\"noindex, nofollow\"", html);
            Assert.DoesNotContain("rel=\"canonical\"", html);
            Assert.DoesNotContain("property=\"og:url\"", html);
        }

        var admin = app.Client(khach);
        admin.DefaultRequestHeaders.Add("X-Test-Role", "Admin");
        var trangAdmin = await admin.Html("/Admin");
        Assert.Contains("<meta name=\"robots\" content=\"noindex, nofollow\"", trangAdmin);
    }

    [Fact]
    public async Task ThieuSiteBaseUrl_KhongSinhCanonicalVaOgUrl_SitemapTra404()
    {
        using var khongGoc = app.WithWebHostBuilder(b => b.UseSetting("Site:BaseUrl", ""));
        var c = khongGoc.CreateClient(new() { AllowAutoRedirect = false });

        var html = await c.GetStringAsync("/Products");
        Assert.DoesNotContain("rel=\"canonical\"", html);
        Assert.DoesNotContain("property=\"og:url\"", html);
        Assert.Contains("property=\"og:title\"", html);   // các thẻ không cần địa chỉ tuyệt đối vẫn có

        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/sitemap.xml")).StatusCode);
        var robots = await c.GetStringAsync("/robots.txt");
        Assert.DoesNotContain("Sitemap:", robots);
    }
}

