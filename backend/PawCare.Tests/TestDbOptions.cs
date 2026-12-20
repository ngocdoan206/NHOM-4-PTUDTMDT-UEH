using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PawCare.Web.Data;

namespace PawCare.Tests;

// Mọi test dùng ApplicationDbContext phải dựng model giống ứng dụng thật: Identity UI đặt độ dài khóa 128 (khớp snapshot migration).
// EF lưu model trong bộ nhớ đệm chung của cả tiến trình; context trần (độ dài 450) tạo trước sẽ làm hỏng model của test khác
// và gây lỗi PendingModelChangesWarning chập chờn. Chỉ xảy ra trong test, ứng dụng thật luôn dựng qua DI nên không bị.
public static class TestDbOptions
{
    // Máy chủ SQL cho test: mặc định LocalDB; đặt biến môi trường PAWCARE_TEST_CHUOI_KET_NOI (chỉ phần máy chủ và đăng nhập, không có Database=) để dùng máy chủ khác, ví dụ container SQL Server khi chạy CI
    public static string GocKetNoi =>
        Environment.GetEnvironmentVariable("PAWCARE_TEST_CHUOI_KET_NOI")
        ?? "Server=(localdb)\\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

    public static DbContextOptions<ApplicationDbContext> Tao(string chuoiKetNoi)
    {
        var sp = new ServiceCollection().Configure<IdentityOptions>(o => o.Stores.MaxLengthForKeys = 128).BuildServiceProvider();
        return new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(chuoiKetNoi).UseApplicationServiceProvider(sp).Options;
    }
}
