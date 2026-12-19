using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using PawCare.Web.Data;

namespace PawCare.Tests.TichHop;

// Production tự gọi Database.Migrate() lúc khởi động. Hai test này chạy đúng lệnh đó bằng DbContext lấy từ DI của ứng dụng
// (cấu hình giống thật, KHÔNG bỏ qua cảnh báo PendingModelChangesWarning) trên database trống và database có dữ liệu cũ.
[Collection("app")]
public class MigrateTests(TestApp app)
{
    private static string Conn() => $"Server=(localdb)\\MSSQLLocalDB;Database=PawCareTest_mig_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";

    [Fact]
    public async Task Migrate_DatabaseTrong_ThanhCongKhongCanhBaoModel()
    {
        var cs = Conn();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(cs);
        try
        {
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }

    [Fact]
    public async Task Migrate_DatabaseCoDuLieuCu_GiuDuLieuVaDoiNgaySinhThanhTuoi()
    {
        var cs = Conn();
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.SetConnectionString(cs);
        try
        {
            // Dựng schema ở migration ngay trước migration cuối (còn cột BirthDate), thêm dữ liệu cũ
            var migrations = db.GetService<IMigrationsAssembly>().Migrations.Keys.OrderBy(x => x).ToList();
            await db.GetService<IMigrator>().MigrateAsync(migrations[^2]);
            await db.Database.ExecuteSqlRawAsync(@"
INSERT INTO AspNetUsers (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount, FullName)
VALUES ('u-cu', 'cu@pawcare.test', 'CU@PAWCARE.TEST', 'cu@pawcare.test', 'CU@PAWCARE.TEST', 1, 0, 0, 1, 0, N'Khách cũ');
INSERT INTO Pets (OwnerId, Name, Species, WeightKg, Coat, IsActive, CreatedAt, BirthDate)
VALUES ('u-cu', N'Bé cũ', 1, 5, 1, 1, GETDATE(), DATEADD(year, -2, GETDATE())),
       ('u-cu', N'Bé chưa rõ tuổi', 2, 4, 1, 1, GETDATE(), NULL);");

            await db.Database.MigrateAsync();   // chạy migration cuối trên dữ liệu có sẵn

            var tuoi = await db.Pets.Where(p => p.OwnerId == "u-cu").OrderBy(p => p.Name).Select(p => new { p.Name, p.AgeMonthsAtRecord }).ToListAsync();
            Assert.Equal(2, tuoi.Count);
            Assert.Equal(24, tuoi.Single(p => p.Name == "Bé cũ").AgeMonthsAtRecord);
            Assert.Null(tuoi.Single(p => p.Name == "Bé chưa rõ tuổi").AgeMonthsAtRecord);
        }
        finally { await db.Database.EnsureDeletedAsync(); }
    }
}
