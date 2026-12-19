using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Web.ViewModels;

// Một dòng trong lịch sử điểm: số dương là được cộng, số âm là đã dùng, hết hạn hoặc bị thu hồi
public record LichSuDiem(DateTime Ngay, string MoTa, int Diem, DateTime? HetHan, DateTime? ChoDen);

// Trang Thành viên (khách hàng thân thiết)
public class LoyaltyPageViewModel
{
    public int DiemDungDuoc { get; set; }
    public int DiemDangCho { get; set; }
    public int DiemNo { get; set; }
    public decimal ChiTieu12Thang { get; set; }
    public ThongTinHang Hang { get; set; }
    public ThongTinHang HangTiep { get; set; }          // null nếu đã ở hạng cao nhất
    public decimal ConThieu { get; set; }               // Số tiền còn thiếu để lên hạng tiếp theo
    public int TienDoPhanTram { get; set; }
    public DateTime? AnHanDen { get; set; }             // Đang trong ân hạn trước khi xuống hạng
    public int DiemSapHetHan { get; set; }              // Điểm hết hạn trong 30 ngày tới
    public DateTime? NgaySapHetHan { get; set; }
    public int MaChuaDung { get; set; }                 // Số mã điểm chưa dùng (tối đa 3)
    public int LanDoiThangNay { get; set; }             // Số lần đổi trong tháng (tối đa 5)
    public DateTime? QuaVangTu { get; set; }            // Ngày được tặng quà hạng Vàng, chỉ có khi chưa tới ngày đó
    public List<LichSuDiem> LichSu { get; set; } = new();
    public List<Voucher> VoucherCuaToi { get; set; } = new();
}

// Admin: danh sách khách và số điểm
public record AdminDiemRow(string UserId, string Email, string HoTen, int DungDuoc, int DangCho, int DiemNo, ThongTinHang Hang);

public class AdminDiemIndexViewModel
{
    public string Q { get; set; }
    public List<AdminDiemRow> Rows { get; set; } = new();
}

// Admin: sổ cái của một khách
public class AdminDiemDetailViewModel
{
    public string UserId { get; set; }
    public string Email { get; set; }
    public string HoTen { get; set; }
    public int DungDuoc { get; set; }
    public int DangCho { get; set; }
    public int DiemNo { get; set; }
    public decimal ChiTieu12Thang { get; set; }
    public ThongTinHang Hang { get; set; }
    public DateTime? AnHanDen { get; set; }
    public List<LoyaltyTransaction> SoCai { get; set; } = new();
}

// Điểm của một đơn đã hoàn tất, hiện ở khung "Điểm thành viên" trên trang chi tiết đơn của Admin
public record AdminOrderDiem(int DiemDaCong, decimal TienTinhDiem, decimal TienDaTraLai, decimal ConThuHoiDuoc, int DiemDaThuHoi);
