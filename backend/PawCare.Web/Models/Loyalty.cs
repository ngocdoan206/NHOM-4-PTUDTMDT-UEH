using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Web.Models;

// Hạng khách hàng thân thiết, xếp theo chi tiêu thực trả trong 12 tháng gần nhất
public enum HangThanhVien { ThanhVien = 1, Bac = 2, Vang = 3 }

// Loại bút toán trong sổ cái điểm
public enum LoyaltyTxType
{
    Cong = 1,        // Cộng điểm khi đơn hoàn tất (tạo một lô điểm)
    DoiVoucher = 2,  // Trừ điểm khi đổi lấy voucher
    HetHan = 3,      // Trừ điểm của các lô đã quá hạn 12 tháng
    ThuHoi = 4,      // Thu hồi điểm của đơn bị hoàn tiền, hoặc trừ điểm nợ vào lần cộng sau
    DieuChinh = 5,   // Admin điều chỉnh tay (có lý do và người làm)
    QuaVang = 6      // Ghi nhận quà tặng hằng năm của hạng Vàng
}

// Nguồn gốc voucher: do Admin tạo hay do chương trình thân thiết cấp cho một khách
public enum VoucherSource { Admin = 0, Loyalty = 1 }

// Tài khoản điểm: mỗi khách một dòng. Số dư không lưu ở đây mà tính từ các lô điểm trong sổ cái.
public class LoyaltyAccount
{
    [Key, StringLength(450)]
    public string UserId { get; set; }

    public int DiemNo { get; set; }                       // Điểm còn nợ do thu hồi không đủ; còn nợ thì khóa đổi điểm
    public HangThanhVien Tier { get; set; } = HangThanhVien.ThanhVien;
    public DateTime TierSince { get; set; }               // Mốc bắt đầu "năm hạng" để tính quà hằng năm
    public DateTime? TierGraceUntil { get; set; }         // Đang trong ân hạn trước khi xuống hạng
    public DateTime UpdatedAt { get; set; }               // Cũng dùng để khóa dòng khi đổi điểm
}

// Sổ cái điểm: chỉ thêm dòng mới, không sửa hay xóa. Muốn sửa thì thêm bút toán ngược lại.
[Index(nameof(UserId), nameof(CreatedAt))]
public class LoyaltyTransaction
{
    public int Id { get; set; }

    [Required, StringLength(450)]
    public string UserId { get; set; }

    public LoyaltyTxType Type { get; set; }

    public int Points { get; set; }                       // Dương: cộng; âm: trừ
    public int ConLai { get; set; }                       // Lô điểm còn chưa dùng (chỉ dòng Cong và DieuChinh dương)
    public DateTime? AvailableAt { get; set; }            // Từ lúc này lô được dùng (điểm chờ trong thời gian đổi trả)
    public DateTime? ExpiresAt { get; set; }              // Hạn của lô

    public int? OrderId { get; set; }
    public int? VoucherId { get; set; }

    [Precision(18, 0)]
    public decimal SoTienTinhDiem { get; set; }           // Tiền tính điểm của đơn (âm ở dòng thu hồi), dùng tính chi tiêu 12 tháng
    public DateTime? ThoiDiemHoanTat { get; set; }

    public int? NamHang { get; set; }                     // Năm hạng của quà Vàng, khóa chống tặng hai lần

    [StringLength(250)]
    public string Note { get; set; }

    [StringLength(256)]
    public string CreatedBy { get; set; }                 // Người làm khi Admin điều chỉnh hoặc thu hồi

    public DateTime CreatedAt { get; set; }
}
