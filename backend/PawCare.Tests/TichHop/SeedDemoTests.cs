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

    // ---------- Khách demo chính (khachdemo@pawcare.vn) và mã giảm giá demo ----------

    private async Task ChayKhachDemo()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string> { ["Seed:DemoCustomerPassword"] = "Demo" + Guid.NewGuid().ToString("N")[..10] + "1" }).Build();
        using var scope = app.Services.CreateScope();
        // Giống thứ tự khi khởi động: tạo khachdemo (đánh giá mẫu) rồi mới chạy dữ liệu demo
        await SeedData.SeedDemoReviewsAsync(scope.ServiceProvider, scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), cfg, NullLogger.Instance);
        await SeedDemo.ChayAsync(scope.ServiceProvider, cfg, NullLogger.Instance);
    }

    private Task<string> IdKhachDemo() => app.WithDb(db => db.Users.Where(u => u.Email == SeedDemo.EmailKhachDemo).Select(u => u.Id).FirstAsync());

    [Fact]
    public async Task KhachDemo_ChayHaiLan_KhongNhanDoiDuLieu_VaKhongTaoAdminMoi()
    {
        var adminTruoc = await app.WithDb(db => (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where r.Name == SeedData.AdminRole select ur.UserId).ToListAsync());
        await ChayKhachDemo();
        var id = await IdKhachDemo();
        async Task<int[]> DemDuLieu() => await app.WithDb(async db => new[]
        {
            await db.Orders.CountAsync(o => o.UserId == id),
            await db.Appointments.CountAsync(a => a.Order.UserId == id),
            await db.Pets.CountAsync(p => p.OwnerId == id),
            await db.LoyaltyTransactions.CountAsync(t => t.UserId == id),
            await db.Vouchers.CountAsync(v => v.OwnerUserId == id),
            await db.Vouchers.CountAsync(v => SeedDemo.CacMaDemo.Contains(v.Code)),
            await db.Users.CountAsync(u => u.Email == SeedDemo.EmailKhachDemo)
        });
        var lanMot = await DemDuLieu();
        await ChayKhachDemo();
        Assert.Equal(lanMot, await DemDuLieu());
        Assert.Equal(SeedDemo.CacMaDemo.Length, lanMot[5]);
        Assert.Equal(1, lanMot[6]);
        Assert.Equal(6, await app.WithDb(db => db.Orders.CountAsync(o => o.Code.StartsWith("DEMO-KD-"))));

        // Seed demo mới không tạo thêm admin; chỉ cơ chế cũ (quantri@pawcare.test khi chưa có admin nào) mới có thể tạo
        var adminSau = await app.WithDb(db => (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where r.Name == SeedData.AdminRole select ur.UserId).ToListAsync());
        var moi = adminSau.Except(adminTruoc).ToList();
        if (moi.Count > 0)
        {
            Assert.Empty(adminTruoc);
            Assert.Equal("quantri" + SeedDemo.EmailDuoi, await app.WithDb(db => db.Users.Where(u => u.Id == moi[0]).Select(u => u.Email).FirstAsync()));
        }
        Assert.DoesNotContain(id, adminSau);
    }

    [Fact]
    public async Task KhachDemo_CoBeDiemVoucherVaLichSuDiemDayDu()
    {
        await ChayKhachDemo();
        var id = await IdKhachDemo();
        var now = BookingRules.Now();

        // Hai bé trở lên: có mèo và chó, giống rõ ràng, ít nhất một bé có tuổi
        var be = await app.WithDb(db => db.Pets.Where(p => p.OwnerId == id && p.IsActive).ToListAsync());
        Assert.True(be.Count >= 2);
        Assert.Contains(be, p => p.Species == PetSpecies.Cho && !string.IsNullOrEmpty(p.Breed));
        Assert.Contains(be, p => p.Species == PetSpecies.Meo && !string.IsNullOrEmpty(p.Breed));
        Assert.Contains(be, p => p.AgeMonthsAtRecord != null);

        // Điểm dùng được >= 400 (đã qua 7 ngày chờ), có điểm đang chờ, sổ cái khớp số dư
        var sd = await app.WithDb(db => LoyaltyService.SoDuAsync(db, id, now));
        Assert.True(sd.DungDuoc >= 400, "Điểm dùng được: " + sd.DungDuoc);
        Assert.True(sd.DangCho > 0);
        var tongSo = await app.WithDb(db => db.LoyaltyTransactions.Where(t => t.UserId == id).SumAsync(t => t.Points));
        Assert.Equal(tongSo, sd.DungDuoc + sd.DangCho);

        // Hạng Bạc nhờ bút toán có tiền tính điểm đúng ngưỡng (không phải đơn giả), nên không bị hạ khi chi tiêu được tính lại
        Assert.Equal(HangThanhVien.Bac, (await app.WithDb(db => db.LoyaltyAccounts.FirstAsync(a => a.UserId == id))).Tier);
        Assert.True(await app.WithDb(db => LoyaltyService.ChiTieu12ThangAsync(db, id, now)) >= LoyaltyRules.ThongTin(HangThanhVien.Bac).NguongChiTieu);

        // Lô điểm đang dùng được đều đã qua hạn chờ
        var choDang = await app.WithDb(db => db.LoyaltyTransactions.CountAsync(t => t.UserId == id && t.ConLai > 0 && t.AvailableAt > now));
        Assert.True(choDang >= 1);

        // Lịch sử điểm có cộng, thu hồi và đổi voucher; một voucher đã đổi còn chưa dùng
        var loai = await app.WithDb(db => db.LoyaltyTransactions.Where(t => t.UserId == id).Select(t => t.Type).Distinct().ToListAsync());
        Assert.Contains(LoyaltyTxType.Cong, loai);
        Assert.Contains(LoyaltyTxType.ThuHoi, loai);
        Assert.Contains(LoyaltyTxType.DoiVoucher, loai);
        Assert.Equal(1, await app.WithDb(db => db.Vouchers.CountAsync(v => v.OwnerUserId == id && v.Source == VoucherSource.Loyalty && v.UsedCount == 0 && v.IsActive && v.EndAt > now)));

        // Lịch: đã hoàn thành và sắp tới; đơn hàng đã giao
        var tt = await app.WithDb(db => db.Appointments.Where(a => a.Order.UserId == id).Select(a => new { a.Status, a.StartAt }).ToListAsync());
        Assert.Contains(tt, a => a.Status == OrderStatus.HoanTat && a.StartAt < now);
        Assert.Contains(tt, a => a.Status == OrderStatus.DaXacNhan && a.StartAt > now);
        Assert.True(await app.WithDb(db => db.Orders.CountAsync(o => o.UserId == id && o.Code.StartsWith("DEMO-KD-") && o.DeliveryStatus == DeliveryStatus.DaGiao)) >= 3);

        // Đổi được voucher 300 điểm theo đúng luồng thật
        var ketQua = await app.WithDb(async db => { using var sc = app.Services.CreateScope(); return await sc.ServiceProvider.GetRequiredService<LoyaltyService>().DoiDiemAsync(id, 300); });
        Assert.True(ketQua.Ok, ketQua.Message);
    }

    [Fact]
    public async Task MaGiamGiaDemo_MoiMaApDuocHoacBaoLoiDungThietKe()
    {
        await ChayKhachDemo();
        var id = await IdKhachDemo();
        var now = BookingRules.Now();
        async Task<VoucherCheck> Kiem(string ma, decimal tamTinh)
        {
            using var sc = app.Services.CreateScope();
            return await sc.ServiceProvider.GetRequiredService<VoucherService>().CheckAsync(ma, id, tamTinh, now);
        }

        var pt = await Kiem(SeedDemo.MaPhanTram, 300_000m);
        Assert.True(pt.Ok);
        Assert.Equal(30_000m, pt.Discount);                                  // 10% của 300.000
        Assert.Equal(50_000m, (await Kiem(SeedDemo.MaPhanTram, 2_000_000m)).Discount);   // chặn ở mức tối đa 50.000

        var st = await Kiem(SeedDemo.MaSoTien, 180_000m);                  // khớp một lịch Tắm sấy
        Assert.True(st.Ok);
        Assert.Equal(50_000m, st.Discount);
        Assert.Equal(VoucherLoi.ChuaDuDon, (await Kiem(SeedDemo.MaSoTien, 99_000m)).Loi);

        Assert.Equal(VoucherLoi.ChuaDuDon, (await Kiem(SeedDemo.MaDonToiThieu, 300_000m)).Loi);   // dưới mức tối thiểu
        var lon = await Kiem(SeedDemo.MaDonToiThieu, 1_000_000m);
        Assert.True(lon.Ok);
        Assert.Equal(100_000m, lon.Discount);                                // 15% của 1.000.000 bị chặn ở 100.000

        Assert.Equal(VoucherLoi.HetHan, (await Kiem(SeedDemo.MaHetHan, 300_000m)).Loi);
        Assert.Equal(VoucherLoi.HetLuot, (await Kiem(SeedDemo.MaHetLuot, 300_000m)).Loi);

        // Mã nhập chữ thường hoặc có khoảng trắng vẫn nhận
        Assert.True((await Kiem(" demo10 ", 300_000m)).Ok);
    }

    [Fact]
    public async Task MaGiamGiaDemo_HetHanTinhTuHomNay_VaChayLaiLamMoiHanDung()
    {
        await ChayKhachDemo();
        var homNay = BookingRules.Now().Date;
        var v = await app.WithDb(db => db.Vouchers.Where(x => SeedDemo.CacMaDemo.Contains(x.Code)).ToListAsync());
        Assert.All(v.Where(x => x.Code != SeedDemo.MaHetHan), x => Assert.True(x.EndAt > homNay.AddDays(30)));
        Assert.True(v.First(x => x.Code == SeedDemo.MaHetHan).EndAt < homNay);

        // Làm hạn mã hết hạn quá khứ rồi chạy lại: hạn được tính lại từ hôm nay, không nhân đôi mã
        await app.WithDb(db => db.Vouchers.Where(x => x.Code == SeedDemo.MaPhanTram).ExecuteUpdateAsync(s => s.SetProperty(x => x.EndAt, homNay.AddDays(-5))));
        await ChayKhachDemo();
        Assert.True((await app.WithDb(db => db.Vouchers.Where(x => x.Code == SeedDemo.MaPhanTram).Select(x => x.EndAt).SingleAsync())) > homNay.AddDays(30));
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
