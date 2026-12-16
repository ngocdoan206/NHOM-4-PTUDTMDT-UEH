using PawCare.Web.Models;

namespace PawCare.Web.ViewModels;

// Một trang chính sách: đường dẫn (/ChinhSach/<Slug>), tiêu đề và partial chứa nội dung
public record TrangChinhSach(string Slug, string TieuDe, string Partial)
{
    public const string NgayCapNhat = "12/12/2026";

    public static readonly IReadOnlyList<TrangChinhSach> DanhSach =
    [
        new("dat-lich-huy-coc", "Đặt lịch, hủy và cọc", "ChinhSach/_DatLich"),
        new("doi-tra", "Đổi trả", "ChinhSach/_DoiTra"),
        new("van-chuyen", "Vận chuyển và lấy tại tiệm", "ChinhSach/_VanChuyen"),
        new("thanh-toan", "Thanh toán", "ChinhSach/_ThanhToan"),
        new("diem-thuong", "Điểm thưởng thành viên", "ChinhSach/_DiemThuong"),
        new("bao-mat", "Bảo mật thông tin", "ChinhSach/_BaoMat"),
        new("dieu-khoan", "Điều khoản sử dụng", "ChinhSach/_DieuKhoan"),
        new("tiep-nhan-thu-cung", "Quy định tiếp nhận thú cưng", "ChinhSach/_TiepNhan")
    ];

    public static TrangChinhSach Tim(string slug) =>
        DanhSach.FirstOrDefault(t => string.Equals(t.Slug, slug, StringComparison.OrdinalIgnoreCase));
}

// Số liệu đọc từ CSDL dùng chung cho trang FAQ và chính sách (không gõ cứng giá trong View)
public record BangGiaViewModel(IReadOnlyList<SurchargeRule> PhuThu, IReadOnlyList<ShippingZone> KhuVuc)
{
    // Phụ thu cố định cho mèo: quy tắc theo loài, không theo cân nặng (cùng cách chọn với PricingService)
    public decimal PhuThuMeo => PhuThu
        .FirstOrDefault(r => r.Species == PetSpecies.Meo && !r.MinKg.HasValue && !r.MaxKg.HasValue)?.Amount ?? 0;
}

public record ChinhSachViewModel(TrangChinhSach Trang, BangGiaViewModel BangGia);

// Khối "trang trống" (giỏ, đơn, hồ sơ bé, yêu thích, 404): một câu mời và một nút
public record TrangTrong(string CauMoi, string ChuNut, string DuongDan);

// Tiêu đề và tranh của trang danh mục theo ô "Loại": chỉ Dịch vụ, chỉ Sản phẩm, hoặc cả hai
public static class TieuDeDanhMuc
{
    public static (string TieuDe, string Anh) Lay(IReadOnlyCollection<PawCare.Web.Models.ItemType> loai)
    {
        var mot = loai.Distinct().ToList();
        if (mot.Count == 1 && mot[0] == PawCare.Web.Models.ItemType.SanPham) return ("Sản phẩm", "/images/illust/san-pham.svg");
        if (mot.Count == 1) return ("Dịch vụ", "/images/illust/dich-vu.svg");
        return ("Dịch vụ & Sản phẩm", "/images/illust/dich-vu.svg");
    }
}
