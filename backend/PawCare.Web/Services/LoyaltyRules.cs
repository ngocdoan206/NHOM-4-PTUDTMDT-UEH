using System.Globalization;
using System.Security.Cryptography;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Một hạng thành viên và quyền lợi của hạng đó
public record ThongTinHang(
    HangThanhVien Hang,
    string Ten,
    string LopCss,              // Lớp CSS đổi màu nền theo hạng (wwwroot/css/thanh-vien.css)
    decimal NguongChiTieu,      // Chi tiêu 12 tháng tối thiểu để đạt hạng
    int HeSoMuoi,               // Hệ số điểm nhân 10 (10 = ×1,0; 12 = ×1,2; 15 = ×1,5) để tính bằng số nguyên
    bool MienPhiGiao,           // Miễn phí giao hàng tận nơi
    bool QuaVang);              // Được tặng 1 mã giảm 10% mỗi năm hạng

// Số dư điểm của khách: dùng được ngay và đang chờ (trong thời gian đổi trả)
public record SoDuDiem(int DungDuoc, int DangCho);

// Tóm tắt điểm của đơn đang đặt, hiện dưới tổng tiền ở giỏ hàng và trang thanh toán (partial _TomTatDiem).
// Chỉ chứa số liệu; trình duyệt không tự tính gì.
public record GoiYDonHang(
    bool DangNhap,
    int Diem,                 // Điểm khách thực nhận khi đơn hoàn tất (đã trừ điểm nợ)
    string TenHang,
    string HeSo,              // "1,0" / "1,2" / "1,5"
    bool MienPhiGiao,
    decimal ChiTieu12Thang,
    decimal Nguong,           // Ngưỡng chi tiêu của hạng kế tiếp (0 nếu không có)
    decimal ConThieu,
    string TenHangTiep)
{
    // Chưa đăng nhập: không có điểm để hiện
    public static readonly GoiYDonHang KhachChuaDangNhap = new(false, 0, null, null, false, 0m, 0m, 0m, null);

    // Thanh tiến độ lên hạng chỉ dành cho hạng chưa được miễn phí giao (hạng Thành viên)
    public bool HienTienDo => DangNhap && !MienPhiGiao && Nguong > 0 && TenHangTiep != null;
    public int PhanTramTienDo => Nguong <= 0 ? 0 : (int)Math.Clamp(Math.Floor(ChiTieu12Thang * 100m / Nguong), 0m, 100m);
}

// Hằng số và hàm thuần của chương trình khách hàng thân thiết, không đụng CSDL nên kiểm thử trực tiếp được.
// Mọi phép tính tiền và điểm chạy ở máy chủ, trình duyệt chỉ hiển thị.
public static class LoyaltyRules
{
    public const decimal DongMoiDiemTichLuy = 1000m;   // 1.000 ₫ tiền tính điểm = 1 điểm (nhân hệ số hạng)
    public const decimal DongMoiDiemDoi = 100m;        // 1 điểm = 100 ₫ khi đổi voucher (100 điểm = 10.000 ₫)
    public const int ChoDiemNgay = 7;                  // Điểm chờ 7 ngày, bằng thời hạn đổi trả sản phẩm
    public const int HanDiemThang = 12;                // Điểm hết hạn sau 12 tháng kể từ ngày ghi
    public const int ThangTinhHang = 12;               // Hạng tính trên chi tiêu 12 tháng gần nhất
    public const int AnHanXuongHangNgay = 30;          // Ân hạn trước khi xuống hạng
    public const int DiemToiThieuDoi = 100;            // Mỗi lần đổi tối thiểu 100 điểm
    public const int BoiSoDoi = 100;                   // và là bội số của 100
    public const int DiemToiDaMoiLanDoi = 5000;
    public const int HeSoDonToiThieu = 5;              // Đơn tối thiểu = 5 lần giá trị mã, nên mức giảm không quá 20% đơn
    public const int HanVoucherNgay = 30;              // Mọi voucher cấp từ điểm có hiệu lực 30 ngày
    public const int MaChuaDungToiDa = 3;              // Tối đa 3 mã điểm chưa dùng cùng lúc
    public const int LanDoiToiDaMoiThang = 5;          // Tối đa 5 lần đổi mỗi tháng
    public const int DiemDieuChinhToiDa = 5000;        // Admin chỉnh tối đa ±5.000 điểm mỗi lần
    public const int DiemDieuChinhToiDa24h = 10_000;   // Một admin chỉnh tối đa 10.000 điểm (cộng giá trị tuyệt đối) trong 24 giờ
    public const int LyDoDieuChinhToiThieu = 10;       // Lý do điều chỉnh tối thiểu 10 ký tự
    public const int DiemCongTayChoNgay = 0;           // Điểm admin cộng tay dùng được ngay; đổi số này nếu muốn có thời gian chờ
    public const int QuaVangPhanTram = 10;
    public const decimal QuaVangGiamToiDa = 150_000m;
    public const decimal QuaVangDonToiThieu = 200_000m;

    private static readonly CultureInfo Vi = new("vi-VN");

    public static readonly IReadOnlyList<ThongTinHang> CacHang = new[]
    {
        new ThongTinHang(HangThanhVien.ThanhVien, "Thành viên", "tv-thanh-vien", 0m, 10, false, false),
        new ThongTinHang(HangThanhVien.Bac, "Bạc", "tv-bac", 5_000_000m, 12, true, false),
        new ThongTinHang(HangThanhVien.Vang, "Vàng", "tv-vang", 10_000_000m, 15, true, true)
    };

    public static ThongTinHang ThongTin(HangThanhVien hang) => CacHang.First(h => h.Hang == hang);

    // Hạng cao nhất mà chi tiêu 12 tháng đạt được
    public static ThongTinHang HangTheoChiTieu(decimal chiTieu12Thang) =>
        CacHang.Last(h => chiTieu12Thang >= h.NguongChiTieu);

    // Hạng kế tiếp; null nếu đã ở hạng cao nhất
    public static ThongTinHang HangTiepTheo(ThongTinHang hang) =>
        CacHang.FirstOrDefault(h => h.Hang > hang.Hang);

    // Điểm của một đơn: floor(T × hệ số / 1.000), tính bằng số nguyên một lần, không giữ phần lẻ.
    // T = Subtotal − Discount của đơn lúc hoàn tất, không gồm phí giao. Ví dụ T = 1.250.000: 1.250, 1.500, 1.875 điểm.
    public static int DiemTichLuy(decimal tienTinhDiem, ThongTinHang hang) =>
        tienTinhDiem <= 0 ? 0 : (int)Math.Floor(tienTinhDiem * hang.HeSoMuoi / (DongMoiDiemTichLuy * 10m));

    // Hệ số điểm của hạng, định dạng kiểu Việt: 1,0 / 1,2 / 1,5
    public static string HeSoChu(ThongTinHang hang) => (hang.HeSoMuoi / 10m).ToString("0.0", Vi);

    // Tóm tắt cho đơn sản phẩm đang đặt. tienTinhDiem = tạm tính − giảm giá (không gồm phí giao);
    // điểm = DiemTichLuy trừ điểm nợ, đúng số được cộng khi đơn hoàn tất.
    public static GoiYDonHang GoiY(ThongTinHang hang, decimal chiTieu12Thang, decimal tienTinhDiem, int diemNo)
    {
        var tiep = HangTiepTheo(hang);
        var nguong = tiep?.NguongChiTieu ?? 0m;
        return new GoiYDonHang(true, Math.Max(0, DiemTichLuy(tienTinhDiem, hang) - diemNo), hang.Ten, HeSoChu(hang),
            hang.MienPhiGiao, chiTieu12Thang, nguong, Math.Max(0m, nguong - chiTieu12Thang), tiep?.Ten);
    }

    // Giá trị voucher đổi được và đơn tối thiểu để dùng
    public static decimal GiaTriVoucher(int diem) => diem * DongMoiDiemDoi;
    public static decimal DonToiThieuVoucher(int diem) => GiaTriVoucher(diem) * HeSoDonToiThieu;

    // Kiểm tra số điểm muốn đổi; trả thông báo lỗi hoặc null nếu hợp lệ
    public static string KiemTraSoDiemDoi(int diem)
    {
        if (diem < DiemToiThieuDoi) return $"Mỗi lần đổi tối thiểu {DiemToiThieuDoi:N0} điểm.";
        if (diem % BoiSoDoi != 0) return $"Số điểm đổi phải là bội số của {BoiSoDoi:N0}.";
        if (diem > DiemToiDaMoiLanDoi) return $"Mỗi lần đổi tối đa {DiemToiDaMoiLanDoi:N0} điểm.";
        return null;
    }

    // Phí giao sau ưu đãi: hạng Bạc trở lên miễn phí giao tận nơi. Dùng chung cho giỏ, báo giá và đặt hàng.
    public static decimal PhiGiaoSauUuDai(decimal phiGoc, ThongTinHang hang) => hang.MienPhiGiao ? 0m : phiGoc;

    // "Năm hạng" thứ mấy tính từ lúc đạt hạng (bắt đầu từ 1): mỗi năm hạng tặng đúng một mã quà Vàng
    public static int NamHang(DateTime tierSince, DateTime now)
    {
        var nam = now.Year - tierSince.Year;
        if (now < tierSince.AddYears(nam)) nam--;
        return Math.Max(0, nam) + 1;
    }

    // Ngày sớm nhất được tặng quà hạng Vàng: sau thời gian chờ đổi trả kể từ khi lên hạng,
    // để đơn lớn vừa lên hạng rồi trả hàng không giữ được mã quà
    public static DateTime NgayTangQuaVang(DateTime tierSince) => tierSince.AddDays(ChoDiemNgay);

    // Số điểm thu hồi cho một lần trả hàng. diemRong là số điểm đơn đã thực nhận (đã trừ phần điểm nợ trả ngay từ đơn đó).
    // Tính theo mốc tích lũy (làm tròn lên) để nhiều lần trả một phần cộng lại không lệch: trả đủ tiền thì thu đủ điểm.
    public static int DiemThuHoi(int diemRong, decimal tienTinhDiem, decimal daTra, decimal traLan)
    {
        if (diemRong <= 0 || tienTinhDiem <= 0 || traLan <= 0) return 0;
        var truoc = Math.Min(daTra, tienTinhDiem);
        var sau = Math.Min(tienTinhDiem, daTra + traLan);
        return MocThuHoi(diemRong, tienTinhDiem, sau) - MocThuHoi(diemRong, tienTinhDiem, truoc);
    }

    private static int MocThuHoi(int diemRong, decimal tienTinhDiem, decimal daTra) =>
        daTra <= 0 ? 0 : daTra >= tienTinhDiem ? diemRong : (int)Math.Ceiling(diemRong * daTra / tienTinhDiem);

    // Kiểm tra một lần admin điều chỉnh điểm; trả thông báo lỗi hoặc null nếu hợp lệ.
    // daChinh24h là tổng |điểm| mà chính admin này đã chỉnh trong 24 giờ qua.
    public static string KiemTraDieuChinh(int diem, string lyDo, int daChinh24h, bool tuChinhChoMinh)
    {
        if (tuChinhChoMinh) return "Không được tự điều chỉnh điểm của chính tài khoản mình.";
        if (diem == 0 || Math.Abs(diem) > DiemDieuChinhToiDa)
            return $"Số điểm điều chỉnh phải khác 0 và không quá ±{DiemDieuChinhToiDa:N0}.";
        if (string.IsNullOrWhiteSpace(lyDo) || lyDo.Trim().Length < LyDoDieuChinhToiThieu)
            return $"Vui lòng nhập lý do (ít nhất {LyDoDieuChinhToiThieu} ký tự).";
        if (daChinh24h + Math.Abs(diem) > DiemDieuChinhToiDa24h)
            return $"Trong 24 giờ qua bạn đã điều chỉnh {daChinh24h:N0} điểm; mỗi 24 giờ tối đa {DiemDieuChinhToiDa24h:N0} điểm (còn {Math.Max(0, DiemDieuChinhToiDa24h - daChinh24h):N0}).";
        return null;
    }

    // Mã voucher ngẫu nhiên 10 ký tự, bỏ các ký tự dễ nhầm (0, O, 1, I)
    public static string MaVoucherNgauNhien() =>
        RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZ23456789", 10);
}
