using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PawCare.Web.Services;

namespace PawCare.Tests;

// Kiểm thử cấu hình và nội dung email của EmailSender (không gửi email thật).
public class EmailSenderTests
{
    private static EmailSender TaoSender(string moiTruong, string matKhau = "", string nguoiGui = "")
    {
        var opt = new SmtpOptions { Host = "smtp.gmail.com", Port = 587, User = nguoiGui, Password = matKhau, FromName = "PawCare" };
        return new EmailSender(Options.Create(opt), new MoiTruong(moiTruong), NullLogger<EmailSender>.Instance);
    }

    [Fact]
    public void ThieuMatKhau_ChuaCauHinh()
    {
        Assert.False(TaoSender("Production", matKhau: "", nguoiGui: "nhom@gmail.com").IsConfigured);
        Assert.False(TaoSender("Production", matKhau: "abcd efgh ijkl mnop", nguoiGui: "").IsConfigured);
    }

    [Fact]
    public void DayDuCauHinh_DaCauHinh()
    {
        Assert.True(TaoSender("Production", matKhau: "abcdefghijklmnop", nguoiGui: "nhom@gmail.com").IsConfigured);
    }

    [Fact]
    public async Task Production_ThieuCauHinh_TraVeLoi()
    {
        var sender = TaoSender("Production");
        var kq = await sender.GuiMaXacThucAsync("khach@test.vn", "123456");
        Assert.False(kq);
    }

    [Fact]
    public async Task Development_ThieuCauHinh_VanCoiLaDaGui()
    {
        // Ở Development mã được in ra console để test; không gửi đi đâu
        var sender = TaoSender("Development");
        var kq = await sender.GuiMaXacThucAsync("khach@test.vn", "123456");
        Assert.True(kq);
    }

    [Fact]
    public void NoiDungEmail_CoMaLonVaCacDongYeuCau()
    {
        var html = EmailSender.DungNoiDungHtml("048213");

        Assert.Contains("048213", html);
        Assert.Contains("#007A6E", html);
        Assert.Contains("PawCare", html);
        Assert.Contains("Mã có hiệu lực trong 10 phút", html);
        Assert.Contains("Nếu bạn không đăng ký, hãy bỏ qua email này", html);
    }

    // Môi trường giả để truyền tên môi trường cho EmailSender
    private class MoiTruong : IHostEnvironment
    {
        public MoiTruong(string ten) { EnvironmentName = ten; }
        public string EnvironmentName { get; set; }
        public string ApplicationName { get; set; } = "PawCare.Tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; }
    }
}
