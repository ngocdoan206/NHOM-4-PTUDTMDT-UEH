using System.Globalization;

namespace PawCare.Web.Services;

// Một mục của dải số liệu Trang chủ. GiaTri là số thật; Chu là chữ đã định dạng (kiểu Việt) có sẵn trong HTML
// để không có JavaScript vẫn đúng, JavaScript chỉ đếm lên tới đúng số đó.
// Nhan là dòng tên số liệu, Phu là dòng mô tả ngắn bên dưới (đã ngắt ý sẵn).
public record MucSoLieu(string Chu, double GiaTri, int SoThapPhan, string Nhan, string Phu);

// Khối "PawCare trong vài con số" ở Trang chủ. Mọi ngưỡng gom ở đây: mục nào chưa đạt ngưỡng thì không hiện (tránh khoe số nhỏ),
// còn dưới ToiThieuMuc mục đạt thì ẩn cả khối. Mọi số lấy từ CSDL, không có số đặt tay.
public static class ThongKeTrangChu
{
    public const int NguongBe = 30;          // Số bé khác nhau đã có lịch hẹn hoàn tất
    public const int NguongDanhGia = 5;      // Số lượt đánh giá để hiện điểm trung bình
    public const int NguongDichVu = 1;       // Số dịch vụ đang bán
    public const int NguongGroomer = 1;      // Số groomer đang hoạt động
    public const int NguongGiong = 1;        // Số giống có dữ liệu lộ trình chăm sóc
    public const int ToiThieuMuc = 3;        // Ít hơn số mục này thì ẩn cả khối

    private static readonly CultureInfo Vi = new("vi-VN");

    public static IReadOnlyList<MucSoLieu> Chon(int soBe, double diemTrungBinh, int soDanhGia, int soDichVu, int soGroomer, int soGiong)
    {
        var ds = new List<MucSoLieu>();
        if (soDichVu >= NguongDichVu) ds.Add(new MucSoLieu(soDichVu.ToString("N0", Vi), soDichVu, 0, "dịch vụ chăm sóc", "từ tắm đến cắt tỉa"));
        if (soGroomer >= NguongGroomer) ds.Add(new MucSoLieu(soGroomer.ToString("N0", Vi), soGroomer, 0, "groomer đang hoạt động", "nhận lịch theo giờ trống"));
        if (soGiong >= NguongGiong) ds.Add(new MucSoLieu(soGiong.ToString("N0", Vi), soGiong, 0, "giống chó, mèo", "có lộ trình chăm sóc riêng"));
        if (soDanhGia >= NguongDanhGia)
        {
            var diem = Math.Round(diemTrungBinh, 1, MidpointRounding.AwayFromZero);
            ds.Add(new MucSoLieu(diem.ToString("0.0", Vi), diem, 1, "điểm đánh giá", $"từ {soDanhGia.ToString("N0", Vi)} lượt đánh giá"));
        }
        if (soBe >= NguongBe) ds.Add(new MucSoLieu(soBe.ToString("N0", Vi), soBe, 0, "bé đã được chăm sóc", "đã hoàn tất lịch hẹn"));
        return ds.Count >= ToiThieuMuc ? ds : [];
    }
}
