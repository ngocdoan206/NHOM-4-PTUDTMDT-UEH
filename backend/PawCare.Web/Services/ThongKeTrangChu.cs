using System.Globalization;

namespace PawCare.Web.Services;

// Một mục của dải số liệu Trang chủ. GiaTri là số thật; Chu là chữ đã định dạng (kiểu Việt) có sẵn trong HTML
// để không có JavaScript vẫn đúng, JavaScript chỉ đếm lên tới đúng số đó.
public record MucSoLieu(string Chu, double GiaTri, int SoThapPhan, string Nhan);

// Dải số liệu Trang chủ. Mọi ngưỡng gom ở đây: mục nào chưa đạt ngưỡng thì không hiện (tránh khoe số nhỏ),
// còn dưới 2 mục đạt thì ẩn cả dải.
public static class ThongKeTrangChu
{
    public const int NguongBe = 30;          // Số bé khác nhau đã có lịch hẹn hoàn tất
    public const int NguongDanhGia = 10;     // Số lượt đánh giá để hiện điểm trung bình
    public const int NguongDichVu = 3;       // Số dịch vụ đang bán
    public const int ToiThieuMuc = 2;        // Ít hơn số mục này thì ẩn cả dải

    private static readonly CultureInfo Vi = new("vi-VN");

    public static IReadOnlyList<MucSoLieu> Chon(int soBe, double diemTrungBinh, int soDanhGia, int soDichVu)
    {
        var ds = new List<MucSoLieu>();
        if (soBe >= NguongBe) ds.Add(new MucSoLieu(soBe.ToString("N0", Vi), soBe, 0, "bé đã được chăm sóc"));
        if (soDanhGia >= NguongDanhGia)
        {
            var diem = Math.Round(diemTrungBinh, 1, MidpointRounding.AwayFromZero);
            ds.Add(new MucSoLieu(diem.ToString("0.0", Vi), diem, 1, "điểm đánh giá trung bình"));
        }
        if (soDichVu >= NguongDichVu) ds.Add(new MucSoLieu(soDichVu.ToString("N0", Vi), soDichVu, 0, "dịch vụ chăm sóc"));
        return ds.Count >= ToiThieuMuc ? ds : [];
    }
}
