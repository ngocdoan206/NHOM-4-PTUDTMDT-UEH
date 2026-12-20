using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Tests.TichHop;

// Chạy ứng dụng thật qua Program.cs ở môi trường Production giả lập để chắc chắn cờ Seed:KhachDemo:Enabled được nối vào lúc khởi động.
// Không gọi thẳng SeedKhachDemo (SeedKhachDemoTests đã kiểm tra logic nạp); test này bắt lỗi "seed có mặt nhưng không được gọi"
// hoặc "gói triển khai build từ mã cũ".
//
// An toàn: ContentRoot trỏ vào thư mục tạm (chỉ chép Data/Seed). Nhờ vậy appsettings.Production.json thật của máy phát triển
// (nằm cạnh mã nguồn, chứa chuỗi kết nối Somee) không bao giờ được nạp; CSDL là LocalDB riêng PawCareTest_<guid>, xóa khi xong.
public class SeedKhachDemoProductionTests : IAsyncLifetime
{
    private readonly string dbName = "PawCareTest_" + Guid.NewGuid().ToString("N");
    private readonly string contentRoot = Path.Combine(Path.GetTempPath(), "PawCareProdTest_" + Guid.NewGuid().ToString("N"));
    private string KetNoi => $"{TestDbOptions.GocKetNoi};Database={dbName}";
    private string khachId;

    public async Task InitializeAsync()
    {
        // Thư mục gốc giả: chỉ cần Data/Seed (JSON mẫu) và wwwroot/media (Program.cs trỏ StaticFiles vào đây)
        var nguon = Path.Combine(AppContext.BaseDirectory, "Data", "Seed");
        Directory.CreateDirectory(Path.Combine(contentRoot, "Data", "Seed"));
        foreach (var f in Directory.GetFiles(nguon)) File.Copy(f, Path.Combine(contentRoot, "Data", "Seed", Path.GetFileName(f)));
        Directory.CreateDirectory(Path.Combine(contentRoot, "wwwroot", "media"));

        // Giống Somee: CSDL đã có sẵn tài khoản khachdemo trước khi ứng dụng khởi động; mật khẩu ngẫu nhiên, không lưu ở đâu
        await using var db = new ApplicationDbContext(TestDbOptions.Tao(KetNoi));
        await db.Database.MigrateAsync();
        var u = new ApplicationUser
        {
            UserName = SeedDemo.EmailKhachDemo, NormalizedUserName = SeedDemo.EmailKhachDemo.ToUpperInvariant(),
            Email = SeedDemo.EmailKhachDemo, NormalizedEmail = SeedDemo.EmailKhachDemo.ToUpperInvariant(),
            EmailConfirmed = true, FullName = "Khách demo", SecurityStamp = Guid.NewGuid().ToString()
        };
        u.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(u, "Mk" + Guid.NewGuid().ToString("N")[..12] + "9");
        db.Users.Add(u);
        await db.SaveChangesAsync();
        khachId = u.Id;
    }

    public async Task DisposeAsync()
    {
        await using var db = new ApplicationDbContext(TestDbOptions.Tao(KetNoi));
        await db.Database.EnsureDeletedAsync();   // Chỉ xóa database PawCareTest_<guid> do chính lớp này tạo
        try { Directory.Delete(contentRoot, true); } catch (IOException) { }
    }

    // Khởi động ứng dụng thật ở Production (Program.cs: Migrate rồi SeedData.InitializeAsync), cờ bật hoặc tắt
    private WebApplicationFactory<PawCare.Web.Services.CareService> KhoiDong(bool batCo) =>
        new WebApplicationFactory<PawCare.Web.Services.CareService>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseContentRoot(contentRoot);
            b.UseSetting("ConnectionStrings:DefaultConnection", KetNoi);
            // Giống Somee: không có seed quản trị hay seed demo nào khác, chỉ cờ khachdemo
            b.UseSetting("Seed:KhachDemo:Enabled", batCo ? "true" : "false");
        });

    [Fact]
    public async Task Production_BatCo_KhoiDongUngDungThat_NapDuLieuChoKhachDemo()
    {
        using (var app = KhoiDong(true))
        {
            using var _ = app.CreateClient();   // Buộc host dựng xong: seed chạy trong Program.cs trước khi nhận yêu cầu
            Assert.Equal("Production", app.Services.GetRequiredService<IWebHostEnvironment>().EnvironmentName);
        }

        await using var db = new ApplicationDbContext(TestDbOptions.Tao(KetNoi));
        Assert.Equal(2, await db.Pets.CountAsync(p => p.OwnerId == khachId && p.IsActive));
        Assert.True(await db.LoyaltyTransactions.AnyAsync(t => t.UserId == khachId && t.Type == LoyaltyTxType.Cong && t.Note.StartsWith(SeedKhachDemo.KhoaGhiChu)));
        Assert.True(await db.LoyaltyTransactions.AnyAsync(t => t.UserId == khachId && t.Type == LoyaltyTxType.ThuHoi));
        Assert.Equal(HangThanhVien.Bac, (await db.LoyaltyAccounts.FirstAsync(a => a.UserId == khachId)).Tier);
        // Production không bật seed demo đầy đủ: không có tài khoản @pawcare.test
        Assert.False(await db.Users.AnyAsync(u => u.Email.EndsWith(SeedDemo.EmailDuoi)));
    }

    [Fact]
    public async Task Production_TatCo_KhoiDongUngDungThat_KhongDongVaoKhachDemo()
    {
        using (var app = KhoiDong(false))
        {
            using var _ = app.CreateClient();
        }

        await using var db = new ApplicationDbContext(TestDbOptions.Tao(KetNoi));
        Assert.Equal(0, await db.Pets.CountAsync(p => p.OwnerId == khachId));
        Assert.Equal(0, await db.LoyaltyTransactions.CountAsync(t => t.UserId == khachId));
    }
}
