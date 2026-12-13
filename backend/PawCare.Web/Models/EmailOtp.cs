namespace PawCare.Web.Models;

// Mã OTP xác thực email khi đăng ký hoặc đăng nhập tài khoản chưa xác thực (F01).
// Chỉ lưu bản băm SHA-256 có muối ngẫu nhiên, không lưu mã 6 số gốc.
// Mỗi lần gửi mã là một dòng; khi có mã mới, các dòng cũ được đánh dấu DaDung.
public class EmailOtp
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; }

    public byte[] MaBam { get; set; } = Array.Empty<byte>();
    public byte[] MuoiNgauNhien { get; set; } = Array.Empty<byte>();

    // Thời điểm gửi và hết hạn, lưu theo UTC
    public DateTime ThoiDiemGui { get; set; }
    public DateTime HetHanLuc { get; set; }

    // Đếm số lần nhập sai; đủ 5 lần thì mã bị vô hiệu
    public int SoLanNhapSai { get; set; }

    // true khi mã đã dùng thành công, đã bị vô hiệu hoặc đã có mã mới thay thế
    public bool DaDung { get; set; }
}
