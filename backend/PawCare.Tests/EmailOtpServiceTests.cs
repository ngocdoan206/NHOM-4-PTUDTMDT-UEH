using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests;

// Kiểm thử dịch vụ OTP xác thực email (Bước 4) trên SQL Server LocalDB.
// Mỗi ca dùng một CSDL tạm riêng, xóa sau khi chạy xong. Thời gian giả lập bằng FakeTimeProvider, không chờ thật.
public class EmailOtpServiceTests : IDisposable
{
    // Máy kiểm thử: mặc định LocalDB; có thể đổi bằng biến môi trường PAWCARE_TEST_CHUOI_KET_NOI
    // (ví dụ: Server=.\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True)
    private static string ChuoiKetNoiGoc =>
        Environment.GetEnvironmentVariable("PAWCARE_TEST_CHUOI_KET_NOI")
        ?? "Server=(localdb)\\mssqllocaldb;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _tenCsdl = "PawCare_Test_" + Guid.NewGuid().ToString("N");
    private readonly ApplicationDbContext _db;
    private readonly FakeEmailSender _sender = new FakeEmailSender();
    private readonly FakeTimeProvider _time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero));
    private readonly EmailOtpService _service;
    private readonly ApplicationUser _user;

    public EmailOtpServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer($"{ChuoiKetNoiGoc};Database={_tenCsdl}")
            .Options;
        _db = new ApplicationDbContext(options);
        _db.Database.EnsureCreated();

        _user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "khach@test.vn",
            NormalizedUserName = "KHACH@TEST.VN",
            Email = "khach@test.vn",
            NormalizedEmail = "KHACH@TEST.VN",
            FullName = "Khách thử",
            EmailConfirmed = false
        };
        _db.Users.Add(_user);
        _db.SaveChanges();

        _service = new EmailOtpService(_db, _sender, _time);
    }

    public void Dispose()
    {
        _db.Database.EnsureDeleted();
        _db.Dispose();
    }

    // Một mã sai bất kỳ, khác mã thật
    private string MaSai() => _sender.MaCuoi == "000000" ? "111111" : "000000";

    [Fact]
    public async Task GuiRoiNhapDung_ThanhCong()
    {
        var gui = await _service.GuiMaMoiAsync(_user);
        Assert.True(gui.ThanhCong);

        var kq = await _service.XacNhanAsync(_user, _sender.MaCuoi);
        Assert.True(kq.ThanhCong);
    }

    [Fact]
    public async Task NhapSai5Lan_MaMatHieuLuc_PhaiGuiLai()
    {
        await _service.GuiMaMoiAsync(_user);
        var maThat = _sender.MaCuoi;

        for (int lan = 1; lan <= 4; lan++)
        {
            var kq = await _service.XacNhanAsync(_user, MaSai());
            Assert.False(kq.ThanhCong);
            Assert.Contains($"Bạn còn {5 - lan} lần nhập", kq.ThongBao);
        }

        // Lần sai thứ 5: mã bị vô hiệu
        var lanCuoi = await _service.XacNhanAsync(_user, MaSai());
        Assert.False(lanCuoi.ThanhCong);
        Assert.Contains("sai 5 lần", lanCuoi.ThongBao);

        // Ngay cả mã đúng cũng không còn dùng được
        var sauDo = await _service.XacNhanAsync(_user, maThat);
        Assert.False(sauDo.ThanhCong);
        Assert.Contains("gửi lại mã", sauDo.ThongBao);
    }

    [Fact]
    public async Task MaHetHanSau10Phut()
    {
        await _service.GuiMaMoiAsync(_user);
        var ma = _sender.MaCuoi;

        _time.Advance(TimeSpan.FromMinutes(10));

        var kq = await _service.XacNhanAsync(_user, ma);
        Assert.False(kq.ThanhCong);
        Assert.Contains("hết hạn", kq.ThongBao);
    }

    [Fact]
    public async Task MaVanDungTruoc10Phut()
    {
        await _service.GuiMaMoiAsync(_user);
        var ma = _sender.MaCuoi;

        _time.Advance(TimeSpan.FromMinutes(9) + TimeSpan.FromSeconds(59));

        var kq = await _service.XacNhanAsync(_user, ma);
        Assert.True(kq.ThanhCong);
    }

    [Fact]
    public async Task GuiLaiTrongVong60Giay_BiChan_SauDoChoPhep()
    {
        await _service.GuiMaMoiAsync(_user);

        _time.Advance(TimeSpan.FromSeconds(30));
        var chan = await _service.GuiMaMoiAsync(_user);
        Assert.False(chan.ThanhCong);
        Assert.InRange(chan.ConLaiGiay, 29, 30);

        _time.Advance(TimeSpan.FromSeconds(31));
        var duocGui = await _service.GuiMaMoiAsync(_user);
        Assert.True(duocGui.ThanhCong);
    }

    [Fact]
    public async Task GuiLanThu6TrongMotGio_BiChan()
    {
        // 5 lần gửi, mỗi lần cách nhau 61 giây (đủ cooldown)
        for (int lan = 1; lan <= 5; lan++)
        {
            var kq = await _service.GuiMaMoiAsync(_user);
            Assert.True(kq.ThanhCong, $"Lần {lan} phải gửi được");
            _time.Advance(TimeSpan.FromSeconds(61));
        }

        var lanThu6 = await _service.GuiMaMoiAsync(_user);
        Assert.False(lanThu6.ThanhCong);
        Assert.Equal(EmailOtpService.ThongBaoGioiHan, lanThu6.ThongBao);
    }

    [Fact]
    public async Task GioiHanLaCuaSoTruot_SauMotGioCoTheGuiLai()
    {
        // Gửi 5 lần: lần đầu lúc t0, các lần sau cách nhau 61 giây
        for (int lan = 1; lan <= 5; lan++)
        {
            await _service.GuiMaMoiAsync(_user);
            _time.Advance(TimeSpan.FromSeconds(61));
        }

        // Lần đầu (t0) đã quá một giờ, nên được tính lại một lượt
        _time.Advance(TimeSpan.FromHours(1) - TimeSpan.FromSeconds(5 * 61) + TimeSpan.FromSeconds(1));

        var kq = await _service.GuiMaMoiAsync(_user);
        Assert.True(kq.ThanhCong);
    }

    [Fact]
    public async Task MaCuKhongDungDuoc_SauKhiGuiMaMoi()
    {
        await _service.GuiMaMoiAsync(_user);
        var maCu = _sender.MaCuoi;

        _time.Advance(TimeSpan.FromSeconds(61));
        await _service.GuiMaMoiAsync(_user);
        var maMoi = _sender.MaCuoi;

        Assert.False((await _service.XacNhanAsync(_user, maCu)).ThanhCong);
        Assert.True((await _service.XacNhanAsync(_user, maMoi)).ThanhCong);
    }

    [Fact]
    public async Task CSDL_KhongLuuMaGoc_ChiLuuBamCoMuoi()
    {
        await _service.GuiMaMoiAsync(_user);
        var ma = _sender.MaCuoi;

        var dong = await _db.EmailOtps.SingleAsync();
        Assert.Equal(32, dong.MaBam.Length);
        Assert.Equal(EmailOtpService.BamMa(ma, dong.MuoiNgauNhien), dong.MaBam);
        Assert.NotEqual(Encoding.UTF8.GetBytes(ma), dong.MaBam);
    }

    [Fact]
    public async Task GuiThatBai_KhongLuuMa_KhongVoHieuMaCu()
    {
        await _service.GuiMaMoiAsync(_user);
        var maCu = _sender.MaCuoi;

        _time.Advance(TimeSpan.FromSeconds(61));
        _sender.GuiDuoc = false;
        var kq = await _service.GuiMaMoiAsync(_user);

        Assert.False(kq.ThanhCong);
        Assert.Equal(EmailOtpService.ThongBaoGuiLoi, kq.ThongBao);
        // Mã cũ vẫn còn hiệu lực vì mã mới không gửi được
        Assert.True((await _service.XacNhanAsync(_user, maCu)).ThanhCong);
    }

    [Fact]
    public async Task VoHieuHoaMaHienCo_MaCuKhongDungDuoc()
    {
        await _service.GuiMaMoiAsync(_user);
        var ma = _sender.MaCuoi;

        await _service.VoHieuHoaMaHienCoAsync(_user.Id);

        var kq = await _service.XacNhanAsync(_user, ma);
        Assert.False(kq.ThanhCong);
    }

    // Bản giả: ghi lại mã đã gửi thay vì gửi email thật
    private class FakeEmailSender : IEmailSender
    {
        public string MaCuoi { get; private set; } = "";
        public bool GuiDuoc { get; set; } = true;

        public Task<bool> GuiMaXacThucAsync(string email, string maXacThuc)
        {
            if (GuiDuoc) MaCuoi = maXacThuc;
            return Task.FromResult(GuiDuoc);
        }
    }
}
