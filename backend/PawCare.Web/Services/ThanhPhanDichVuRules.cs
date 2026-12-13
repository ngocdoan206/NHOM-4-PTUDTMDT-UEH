using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Bước 2: không chọn trùng thành phần (Tắm, Cắt tỉa, Tai, Móng) trong cùng một bé.
// Ví dụ đã chọn Combo tắm + tai + móng thì không chọn thêm Tắm sấy, Vệ sinh tai, Cắt móng, nhưng vẫn chọn được Cắt tỉa.
// Dùng chung cho máy chủ (kiểm tra khi giữ chỗ) và trang Đặt lịch (làm mờ ô bị khóa, ghi lý do).
public static class ThanhPhanDichVuRules
{
    // Hai dịch vụ trùng nhau khi có chung ít nhất một thành phần
    public static bool Trung(ThanhPhanDichVu a, ThanhPhanDichVu b) => (a & b) != 0;

    // Lý do dịch vụ `dv` bị khóa khi bé đã chọn `daChon`; null nếu chọn được.
    // Dịch vụ đang được chọn thì không tự khóa chính nó.
    public static string LyDoKhoa(Product dv, IEnumerable<Product> daChon)
    {
        var trung = daChon.FirstOrDefault(x => x.Id != dv.Id && Trung(x.ThanhPhan, dv.ThanhPhan));
        return trung == null ? null : $"Đã có trong {trung.Name}";
    }

    // Kiểm tra cả danh sách dịch vụ của một bé; trả về câu lỗi đầu tiên hoặc null
    public static string KiemTra(string tenBe, IReadOnlyList<Product> dichVu)
    {
        for (var i = 0; i < dichVu.Count; i++)
            for (var j = i + 1; j < dichVu.Count; j++)
                if (Trung(dichVu[i].ThanhPhan, dichVu[j].ThanhPhan))
                    return $"{tenBe}: {dichVu[j].Name} trùng với {dichVu[i].Name}. Mỗi phần chỉ chọn một lần.";
        return null;
    }
}
