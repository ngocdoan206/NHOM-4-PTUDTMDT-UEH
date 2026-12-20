using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

[Collection("app")]
public class SeedDemoTests(TestApp app)
{
    [Theory]
    [InlineData("Development", null, true)]
    [InlineData("Production", null, false)]
    [InlineData("Production", "false", false)]
    [InlineData("Production", "true", true)]
    public void DuocPhepChay_TheoMoiTruongVaCauHinh(string env, string bat, bool mong)
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(bat == null ? new Dictionary<string, string>() : new() { ["Seed:Demo:Enabled"] = bat }).Build();
        Assert.Equal(mong, SeedDemo.DuocPhepChay(new FakeEnv(env), cfg));
    }

    [Fact]
    public async Task Chay_HaiLanLienTiep_KhongTrungTaiKhoanVaBe()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string> { ["Seed:DemoCustomerPassword"] = "Demo" + Guid.NewGuid().ToString("N")[..10] + "1" }).Build();
        for (var i = 0; i < 2; i++)
        {
            using var scope = app.Services.CreateScope();
            await SeedDemo.ChayAsync(scope.ServiceProvider, cfg, NullLogger.Instance);
        }
        var (nguoi, be) = await app.WithDb(async db => (
            await db.Users.CountAsync(u => u.Email.EndsWith(SeedDemo.EmailDuoi) && u.Email.StartsWith("khach")),
            await db.Pets.CountAsync(p => p.Owner.Email == "khachbac" + SeedDemo.EmailDuoi)));
        Assert.Equal(3, nguoi);
        Assert.Equal(3, be);
        // Chạy lại không nhân đôi lịch sử
        Assert.Equal(7, await app.WithDb(db => db.Orders.CountAsync(o => o.Code.StartsWith("DEMO-BAC-"))));
        Assert.Equal(3, await app.WithDb(db => db.Orders.CountAsync(o => o.Code.StartsWith("DEMO-VANG-"))));
    }

    // So sổ điểm với số dư và hạng với chi tiêu 12 tháng cho từng khách demo
    [Theory]
    [InlineData("khachbac", HangThanhVien.Bac)]
    [InlineData("khachvang", HangThanhVien.Vang)]
    public async Task LichSuDemo_SoCaiKhopSoDuVaHangKhopChiTieu(string ten, HangThanhVien hangMong)
    {
        await ChayDuLieuDemo();
        var id = await app.WithDb(db => db.Users.Where(u => u.Email == ten + SeedDemo.EmailDuoi).Select(u => u.Id).FirstAsync());
        var now = BookingRules.Now();
        var (tongSo, soDu, chiTieu, hang) = await app.WithDb(async db => (
            await db.LoyaltyTransactions.Where(t => t.UserId == id).SumAsync(t => t.Points),
            await LoyaltyService.SoDuAsync(db, id, now),
            await LoyaltyService.ChiTieu12ThangAsync(db, id, now),
            (await db.LoyaltyAccounts.FirstAsync(a => a.UserId == id)).Tier));
        Assert.Equal(tongSo, soDu.DungDuoc + soDu.DangCho);                       // sổ cái = số dư
        Assert.Equal(hangMong, hang);
        Assert.Equal(LoyaltyRules.HangTheoChiTieu(chiTieu).Hang, hang);           // hạng khớp doanh thu 12 tháng
    }

    [Fact]
    public async Task LichSuDemo_BacCoDiemChoDiemDungDuocVaVoucherChuaDung_VangCoQuaVaThuHoi()
    {
        await ChayDuLieuDemo();
        var now = BookingRules.Now();
        var bac = await app.WithDb(db => db.Users.Where(u => u.Email == "khachbac" + SeedDemo.EmailDuoi).Select(u => u.Id).FirstAsync());
        var vang = await app.WithDb(db => db.Users.Where(u => u.Email == "khachvang" + SeedDemo.EmailDuoi).Select(u => u.Id).FirstAsync());
        var sd = await app.WithDb(db => LoyaltyService.SoDuAsync(db, bac, now));
        Assert.True(sd.DungDuoc > 0);
        Assert.True(sd.DangCho > 0);
        Assert.Equal(1, await app.WithDb(db => db.Vouchers.CountAsync(v => v.OwnerUserId == bac && v.Source == VoucherSource.Loyalty && v.UsedCount == 0 && v.IsActive)));
        Assert.Equal(1, await app.WithDb(db => db.LoyaltyTransactions.CountAsync(t => t.UserId == vang && t.Type == LoyaltyTxType.QuaVang)));
        Assert.True(await app.WithDb(db => db.LoyaltyTransactions.AnyAsync(t => t.UserId == vang && t.Type == LoyaltyTxType.ThuHoi && t.Points < 0)));
        // Bạc có đủ lịch: sắp tới, đã hoàn thành, đã hủy
        var tt = await app.WithDb(db => db.Appointments.Where(a => a.Order.UserId == bac).Select(a => a.Status).ToListAsync());
        Assert.Contains(OrderStatus.DaXacNhan, tt);
        Assert.Contains(OrderStatus.HoanTat, tt);
        Assert.Contains(OrderStatus.DaHuy, tt);
    }

    private async Task ChayDuLieuDemo()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string> { ["Seed:DemoCustomerPassword"] = "Demo" + Guid.NewGuid().ToString("N")[..10] + "1" }).Build();
        using var scope = app.Services.CreateScope();
        await SeedDemo.ChayAsync(scope.ServiceProvider, cfg, NullLogger.Instance);
    }

    private class FakeEnv(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "t";
        public string ContentRootPath { get; set; } = ".";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
    }
}
