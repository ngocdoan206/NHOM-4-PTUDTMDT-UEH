using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace PawCare.Web.Services
{
    // Cấu hình VNPay. BaseUrl, ReturnPath, Version lấy từ appsettings.json;
    // TmnCode, HashSecret lấy từ user-secrets (máy cá nhân) hoặc appsettings.Production.json (Somee).
    public class VnPayOptions
    {
        public string BaseUrl { get; set; } = "";
        public string ReturnPath { get; set; } = "";
        public string Version { get; set; } = "2.1.0";
        public string TmnCode { get; set; } = "";
        public string HashSecret { get; set; } = "";
    }

    // Kết quả đọc từ dữ liệu VNPay gửi về (ReturnUrl hoặc IPN).
    public class VnPayKetQua
    {
        public bool ChuKyHopLe { get; set; }       // chữ ký đúng => dữ liệu không bị sửa
        public bool ThanhCong { get; set; }        // VNPay báo giao dịch thành công
        public string TxnRef { get; set; } = "";   // mã tham chiếu mình gửi đi
        public long SoTien { get; set; }           // đã chia 100, đơn vị đồng
        public string MaGiaoDichVnPay { get; set; } = "";
        public string MaPhanHoi { get; set; } = "";
        public string NganHang { get; set; } = "";
        public string ThongBao { get; set; } = "";
    }

    public class VnPayService
    {
        private readonly VnPayOptions _opt;

        // Không ném lỗi khi thiếu khóa: trang vẫn chạy, chỉ ẩn lựa chọn VNPay (xem IsConfigured).
        public VnPayService(IOptions<VnPayOptions> options)
        {
            _opt = options.Value;
        }

        // true khi đã có đủ TmnCode và HashSecret (đặt bằng dotnet user-secrets hoặc appsettings.Production.json)
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_opt.TmnCode) && !string.IsNullOrWhiteSpace(_opt.HashSecret);

        // ---------- 1. TẠO LINK THANH TOÁN ----------
        // txnRef: mã tham chiếu duy nhất cho MỖI LẦN thanh toán (dùng TaoTxnRef bên dưới).
        // soTien: tổng tiền đơn, đơn vị đồng (VD 350000).
        // returnUrl: địa chỉ đầy đủ VNPay trả khách về (localhost hoặc Somee).
        public string TaoLinkThanhToan(string txnRef, long soTien, string noiDung,
                                       string ipKhach, string returnUrl)
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Chưa cấu hình VNPay. Kiểm tra IsConfigured trước khi gọi.");
            var gioVN = DateTime.UtcNow.AddHours(7);   // Việt Nam UTC+7, không có giờ mùa hè

            // SortedDictionary + so sánh Ordinal: VNPay yêu cầu sắp xếp tham số theo tên trước khi ký.
            var thamSo = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["vnp_Version"]    = _opt.Version,
                ["vnp_Command"]    = "pay",
                ["vnp_TmnCode"]    = _opt.TmnCode,
                ["vnp_Amount"]     = (soTien * 100).ToString(CultureInfo.InvariantCulture), // VNPay tính x100
                ["vnp_CurrCode"]   = "VND",
                ["vnp_TxnRef"]     = txnRef,
                ["vnp_OrderInfo"]  = BoDau(noiDung),        // VNPay khuyến nghị không dấu, không ký tự đặc biệt
                ["vnp_OrderType"]  = "other",
                ["vnp_Locale"]     = "vn",
                ["vnp_ReturnUrl"]  = returnUrl,
                ["vnp_IpAddr"]     = string.IsNullOrEmpty(ipKhach) || ipKhach == "::1" ? "127.0.0.1" : ipKhach,
                ["vnp_CreateDate"] = gioVN.ToString("yyyyMMddHHmmss"),
                ["vnp_ExpireDate"] = gioVN.AddMinutes(10).ToString("yyyyMMddHHmmss") // khớp 10 phút giữ chỗ
            };

            var chuoiThamSo = NoiThamSo(thamSo);
            var chuKy = KyHmacSha512(_opt.HashSecret, chuoiThamSo);
            return $"{_opt.BaseUrl}?{chuoiThamSo}&vnp_SecureHash={chuKy}";
        }

        // ---------- 2. ĐỌC VÀ KIỂM TRA DỮ LIỆU VNPAY GỬI VỀ ----------
        // Dùng chung cho action Return và action IPN: truyền Request.Query vào.
        public VnPayKetQua DocKetQua(IEnumerable<KeyValuePair<string, StringValues>> query)
        {
            var thamSo = new SortedDictionary<string, string>(StringComparer.Ordinal);
            string chuKyNhanDuoc = "";

            foreach (var (key, value) in query)
            {
                if (!key.StartsWith("vnp_")) continue;
                if (key == "vnp_SecureHash") { chuKyNhanDuoc = value.ToString(); continue; }
                if (key == "vnp_SecureHashType") continue;   // không đưa vào chuỗi ký
                if (!string.IsNullOrEmpty(value)) thamSo[key] = value.ToString();
            }

            var chuKyTinhLai = KyHmacSha512(_opt.HashSecret, NoiThamSo(thamSo));
            var kq = new VnPayKetQua
            {
                ChuKyHopLe = chuKyTinhLai.Equals(chuKyNhanDuoc, StringComparison.OrdinalIgnoreCase),
                TxnRef = Lay(thamSo, "vnp_TxnRef"),
                MaGiaoDichVnPay = Lay(thamSo, "vnp_TransactionNo"),
                MaPhanHoi = Lay(thamSo, "vnp_ResponseCode"),
                NganHang = Lay(thamSo, "vnp_BankCode")
            };
            long.TryParse(Lay(thamSo, "vnp_Amount"), out var soTienX100);
            kq.SoTien = soTienX100 / 100;

            // Thành công khi chữ ký đúng VÀ cả mã phản hồi lẫn trạng thái giao dịch đều là "00".
            kq.ThanhCong = kq.ChuKyHopLe
                           && kq.MaPhanHoi == "00"
                           && Lay(thamSo, "vnp_TransactionStatus") == "00";

            kq.ThongBao = !kq.ChuKyHopLe ? "Dữ liệu trả về không hợp lệ (sai chữ ký)."
                        : kq.ThanhCong ? "Thanh toán thành công."
                        : kq.MaPhanHoi == "24" ? "Bạn đã hủy thanh toán."
                        : $"Thanh toán không thành công (mã {kq.MaPhanHoi}).";
            // Bảng đầy đủ ý nghĩa vnp_ResponseCode: xem tài liệu sandbox.vnpaytest.vn/apis/docs
            return kq;
        }

        // ---------- 3. MÃ THAM CHIẾU ----------
        // Mỗi lần bấm "Thanh toán" tạo mã mới (VNPay không nhận lại mã đã dùng),
        // nhưng vẫn lấy ngược ra được mã đơn.
        public static string TaoTxnRef(string maDon) =>
            $"{maDon}_{DateTime.UtcNow.AddHours(7):yyyyMMddHHmmss}";

        public static string LayMaDon(string txnRef)
        {
            var viTri = txnRef.LastIndexOf('_');
            return viTri > 0 ? txnRef[..viTri] : txnRef;
        }

        // ---------- HÀM PHỤ ----------
        // Nối "key=value&key=value", key và value đều mã hóa URL. Chuỗi này vừa để ký vừa để gắn vào link.
        private static string NoiThamSo(SortedDictionary<string, string> thamSo) =>
            string.Join("&", thamSo
                .Where(kv => !string.IsNullOrEmpty(kv.Value))
                .Select(kv => $"{WebUtility.UrlEncode(kv.Key)}={WebUtility.UrlEncode(kv.Value)}"));

        // Chữ ký HMAC-SHA512 bằng HashSecret, xuất dạng hex chữ thường.
        private static string KyHmacSha512(string khoa, string duLieu)
        {
            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(khoa));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(duLieu));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private static string Lay(SortedDictionary<string, string> d, string key) =>
            d.TryGetValue(key, out var v) ? v : "";

        // "Thanh toán đơn PC-0012" -> "Thanh toan don PC-0012"
        private static string BoDau(string s)
        {
            var tach = s.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in tach)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' ? c : ' ');
            return sb.ToString().Normalize(NormalizationForm.FormC).Trim();
        }
    }
}