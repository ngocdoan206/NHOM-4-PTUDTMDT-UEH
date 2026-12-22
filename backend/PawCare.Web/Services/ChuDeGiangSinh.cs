namespace PawCare.Web.Services;

// Chủ đề Giáng sinh nhẹ, tự bật và tự tắt theo ngày. Đây là chỗ duy nhất quyết định:
// gỡ chủ đề thì xóa tệp này, wwwroot/css/noel.css, wwwroot/images/noel và các chỗ gọi DangBat.
public static class ChuDeGiangSinh
{
    private static readonly DateOnly TuNgay = new(2026, 12, 21);
    private static readonly DateOnly DenHetNgay = new(2027, 1, 5);

    public static bool DangBat(DateTime now)
    {
        var ngay = DateOnly.FromDateTime(now);
        return ngay >= TuNgay && ngay <= DenHetNgay;
    }
}
