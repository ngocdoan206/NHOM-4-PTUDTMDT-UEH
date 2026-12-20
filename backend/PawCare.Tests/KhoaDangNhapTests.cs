using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests;

// Kiểm thử tạm khóa đăng nhập trên SQL Server LocalDB; mỗi ca dùng một CSDL tạm, xóa sau khi chạy.
public class KhoaDangNhapTests : IAsyncLifetime
{
    private const string Email = "khach@test.vn";
    private const string MatKhau = "Dung@1234";

    private readonly ServiceProvider _sp;
    private readonly IServiceScope _scope;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly KhoaDangNhap _khoa;

    public KhoaDangNhapTests()
    {
        var goc = Environment.GetEnvironmentVariable("PAWCARE_TEST_CHUOI_KET_NOI")
                  ?? "Server=(localdb)\\mssqllocaldb;Trusted_Connection=True;TrustServerCertificate=True";
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<IdentityOptions>(o => o.Stores.MaxLengthForKeys = 128);   // giống ứng dụng thật (xem TestDbOptions)
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer($"{goc};Database=PawCare_Test_{Guid.NewGuid():N}"));
        services.AddIdentityCore<ApplicationUser>(o => KhoaDangNhap.CauHinh(o.Lockout))
            .AddEntityFrameworkStores<ApplicationDbContext>();
        _sp = services.BuildServiceProvider();
        _scope = _sp.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        _users = _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        // UserManager tính LockoutEnd theo giờ thật nên dịch vụ cũng dùng giờ thật
        _khoa = new KhoaDangNhap(_users, new MemoryCache(new MemoryCacheOptions()), TimeProvider.System);
    }

    public async Task InitializeAsync()
    {
        await _db.Database.EnsureCreatedAsync();
        var tao = await _users.CreateAsync(new ApplicationUser { UserName = Email, Email = Email, FullName = "Khách thử" }, MatKhau);
        Assert.True(tao.Succeeded);
    }

    public async Task DisposeAsync()
    {
        await _db.Database.EnsureDeletedAsync();
        _scope.Dispose();
        await _sp.DisposeAsync();
    }

    [Fact]
    public async Task TaiKhoanMoi_CoBatKhoa()
    {
        var user = await _users.FindByEmailAsync(Email);
        Assert.True(user.LockoutEnabled);
    }

    [Fact]
    public async Task SaiNamLan_BiKhoa_NhapDungVanBiChan_HetHanThiVaoDuoc()
    {
        for (var i = 0; i < 4; i++) Assert.False((await _khoa.KiemTraAsync(Email, "sai")).BiKhoa);
        var lan5 = await _khoa.KiemTraAsync(Email, "sai");
        Assert.Equal(15, lan5.SoPhutConLai);

        var dungTrongLucKhoa = await _khoa.KiemTraAsync(Email, MatKhau);
        Assert.True(dungTrongLucKhoa.BiKhoa);
        Assert.False(dungTrongLucKhoa.Dung);

        await _users.SetLockoutEndDateAsync(lan5.User, DateTimeOffset.UtcNow.AddMinutes(-1));
        Assert.True((await _khoa.KiemTraAsync(Email, MatKhau)).Dung);
    }

    [Fact]
    public async Task EmailKhongTonTai_ThongBaoKhoaGiongNhu_TaiKhoanThat()
    {
        for (var i = 0; i < 4; i++) Assert.False((await _khoa.KiemTraAsync("khong@co.vn", "sai")).BiKhoa);
        Assert.Equal(15, (await _khoa.KiemTraAsync("khong@co.vn", "sai")).SoPhutConLai);
    }

    [Fact]
    public void SoPhutConLai_LamTronLen()
    {
        var gio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var khoa = new KhoaDangNhap(_users, new MemoryCache(new MemoryCacheOptions()), gio);
        Assert.Equal(15, khoa.SoPhutConLai(gio.GetUtcNow().AddSeconds(14 * 60 + 1)));
        Assert.Equal(1, khoa.SoPhutConLai(gio.GetUtcNow().AddSeconds(5)));
        Assert.Equal(0, khoa.SoPhutConLai(gio.GetUtcNow().AddSeconds(-5)));
        Assert.Equal(0, khoa.SoPhutConLai(null));
    }
}
