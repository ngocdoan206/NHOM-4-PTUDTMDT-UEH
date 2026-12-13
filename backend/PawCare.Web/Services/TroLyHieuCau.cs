using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Ý định đọc được từ một câu khách gõ. Loai: baogia, giotrong, chinhsach, donhang, giomocua, sanpham, faq, khonghieu.
public record YDinh(string Loai, PetSpecies? Species = null, int? ServiceId = null,
                    decimal? WeightKg = null, CoatLength? Coat = null, string CauHoi = null);

// Trợ lý theo kịch bản (B7): khớp từ khóa sau khi bỏ dấu, không dùng mô hình học máy.
public static class TroLyHieuCau
{
    // Câu hỏi phải trùng nguyên văn tiêu đề ở trang /FAQ (Views/Home/Faq.cshtml); câu trả lời lấy từ chính trang đó.
    // Các câu về hủy, cọc, đến muộn không nằm ở đây vì đã có mục Chính sách.
    private static readonly (string CauHoi, string[] TuKhoa)[] Faq =
    {
        ("Vì sao phải nhập mã xác thực email?", new[] { "otp", "xac thuc", "ma xac nhan" }),
        ("Tiệm mở cửa giờ nào và đặt lịch trước bao lâu?", new[] { "truoc bao lau", "dat truoc may ngay" }),
        ("Giữ chỗ trong bao lâu?", new[] { "giu cho" }),
        ("Một lần hẹn đặt được mấy bé?", new[] { "may be", "bao nhieu be" }),
        ("Tôi được đặt tối đa bao nhiêu lịch?", new[] { "toi da", "bao nhieu lich", "may lich" }),
        ("Mèo có phụ thu riêng không?", new[] { "meo co phu thu", "phu thu meo", "meo phu thu" }),
        ("Giá dịch vụ tính thế nào?", new[] { "tinh the nao", "cach tinh gia", "phu thu" }),
        ("Tôi thanh toán bằng cách nào?", new[] { "thanh toan", "vnpay", "cod" }),
        ("Phí giao hàng bao nhiêu?", new[] { "phi giao", "ship", "giao hang" }),
        ("Tôi lấy hàng tại tiệm được không?", new[] { "lay tai tiem", "lay hang", "nhan tai tiem" }),
        ("Sản phẩm giao sai hoặc bị lỗi thì đổi thế nào?", new[] { "doi tra", "doi hang", "tra hang", "bi loi", "giao sai" }),
        ("Bé cần điều kiện gì để được tiếp nhận?", new[] { "tiem phong", "dieu kien", "tiep nhan", "mang thai", "vet thuong" }),
        ("Bé nhát hoặc hung dữ có làm được không?", new[] { "be nhat", "hung du", "ro mom" }),
        ("Cân nặng hoặc lông thực tế khác hồ sơ thì sao?", new[] { "khac ho so", "thuc te khac" }),
    };

    // Viết tắt hay gặp
    private static readonly Dictionary<string, string> VietTat = new()
    {
        ["bn"] = "bao nhieu", ["sp"] = "san pham", ["dv"] = "dich vu", ["lh"] = "lien he", ["h"] = "gio",
        ["ko"] = "khong", ["k"] = "khong", ["bg"] = "bao gia",
    };

    public static YDinh Doc(string cau, IReadOnlyList<Product> dichVu)
    {
        var goc = " " + Regex.Replace((cau ?? "").Normalize().ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim() + " ";
        var khongDau = TextHelper.NormalizeVietnamese(cau);
        var tu = Regex.Replace(khongDau, @"[^a-z0-9]+", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => VietTat.GetValueOrDefault(x, x));
        var s = " " + string.Join(" ", tu) + " ";
        var coDau = goc.Trim() != TextHelper.NormalizeVietnamese(goc);

        bool Co(params string[] ds) => ds.Any(x => s.Contains(" " + x + " "));
        bool CoGoc(params string[] ds) => ds.Any(x => goc.Contains(" " + x + " "));

        // Loài. "cho" không dấu vừa là "chó" vừa là "cho" nên chỉ nhận là chó ở vài kiểu câu rõ ràng.
        PetSpecies? loai = null;
        if (Co("meo", "miu")) loai = PetSpecies.Meo;
        else if (CoGoc("chó", "cún") || Co("cun")) loai = PetSpecies.Cho;
        else if (!coDau && (Co("con cho", "cho cho") || Regex.IsMatch(s, @" cho (\d| $)") || s.EndsWith(" cho "))) loai = PetSpecies.Cho;

        // Cân nặng và độ dài lông nếu khách ghi trong câu, ví dụ "5kg", "4,9 ký", "lông dài"
        decimal? canNang = null;
        var m = Regex.Match(khongDau, @"(\d+(?:[.,]\d+)?)\s*(kg|ky|kí|ki|can)\b");
        if (m.Success && decimal.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var kg)
            && kg >= 1 && kg <= 70) canNang = kg;
        CoatLength? long_ = Co("long dai") ? CoatLength.Dai : Co("long ngan") ? CoatLength.Ngan : null;

        // Dịch vụ: ghép các phần khách nhắc tới rồi chọn dịch vụ có đúng (hoặc ít phần thừa nhất) các phần đó
        var phan = ThanhPhanDichVu.KhongCo;
        if (coDau ? CoGoc("tắm") : Co("tam") && !Co("tam tinh")) phan |= ThanhPhanDichVu.Tam;
        if (coDau ? CoGoc("tỉa", "cắt lông") : Co("tia", "cat long")) phan |= ThanhPhanDichVu.CatTia;
        if (coDau ? CoGoc("tai") : Co("tai") && !Co("tai tiem", "tai quay")) phan |= ThanhPhanDichVu.Tai;
        if (coDau ? CoGoc("móng") : Co("mong")) phan |= ThanhPhanDichVu.Mong;
        if (Co("tron goi", "full")) phan = ThanhPhanDichVu.Tam | ThanhPhanDichVu.CatTia | ThanhPhanDichVu.Tai | ThanhPhanDichVu.Mong;

        int? idDichVu = phan == ThanhPhanDichVu.KhongCo ? null : dichVu
            .Where(d => (d.ThanhPhan & phan) == phan)
            .OrderBy(d => BitOperations.PopCount((uint)d.ThanhPhan)).ThenBy(d => d.Id)
            .Select(d => (int?)d.Id).FirstOrDefault();

        YDinh Y(string l) => new(l, loai, idDichVu, canNang, long_);

        var faq = Faq.FirstOrDefault(f => Co(f.TuKhoa));
        if (faq.CauHoi != null) return new YDinh("faq", CauHoi: faq.CauHoi);
        if (Co("huy", "coc", "dat coc", "hoan tien", "doi lich", "doi gio", "den muon", "den tre", "lo hen", "khong den", "chinh sach"))
            return Y("chinhsach");
        if (Co("don hang", "don cua toi", "don cua minh", "ma don", "lich cua toi", "lich hen cua toi", "lich cua minh", "xem don", "kiem tra don", "trang thai don"))
            return Y("donhang");
        if (Co("mo cua", "dong cua", "gio lam viec", "dia chi", "o dau", "hotline", "sdt", "so dien thoai", "lien he"))
            return Y("giomocua");
        if (Co("san pham", "thuc an", "hat", "pate", "phu kien", "do choi", "sua tam", "mua", "cua hang"))
            return Y("sanpham");
        if (Co("gio trong", "lich trong", "con cho", "con gio", "con lich", "dat lich", "hen lich", "khi nao", "may gio", "slot", "gio nao"))
        {
            // "còn chỗ" (không phải con chó): bỏ loài đoán nhầm
            if (!coDau && Co("con cho") && !Co("cho con cho")) loai = null;
            return Y("giotrong");
        }
        if (Co("gia", "bao gia", "bao nhieu", "tien", "phi") || idDichVu != null || loai != null) return Y("baogia");
        return new YDinh("khonghieu");
    }
}
