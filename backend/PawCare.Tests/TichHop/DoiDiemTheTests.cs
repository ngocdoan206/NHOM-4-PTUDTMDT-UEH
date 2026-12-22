using System.Net;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

// Trang Thành viên: thẻ thông báo đổi điểm (thành công có mã chép được, lỗi dùng vai trò alert)
[Collection("app")]
public class DoiDiemTheTests(TestApp app)
{
    [Fact]
    public async Task DoiThanhCong_HienTheCoMaVaNutChep_LoiHienTheCanhBao()
    {
        var u = await app.TaoKhach("doidiem-the@pawcare.test");
        await app.WithDb(async db =>
        {
            var now = BookingRules.Now();
            db.LoyaltyAccounts.Add(new LoyaltyAccount { UserId = u, Tier = HangThanhVien.ThanhVien, TierSince = now, UpdatedAt = now });
            db.LoyaltyTransactions.Add(new LoyaltyTransaction { UserId = u, Type = LoyaltyTxType.DieuChinh, Points = 300, ConLai = 300,
                AvailableAt = now.AddDays(-1), ExpiresAt = now.AddMonths(6), CreatedAt = now.AddDays(-2) });
            await db.SaveChangesAsync();
            return true;
        });
        var c = app.Client(u);

        async Task<HttpResponseMessage> Doi(int diem) => await c.PostAsync("/ThanhVien/DoiDiem", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = await TestApp.LayToken(c, "/ThanhVien"), ["diem"] = diem.ToString()
        }));

        Assert.Equal(HttpStatusCode.Redirect, (await Doi(100)).StatusCode);
        var html = await c.Html("/ThanhVien");
        Assert.Contains("Đã đổi 100 điểm", html);
        Assert.Contains("class=\"tv-tb__code\"", html);
        Assert.Contains("data-chep=", html);
        Assert.Contains("Giảm 10.000 ₫ cho đơn từ 50.000 ₫ · dùng ở bước thanh toán", html);
        Assert.Contains("data-chep-live", html);
        Assert.DoesNotContain("Đã đổi 100 điểm", await c.Html("/ThanhVien"));   // chỉ hiện một lần

        Assert.Equal(HttpStatusCode.Redirect, (await Doi(50)).StatusCode);       // dưới mức tối thiểu
        var loi = await c.Html("/ThanhVien");
        Assert.Contains("tv-tb--loi", loi);
        Assert.Contains("role=\"alert\"", loi);
        Assert.Contains("Mỗi lần đổi tối thiểu 100 điểm.", loi);
    }
}
