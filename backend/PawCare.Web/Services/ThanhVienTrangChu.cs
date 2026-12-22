using PawCare.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Web.Services;

// Khối "Thành viên thân thiết" ở Trang chủ khi khách đã đăng nhập: hạng hiện tại và tiến độ THẬT lên hạng kế tiếp
// (chi tiêu 12 tháng, cùng nguồn với trang Thành viên). HangTiep null nghĩa là đã ở hạng cao nhất.
public record ThanhVienTrangChu(ThongTinHang Hang, ThongTinHang HangTiep, decimal ChiTieu12Thang, decimal ConThieu, int PhanTram)
{
    public static async Task<ThanhVienTrangChu> TaiAsync(ApplicationDbContext db, string userId, DateTime now)
    {
        var hang = await LoyaltyService.HangHienTaiAsync(db, userId);
        var chiTieu = await LoyaltyService.ChiTieu12ThangAsync(db, userId, now);
        var tiep = LoyaltyRules.HangTiepTheo(hang);
        if (tiep == null) return new(hang, null, chiTieu, 0m, 100);
        var phanTram = (int)Math.Clamp(Math.Floor(chiTieu * 100m / tiep.NguongChiTieu), 0m, 100m);
        return new(hang, tiep, chiTieu, Math.Max(0m, tiep.NguongChiTieu - chiTieu), phanTram);
    }
}
