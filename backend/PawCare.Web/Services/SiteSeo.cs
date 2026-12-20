namespace PawCare.Web.Services;

// Địa chỉ gốc của website (khóa cấu hình Site:BaseUrl) dùng cho canonical, og:url và sitemap.
// Không bao giờ lấy từ header Host của yêu cầu: kẻ gửi header giả có thể làm trang in ra địa chỉ sai.
// Thiếu khóa hoặc khóa không phải địa chỉ http/https tuyệt đối thì BaseUrl = null và các thẻ phụ thuộc bị bỏ.
public class SiteSeo
{
    public const string MoTaMacDinh =
        "PawCare: tiệm spa, grooming và cửa hàng thú cưng tại TP.HCM. Đặt lịch theo giờ trống của groomer, mua thức ăn và phụ kiện cho chó mèo.";

    public string BaseUrl { get; }

    public SiteSeo(IConfiguration config)
    {
        var raw = config["Site:BaseUrl"]?.Trim();
        if (Uri.TryCreate(raw, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment))
        {
            BaseUrl = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
        }
    }

    // Địa chỉ tuyệt đối của một đường dẫn; null nếu chưa cấu hình BaseUrl
    public string Absolute(string path)
    {
        if (BaseUrl == null) return null;
        if (string.IsNullOrEmpty(path) || path == "/") return BaseUrl + "/";
        return BaseUrl + (path.StartsWith('/') ? path : "/" + path);
    }

    // Controller của các trang riêng tư (cần đăng nhập, quản trị, giỏ và thanh toán): không cho công cụ tìm kiếm lập chỉ mục
    private static readonly HashSet<string> TrangRiengTu = new(StringComparer.OrdinalIgnoreCase)
    {
        "Account", "Cart", "Checkout", "Orders", "Booking", "Pets", "Favorites", "Vouchers",
        "ThanhToan", "ThanhVien", "GroomingHistory", "GroomingReports", "DangNhapNhanh", "TroLy", "Reviews",
        "Admin", "AdminGroomers", "AdminLoyalty", "AdminOrders", "AdminProducts", "Banners"
    };

    public static bool LaTrangRiengTu(string area, string controller, string action) =>
        string.Equals(area, "Identity", StringComparison.OrdinalIgnoreCase)
        || (controller != null && TrangRiengTu.Contains(controller))
        || (controller == "Home" && action is "Error" or "TrangLoi");
}
