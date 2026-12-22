using Microsoft.EntityFrameworkCore;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

// Trang chủ: thứ tự khối, khối Thành viên theo chế độ khách / đã đăng nhập, đúng một h1
[Collection("app")]
public class TrangChuMoiTests(TestApp app)
{
    private static int Dem(string s, string con) => System.Text.RegularExpressions.Regex.Matches(s, System.Text.RegularExpressions.Regex.Escape(con)).Count;

    [Fact]
    public async Task Khach_ThayKhoiThanhVienCheDoKhach_KhongCoDaiChao()
    {
        var html = await app.Client().Html("/");
        Assert.Equal(1, Dem(html, "<h1"));
        Assert.Contains("Thành viên thân thiết", html);
        Assert.Contains("Đăng ký thành viên", html);
        Assert.DoesNotContain("Xem điểm của tôi", html);
        Assert.DoesNotContain("Hạng của bạn", html);
        Assert.DoesNotContain("data-chao", html);
        // Ba thẻ lấy từ LoyaltyRules.CacHang; số hệ số định dạng kiểu Việt
        Assert.Contains("×1,0 điểm", html);
        Assert.Contains("×1,2 điểm", html);
        Assert.Contains("×1,5 điểm", html);
        Assert.Contains("Mọi khách có tài khoản", html);
        Assert.Contains("Miễn phí giao hàng", html);
        Assert.Contains("Quà mã giảm 10% mỗi năm", html);
        Assert.Contains("100 điểm đổi 10.000 ₫", html);
        // Thứ tự khối
        var vi = new[] { "id=\"services-title\"", "id=\"qt-title\"", "id=\"tvtc-title\"", "id=\"about-title\"", "id=\"home-faq-title\"" }.Select(k => html.IndexOf(k, StringComparison.Ordinal)).ToArray();
        Assert.All(vi, i => Assert.True(i > 0));
        Assert.Equal(vi.OrderBy(i => i), vi);
        Assert.Contains("Một buổi chăm sóc tại PawCare", html);
        Assert.Contains("Tỉa chi tiết", html);
    }

    [Fact]
    public async Task DaDangNhap_ThayHangCuaMinhVaThanhTienDo()
    {
        var u = await app.TaoKhach("tc-hang@pawcare.test");
        var html = await app.Client(u).Html("/");
        Assert.Contains("Hạng của bạn", html);
        Assert.Contains("Xem điểm của tôi", html);
        Assert.DoesNotContain("Đăng ký thành viên", html);
        Assert.Contains("Tiến độ lên hạng Bạc", html);
        Assert.Contains("0 / 5.000.000 ₫ trong 12 tháng", html);
        Assert.Equal(1, Dem(html, "<h1"));
    }

    [Fact]
    public async Task KhoiSoLieu_LayTuCsdl_VaChiHienKhiDuBaMuc()
    {
        var html = await app.Client().Html("/");
        var soDichVu = await app.WithDb(db => db.Products.CountAsync(p => p.IsActive && p.Type == ItemType.DichVu));
        var soGroomer = await app.WithDb(db => db.Groomers.CountAsync(g => g.IsActive));
        var soGiong = CareBreeds.All.Count;     // đúng danh sách giống trang Lộ trình dùng
        var soDanhGia = await app.WithDb(db => db.Reviews.CountAsync());
        var tb = soDanhGia == 0 ? 0 : await app.WithDb(db => db.Reviews.AverageAsync(r => (double)r.Rating));
        var soBe = await app.WithDb(db => db.Appointments.Where(a => a.Status == OrderStatus.HoanTat && a.PetId != null && !a.Order.Code.StartsWith("DEMO-")).Select(a => a.PetId).Distinct().CountAsync());
        var mong = ThongKeTrangChu.Chon(soBe, tb, soDanhGia, soDichVu, soGroomer, soGiong);
        Assert.Equal(mong.Count > 0, html.Contains("class=\"so-lieu-khoi\""));
        Assert.Equal(mong.Count > 0, html.Contains("Cam kết của PawCare"));
        Assert.DoesNotContain("chạy bằng số thật", html);
        if (mong.Count == 0) return;
        Assert.Contains("PawCare trong vài con số", html);
        // Số trong HTML là số thật từ CSDL (đã có sẵn, không cần JavaScript)
        foreach (var m in mong) Assert.Contains($">{m.Chu}</strong><span class=\"so-lieu__nhan\">{m.Nhan}</span><span class=\"so-lieu__phu\">{m.Phu}</span>", html);
        Assert.Contains($"data-dem=\"{soDichVu}\"", html);
        Assert.Contains($"data-dem=\"{soGroomer}\"", html);
        // Thẻ cam kết lấy hằng số từ BookingRules / LoyaltyRules
        Assert.Contains($"hoàn cọc khi hủy trước {BookingRules.FullRefundHours} giờ", html);
        Assert.Contains($"{BookingRules.HoldMinutes} phút", html);
        Assert.Contains($"{LoyaltyRules.DongMoiDiemTichLuy:N0} đ = 1 điểm".Replace(',', '.'), html);
        Assert.Contains("100 điểm đổi 10.000 đ", html);
        Assert.DoesNotContain("<h1", html.Substring(html.IndexOf("so-lieu-khoi", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task Hero_NgatDongCoDinh_MoTaMoi()
    {
        var html = await app.Client().Html("/");
        Assert.Contains("<span class=\"hero-dong\">Chăm sóc thú cưng,</span>", html);
        Assert.Contains("<span class=\"hero-gach\">an tâm</span> từng khoảnh khắc", html);
        Assert.Contains("Grooming chuyên nghiệp, báo giá minh bạch và đặt lịch trực tuyến theo giờ trống thật của groomer.", html);
        Assert.Contains("Đặt lịch ngay", html);
    }
}
