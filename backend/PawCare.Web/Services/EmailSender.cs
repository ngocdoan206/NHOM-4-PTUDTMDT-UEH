using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;

namespace PawCare.Web.Services;

// Cấu hình gửi email (mục Smtp trong cấu hình).
// Smtp:User và Smtp:Password đặt bằng dotnet user-secrets (máy phát triển)
// hoặc appsettings.Production.json (đã có trong .gitignore), KHÔNG ghi vào file được git theo dõi.
public class SmtpOptions
{
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromName { get; set; } = "PawCare";
}

// Dịch vụ gửi mã OTP. Tách interface để kiểm thử có thể thay bằng bản giả.
public interface IEmailSender
{
    // Gửi mã xác thực; trả về true nếu coi như đã gửi được.
    Task<bool> GuiMaXacThucAsync(string email, string maXacThuc);
}

// Gửi email qua Gmail SMTP (STARTTLS, cổng 587) bằng System.Net.Mail.
// Thiếu cấu hình: ở Development thì in mã ra console để vẫn test được; ở Production thì trả về false.
public class EmailSender : IEmailSender
{
    private readonly SmtpOptions _opt;
    private readonly Microsoft.Extensions.Hosting.IHostEnvironment _env;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(
        IOptions<SmtpOptions> options,
        Microsoft.Extensions.Hosting.IHostEnvironment env,
        ILogger<EmailSender> logger)
    {
        _opt = options.Value;
        _env = env;
        _logger = logger;
    }

    // true khi đã có đủ máy chủ, tài khoản và mật khẩu ứng dụng (App Password)
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_opt.Host)
        && !string.IsNullOrWhiteSpace(_opt.User)
        && !string.IsNullOrWhiteSpace(_opt.Password);

    public async Task<bool> GuiMaXacThucAsync(string email, string maXacThuc)
    {
        if (!IsConfigured)
        {
            if (_env.IsDevelopment())
            {
                // Chỉ dùng khi phát triển: mã nằm trên console, không gửi đi đâu
                Console.WriteLine();
                Console.WriteLine("[CẢNH BÁO] Chưa cấu hình Smtp. Mã xác thực email (chỉ dùng để test): " + maXacThuc);
                Console.WriteLine();
                return true;
            }

            _logger.LogError("Chưa cấu hình Smtp:User / Smtp:Password nên không gửi được email xác thực.");
            return false;
        }

        try
        {
            using var smtp = new SmtpClient(_opt.Host, _opt.Port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(_opt.User, _opt.Password),
                Timeout = 15000
            };

            using var mail = new MailMessage
            {
                From = new MailAddress(_opt.User, _opt.FromName, Encoding.UTF8),
                Subject = "Mã xác thực email PawCare",
                SubjectEncoding = Encoding.UTF8,
                Body = DungNoiDungHtml(maXacThuc),
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };
            mail.To.Add(email);

            await smtp.SendMailAsync(mail);
            return true;
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or ArgumentException)
        {
            // Chỉ ghi loại lỗi, không ghi thông điệp từ máy chủ SMTP hay mật khẩu
            _logger.LogError("Gửi email xác thực thất bại: {LoaiLoi}", ex.GetType().Name);
            return false;
        }
    }

    // Nội dung HTML đơn giản: logo chữ PawCare, mã 6 số cỡ lớn, hạn 10 phút, lời nhắc bỏ qua
    public static string DungNoiDungHtml(string maXacThuc)
    {
        return $"""
            <div style="font-family:Arial,Helvetica,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#1F2933;">
              <div style="font-size:28px;font-weight:700;color:#007A6E;">PawCare</div>
              <p style="font-size:16px;line-height:1.5;">Xin chào,</p>
              <p style="font-size:16px;line-height:1.5;">Mã xác thực email của bạn là:</p>
              <div style="font-size:36px;font-weight:700;letter-spacing:8px;margin:16px 0;color:#1F2933;">{WebUtility.HtmlEncode(maXacThuc)}</div>
              <p style="font-size:16px;line-height:1.5;">Mã có hiệu lực trong 10 phút.</p>
              <p style="font-size:13px;line-height:1.5;color:#5C6570;">Nếu bạn không đăng ký, hãy bỏ qua email này.</p>
            </div>
            """;
    }
}
