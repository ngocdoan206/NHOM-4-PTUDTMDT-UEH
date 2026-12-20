using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

// Cờ production Seed:KhachDemo:Enabled: chỉ bổ sung dữ liệu cho khachdemo@pawcare.vn đã có sẵn.
// Mỗi test dựng một ứng dụng với CSDL LocalDB riêng: chỉ mục duy nhất (OrderId, Cộng) cho phép đúng một bút toán Cộng không gắn đơn
// trong cả CSDL, nên không dùng chung CSDL với SeedDemoTests. Cờ này không phụ thuộc môi trường (khác Seed:Demo:Enabled).
public class SeedKhachDemoTests : IAsyncLifetime
{
    private readonly TestApp app = new UngDungKhongSeedDemo();

    public Task InitializeAsync() => Task.CompletedTask;
    public async Task DisposeAsync() => await ((IAsyncLifetime)app).DisposeAsync();

    private static IConfiguration Cfg(bool bat) => new ConfigurationBuilder()
        .AddInMemoryCollection(bat ? new Dictionary<string, string> { ["Seed:KhachDemo:Enabled"] = "true" } : new Dictionary<string, string>())
        .Build();

    private async Task ChayAsync(bool bat, string email = SeedDemo.EmailKhachDemo)
    {
        using var scope = app.Services.CreateScope();
        await SeedKhachDemo.ChayAsync(scope.ServiceProvider, Cfg(bat), NullLogger.Instance, email);
    }

    private async Task<string> TaoKhachDemoAsync() => await app.TaoKhach(SeedDemo.EmailKhachDemo);

    private record AnhChup(int Users, int Orders, int Appointments, int Vouchers, int Pets, int Giao, string[] MaVoucher, string[] Admin, string[] KhachTest);

    private Task<AnhChup> ChupAsync() => app.WithDb(async db => new AnhChup(
        await db.Users.CountAsync(), await db.Orders.CountAsync(), await db.Appointments.CountAsync(),
        await db.Vouchers.CountAsync(), await db.Pets.CountAsync(), await db.LoyaltyTransactions.CountAsync(),
        (await db.Vouchers.Select(v => v.Code).ToListAsync()).Order().ToArray(),
        (await (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where r.Name == SeedData.AdminRole select ur.UserId).ToListAsync()).Order().ToArray(),
        (await db.Users.Where(u => u.Email.EndsWith(SeedDemo.EmailDuoi)).Select(u => u.Email).ToListAsync()).Order().ToArray()));

    [Fact]
    public void CoRieng_KhongPhuThuocSeedDemoEnabled_VaProductionKhongBatSeedDemo()
    {
        // Production + chỉ bật Seed:KhachDemo: seed demo đầy đủ vẫn tắt, cờ khachdemo thì bật
        var cfg = Cfg(true);
        Assert.True(SeedKhachDemo.DuocBat(cfg));
        Assert.False(SeedDemo.DuocPhepChay(new FakeProduction(), cfg));
        Assert.False(SeedKhachDemo.DuocBat(Cfg(false)));
    }

    [Fact]
    public async Task BatCo_ChiNapPhanKhachDemo_KhongNapDonLichMaCongKhaiHayTaiKhoanKhac()
    {
        var id = await TaoKhachDemoAsync();
        var matKhau = await app.WithDb(db => db.Users.Where(u => u.Id == id).Select(u => u.PasswordHash).FirstAsync());
        var truoc = await ChupAsync();

        await ChayAsync(true);
        var sau = await ChupAsync();
        var now = BookingRules.Now();

        // Không có đơn, lịch, tài khoản mới, tài khoản @pawcare.test, mã DEMO, admin mới
        Assert.Equal(truoc.Orders, sau.Orders);
        Assert.Equal(truoc.Appointments, sau.Appointments);
        Assert.Equal(truoc.Users, sau.Users);
        Assert.Equal(truoc.KhachTest, sau.KhachTest);
        Assert.Equal(truoc.Admin, sau.Admin);
        Assert.DoesNotContain(sau.MaVoucher, m => m.StartsWith("DEMO", StringComparison.OrdinalIgnoreCase) && !truoc.MaVoucher.Contains(m));
        Assert.Equal(matKhau, await app.WithDb(db => db.Users.Where(u => u.Id == id).Select(u => u.PasswordHash).FirstAsync()));

        // Đúng một voucher mới, gắn riêng cho khachdemo, đổi từ điểm, chưa dùng
        Assert.Equal(truoc.Vouchers + 1, sau.Vouchers);
        var v = await app.WithDb(db => db.Vouchers.Where(x => x.OwnerUserId == id).ToListAsync());
        var mot = Assert.Single(v);
        Assert.Equal(VoucherSource.Loyalty, mot.Source);
        Assert.Equal(0, mot.UsedCount);
        Assert.True(mot.IsActive && mot.EndAt > now);

        // Hai bé (chó, mèo, có giống, có tuổi), tài khoản duy nhất có bé
        var be = await app.WithDb(db => db.Pets.Where(p => p.OwnerId == id && p.IsActive).ToListAsync());
        Assert.Equal(2, be.Count);
        Assert.Contains(be, p => p.Species == PetSpecies.Cho && !string.IsNullOrEmpty(p.Breed));
        Assert.Contains(be, p => p.Species == PetSpecies.Meo && !string.IsNullOrEmpty(p.Breed));
        Assert.Contains(be, p => p.AgeMonthsAtRecord != null);
        Assert.Equal(truoc.Pets + 2, sau.Pets);

        // Hạng Bạc, điểm dùng được >= 400 sau khi đã đổi voucher, sổ cái khớp số dư, có Cộng + Thu hồi + Đổi voucher
        var acc = await app.WithDb(db => db.LoyaltyAccounts.FirstAsync(a => a.UserId == id));
        Assert.Equal(HangThanhVien.Bac, acc.Tier);
        Assert.Null(acc.TierGraceUntil);
        var sd = await app.WithDb(db => LoyaltyService.SoDuAsync(db, id, now));
        Assert.True(sd.DungDuoc >= 400, "Điểm dùng được: " + sd.DungDuoc);
        Assert.Equal(await app.WithDb(db => db.LoyaltyTransactions.Where(t => t.UserId == id).SumAsync(t => t.Points)), sd.DungDuoc + sd.DangCho);
        var loai = await app.WithDb(db => db.LoyaltyTransactions.Where(t => t.UserId == id).Select(t => t.Type).ToListAsync());
        Assert.Contains(LoyaltyTxType.Cong, loai);
        Assert.Contains(LoyaltyTxType.ThuHoi, loai);
        Assert.Contains(LoyaltyTxType.DoiVoucher, loai);
        Assert.True(await app.WithDb(db => db.LoyaltyTransactions.AnyAsync(t => t.UserId == id && t.Note.StartsWith(SeedKhachDemo.KhoaGhiChu))));
    }

    [Fact]
    public async Task TatCo_KhongNapGiCa()
    {
        await TaoKhachDemoAsync();
        var truoc = await ChupAsync();
        await ChayAsync(false);
        Assert.Equal(truoc, await ChupAsync(), new AnhChupSoSanh());
        Assert.False(await app.WithDb(db => db.LoyaltyAccounts.AnyAsync()));
    }

    [Fact]
    public async Task KhongCoKhachDemo_KhongTaoTaiKhoan()
    {
        var truoc = await ChupAsync();
        await ChayAsync(true);
        Assert.Equal(truoc, await ChupAsync(), new AnhChupSoSanh());
        Assert.False(await app.WithDb(db => db.Users.AnyAsync(u => u.Email == SeedDemo.EmailKhachDemo)));
    }

    [Fact]
    public async Task ChayHaiLan_KhongNhanDoi()
    {
        await TaoKhachDemoAsync();
        await ChayAsync(true);
        var lanMot = await ChupAsync();
        await ChayAsync(true);
        Assert.Equal(lanMot, await ChupAsync(), new AnhChupSoSanh());
    }

    [Fact]
    public async Task NguoiDungDaXoaDuLieu_ChayLaiKhongTaoLai()
    {
        var id = await TaoKhachDemoAsync();
        await ChayAsync(true);
        // Khách tự xóa bé và voucher (xóa hẳn để chứng minh không tạo lại); sổ điểm chỉ thêm nên khóa vẫn còn
        await app.WithDb(async db =>
        {
            await db.LoyaltyTransactions.Where(t => t.VoucherId != null).ExecuteUpdateAsync(s => s.SetProperty(t => t.VoucherId, (int?)null));
            await db.Vouchers.Where(v => v.OwnerUserId == id).ExecuteDeleteAsync();
            await db.Pets.Where(p => p.OwnerId == id).ExecuteDeleteAsync();
            return 0;
        });
        var truoc = await ChupAsync();
        await ChayAsync(true);
        Assert.Equal(truoc, await ChupAsync(), new AnhChupSoSanh());
        Assert.Equal(0, await app.WithDb(db => db.Pets.CountAsync(p => p.OwnerId == id)));
    }

    [Fact]
    public async Task HangBac_GiuSauTinhLai_KhongDatAnHan()
    {
        var id = await TaoKhachDemoAsync();
        await ChayAsync(true);

        // Chi tiêu 12 tháng đủ ngưỡng Bạc nên lệnh tính lại (tác vụ định kỳ) không hạ hạng và không đặt ân hạn
        var chiTieu = await app.WithDb(db => LoyaltyService.ChiTieu12ThangAsync(db, id, BookingRules.Now()));
        Assert.True(chiTieu >= LoyaltyRules.ThongTin(HangThanhVien.Bac).NguongChiTieu);
        for (var i = 0; i < 2; i++)
        {
            using var sc = app.Services.CreateScope();
            await sc.ServiceProvider.GetRequiredService<LoyaltyService>().ChayDinhKyAsync(default);
        }
        var acc = await app.WithDb(db => db.LoyaltyAccounts.FirstAsync(a => a.UserId == id));
        Assert.Equal(HangThanhVien.Bac, acc.Tier);
        Assert.Null(acc.TierGraceUntil);
    }

    [Fact]
    public async Task DoiChung_ChiDatHangBacBangDieuChinhThiBiAnHanRoiHa()
    {
        // Đối chứng: chỉ đặt Tier = Bạc mà không có chi tiêu thì tính lại sẽ đặt ân hạn 30 ngày (lý do cần bút toán có SoTienTinhDiem)
        var id = await app.TaoKhach("doichung@pawcare.test");
        await app.WithDb(async db =>
        {
            var now = BookingRules.Now();
            db.LoyaltyAccounts.Add(new LoyaltyAccount { UserId = id, Tier = HangThanhVien.Bac, TierSince = now, UpdatedAt = now });
            await db.SaveChangesAsync();
            return 0;
        });
        using (var sc = app.Services.CreateScope())
            await sc.ServiceProvider.GetRequiredService<LoyaltyService>().ChayDinhKyAsync(default);
        var acc = await app.WithDb(db => db.LoyaltyAccounts.FirstAsync(a => a.UserId == id));
        Assert.NotNull(acc.TierGraceUntil);
    }

    // Giống production về dữ liệu: tắt mật khẩu seed demo nên lúc khởi động không có khachdemo, @pawcare.test hay lịch sử demo
    private class UngDungKhongSeedDemo : TestApp
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string> { ["Seed:DemoCustomerPassword"] = "" }));
        }
    }

    private class AnhChupSoSanh : IEqualityComparer<AnhChup>
    {
        public bool Equals(AnhChup a, AnhChup b) =>
            a.Users == b.Users && a.Orders == b.Orders && a.Appointments == b.Appointments && a.Vouchers == b.Vouchers
            && a.Pets == b.Pets && a.Giao == b.Giao && a.MaVoucher.SequenceEqual(b.MaVoucher) && a.Admin.SequenceEqual(b.Admin) && a.KhachTest.SequenceEqual(b.KhachTest);
        public int GetHashCode(AnhChup o) => o.Users;
    }

    private class FakeProduction : Microsoft.Extensions.Hosting.IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "t";
        public string ContentRootPath { get; set; } = ".";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; }
    }
}
