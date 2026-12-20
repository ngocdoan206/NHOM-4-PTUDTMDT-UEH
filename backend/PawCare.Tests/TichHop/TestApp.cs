using Microsoft.EntityFrameworkCore;
using PawCare.Web.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PawCare.Web.Data;

namespace PawCare.Tests.TichHop;

// Dựng cả ứng dụng với database LocalDB RIÊNG (tên ngẫu nhiên, xóa khi xong), không chạm database dev.
// Đăng nhập giả bằng header X-Test-User (id người dùng); thiếu header thì coi như chưa đăng nhập và chuyển về trang Đăng nhập.
// Collection dùng chung để cả bộ test chỉ dựng một ứng dụng.
public class TestApp : WebApplicationFactory<PawCare.Web.Services.CareService>, IAsyncLifetime
{
    public const string Scheme = "Test";
    // Mật khẩu tài khoản thử: sinh ngẫu nhiên mỗi lần chạy, không có giá trị cố định trong mã
    public static readonly string MatKhauTest = "Mk" + Guid.NewGuid().ToString("N")[..12] + "9";
    private readonly string _dbName = "PawCareTest_" + Guid.NewGuid().ToString("N");
    public string ConnectionString => $"{TestDbOptions.GocKetNoi};Database={_dbName}";

    public TestApp()
    {
        // Tạo schema trước khi ứng dụng khởi động (seed chạy ngay lúc khởi động và cần bảng đã có)
        // Model phải giống ứng dụng thật (xem TestDbOptions); không bỏ qua cảnh báo model
        using var db = new ApplicationDbContext(TestDbOptions.Tao(ConnectionString));
        db.Database.Migrate();
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
        builder.ConfigureTestServices(s =>
        {
            s.AddAuthentication(o => { o.DefaultAuthenticateScheme = Scheme; o.DefaultChallengeScheme = Scheme; o.DefaultScheme = Scheme; })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(Scheme, _ => { });
        });
    }

    public HttpClient Client(string userId = null)
    {
        var c = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        if (userId != null) c.DefaultRequestHeaders.Add("X-Test-User", userId);
        return c;
    }

    public async Task<T> WithDb<T>(Func<ApplicationDbContext, Task<T>> f)
    {
        using var scope = Services.CreateScope();
        return await f(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    // Tạo tài khoản khách và vài bé; trả về id
    public async Task<string> TaoKhach(string tenEmail)
    {
        using var scope = Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var u = new ApplicationUser { UserName = tenEmail, Email = tenEmail, EmailConfirmed = true, FullName = tenEmail };
        var r = await um.CreateAsync(u, TestApp.MatKhauTest);
        if (!r.Succeeded) throw new Exception(string.Join(";", r.Errors.Select(e => e.Code)));
        return u.Id;
    }

    public Task<int> TaoBe(string ownerId, string ten, PetSpecies loai = PetSpecies.Meo, decimal kg = 4m, CoatLength lg = CoatLength.Ngan, bool active = true) =>
        WithDb(async db =>
        {
            var p = new Pet { OwnerId = ownerId, Name = ten, Species = loai, WeightKg = kg, Coat = lg, IsActive = active };
            db.Pets.Add(p);
            await db.SaveChangesAsync();
            return p.Id;
        });

    // Lấy mã chống giả mạo (cookie đi kèm client) từ một trang GET
    public static async Task<string> LayToken(HttpClient c, string url)
    {
        var html = await c.GetStringAsync(url);
        var m = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        return m.Success ? m.Groups[1].Value : throw new Exception("Không thấy token ở " + url);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        var opt = TestDbOptions.Tao(ConnectionString);
        await using var db = new ApplicationDbContext(opt);
        await db.Database.EnsureDeletedAsync();   // Chỉ xóa database test có tên PawCareTest_<guid> do chính lớp này tạo
    }
}

public class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> o, ILoggerFactory l, UrlEncoder e)
    : AuthenticationHandler<AuthenticationSchemeOptions>(o, l, e)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User", out var id) || string.IsNullOrEmpty(id)) return Task.FromResult(AuthenticateResult.NoResult());
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, id.ToString()), new(ClaimTypes.Name, id.ToString()) };
        // Header X-Test-Role (tùy chọn) gán vai trò, ví dụ Admin
        if (Request.Headers.TryGetValue("X-Test-Role", out var role) && !string.IsNullOrEmpty(role)) claims.Add(new Claim(ClaimTypes.Role, role.ToString()));
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }

    // Giống ứng dụng thật: chưa đăng nhập thì chuyển về trang Đăng nhập kèm returnUrl
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Redirect("/Account/Login?ReturnUrl=" + Uri.EscapeDataString(Request.Path + Request.QueryString));
        return Task.CompletedTask;
    }
}

[CollectionDefinition("app")]
public class AppCollection : ICollectionFixture<TestApp> { }

public static class HttpClientEx
{
    // Tải trang và giải mã HTML (Razor mã hóa chữ có dấu thành &#x...;) để so sánh chữ tiếng Việt
    public static async Task<string> Html(this HttpClient c, string url) => System.Net.WebUtility.HtmlDecode(await c.GetStringAsync(url));
}

public static class TestDbEx
{
    public static Task<int> IdDichVu(this TestApp a, string sku) => a.WithDb(db => db.Products.Where(p => p.Sku == sku).Select(p => p.Id).FirstAsync());
    public static Task<int> IdDichVuRieng(this TestApp a, PetSpecies sp) =>
        a.WithDb(db => db.Products.Where(p => p.Type == ItemType.DichVu && p.Species == sp).Select(p => p.Id).FirstOrDefaultAsync());
    public static Task<int> IdGroomer(this TestApp a) => a.WithDb(db => db.Groomers.Where(g => g.IsActive).OrderBy(g => g.Id).Select(g => g.Id).FirstAsync());
    public static Task<int> SoGroomer(this TestApp a) => a.WithDb(db => db.Groomers.CountAsync(g => g.IsActive));
    public static Task<int> IdDonMoiNhat(this TestApp a, string userId) => a.WithDb(db => db.Orders.Where(o => o.UserId == userId).OrderByDescending(o => o.Id).Select(o => o.Id).FirstAsync());
    public static Task<OrderStatus> TrangThai(this TestApp a, int orderId) => a.WithDb(db => db.Orders.Where(o => o.Id == orderId).Select(o => o.Status).FirstAsync());
    public static Task<int> DatHetHan(this TestApp a, int orderId) => a.WithDb(async db =>
    {
        var o = await db.Orders.FirstAsync(x => x.Id == orderId);
        o.HoldExpiresAt = PawCare.Web.Services.BookingRules.Now().AddMinutes(-1);
        return await db.SaveChangesAsync();
    });
    public static Task<int> SoBeDangHoatDong(this TestApp a, string userId) => a.WithDb(db => db.Pets.CountAsync(p => p.OwnerId == userId && p.IsActive));
}

public static class TestDbEx2
{
    // Chỉ để lại một groomer làm được dịch vụ này; trả về hàm khôi phục
    public static async Task<Func<Task>> ChiMotGroomer(this TestApp a, string sku)
    {
        var (giu, tat) = await a.WithDb(async db =>
        {
            var dsDo = await db.Groomers.Where(g => g.IsActive && g.Services.Any(s => s.Product.Sku == sku)).OrderBy(g => g.Id).Select(g => g.Id).ToListAsync();
            var hoatDong = await db.Groomers.Where(g => g.IsActive).Select(g => g.Id).ToListAsync();
            return (dsDo[0], hoatDong.Where(i => i != dsDo[0]).ToList());
        });
        await a.WithDb(db => db.Groomers.Where(g => tat.Contains(g.Id)).ExecuteUpdateAsync(s => s.SetProperty(g => g.IsActive, false)));
        return async () => { await a.WithDb(db => db.Groomers.Where(g => tat.Contains(g.Id)).ExecuteUpdateAsync(s => s.SetProperty(g => g.IsActive, true))); };
    }
}
