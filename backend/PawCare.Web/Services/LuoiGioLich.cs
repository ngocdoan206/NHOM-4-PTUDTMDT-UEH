namespace PawCare.Web.Services;

// Phép tính vị trí trên lưới giờ của trang Lịch Admin. Dùng chung một công thức cho trục giờ, khối lịch và đường "giờ hiện tại".
public static class LuoiGioLich
{
    // Mỗi giờ cao 72px, tức 1 phút = 1,2px (khớp data-px-per-min và --hour trong Schedule.cshtml)
    public const int PxMoiGio = 72;

    // Vị trí (px) của một số phút trong ngày so với giờ bắt đầu lưới
    public static int Px(int phutTrongNgay, int gridStartMin) => (phutTrongNgay - gridStartMin) * PxMoiGio / 60;

    // Vị trí đường giờ hiện tại, tính từ mép trên của vùng lưới (ngay dưới hàng tiêu đề groomer).
    // Trả null khi giờ nằm ngoài khung lưới [gridStartMin, gridEndMin). Tham số là giờ Việt Nam.
    public static int? ViTriGioHienTai(DateTime gioVietNam, int gridStartMin, int gridEndMin)
    {
        int phut = gioVietNam.Hour * 60 + gioVietNam.Minute;
        return phut >= gridStartMin && phut < gridEndMin ? Px(phut, gridStartMin) : null;
    }

    // Như trên nhưng nhận thời điểm UTC và đổi sang giờ Việt Nam trước khi tính
    public static int? ViTriGioHienTaiTuUtc(DateTime utc, int gridStartMin, int gridEndMin)
        => ViTriGioHienTai(BookingRules.ToVietnam(utc), gridStartMin, gridEndMin);
}
