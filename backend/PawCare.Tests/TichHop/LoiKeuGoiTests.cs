using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests.TichHop;

[Collection("app")]
public class LoiKeuGoiTests(TestApp app)
{
    [Fact]
    public async Task TrangChu_ChiHienDaiChaoKhiDangNhapVaCoBe()
    {
        Assert.DoesNotContain("data-chao", await app.Client().Html("/"));
        var u = await app.TaoKhach("chao1@pawcare.test");
        Assert.DoesNotContain("data-chao", await app.Client(u).Html("/"));

        var be = await app.TaoBe(u, "Bapchao", PetSpecies.Meo, 4m);
        var html = await app.Client(u).Html("/");
        Assert.Contains("Đặt lịch lần đầu cho Bapchao", html);
        Assert.Contains($"petId={be}", html);
        Assert.Contains("serviceIds=", html);
    }

    [Theory]
    [InlineData(HangThanhVien.ThanhVien, 0)]
    [InlineData(HangThanhVien.Bac, 0)]
    [InlineData(HangThanhVien.Vang, 40)]   // đang nợ 40 điểm: số hứa phải trừ phần nợ
    public async Task DiemHuaOTrangThanhToan_DungBangDiemDuocCong(HangThanhVien hang, int diemNo)
    {
        var u = await app.TaoKhach($"diem-{hang}@pawcare.test");
        var ma = "GOIY" + (int)hang;
        var zoneId = await app.WithDb(async db =>
        {
            var now = BookingRules.Now();
            db.LoyaltyAccounts.Add(new LoyaltyAccount { UserId = u, Tier = hang, TierSince = now, UpdatedAt = now, DiemNo = diemNo });
            db.Vouchers.Add(new Voucher
            {
                Code = ma, DiscountType = DiscountType.SoTien, Value = 17_000, MinOrder = 0, UsageLimit = 5, PerUserLimit = 1,
                Audience = VoucherAudience.TatCa, StartAt = now.AddDays(-1), EndAt = now.AddDays(1), IsActive = true
            });
            var p = await db.Products.Where(x => x.Type == ItemType.SanPham && x.IsActive && x.Stock > 3).OrderBy(x => x.Id).FirstAsync();
            db.CartItems.Add(new CartItem { UserId = u, ProductId = p.Id, Quantity = 3 });
            await db.SaveChangesAsync();
            return (await db.ShippingZones.FirstAsync()).Id;
        });

        var c = app.Client(u);
        var q = JsonDocument.Parse(await c.GetStringAsync($"/Checkout/Fee?zoneId={zoneId}&voucherCode={ma}")).RootElement;
        Assert.True(q.GetProperty("voucherOk").GetBoolean());
        var hua = q.GetProperty("diem").GetInt32();

        var token = await TestApp.LayToken(c, "/Checkout");
        var r = await c.PostAsync("/Checkout/Place", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token, ["Form.ReceiverName"] = "Khach Thu", ["Form.ReceiverPhone"] = "0912345678",
            ["Form.ShippingAddress"] = "1 Duong Thu", ["Form.ShippingZoneId"] = zoneId.ToString(),
            ["Form.FulfillmentMethod"] = "GiaoTanNoi", ["Form.PaymentMethod"] = "COD", ["Form.VoucherCode"] = ma
        }));
        Assert.Equal(HttpStatusCode.Redirect, r.StatusCode);

        var orderId = await app.IdDonMoiNhat(u);
        using (var scope = app.Services.CreateScope())
        {
            var admin = scope.ServiceProvider.GetRequiredService<IAdminOrderService>();
            Assert.True((await admin.AdvanceDeliveryStatusAsync(orderId, DeliveryStatus.ChoLayHang, DeliveryStatus.DangGiao)).Success);
            Assert.True((await admin.AdvanceDeliveryStatusAsync(orderId, DeliveryStatus.DangGiao, DeliveryStatus.DaGiao)).Success);
        }
        var cong = await app.WithDb(db => db.LoyaltyTransactions.SingleAsync(t => t.OrderId == orderId && t.Type == LoyaltyTxType.Cong));
        Assert.Equal(hua, cong.ConLai);   // phần khách thực dùng được, sau khi trừ nợ
    }

    // Ví dụ đối chiếu: tạm tính 35.000 ₫ → Thành viên +35, Bạc +42 (×1,2), Vàng +52 (×1,5, làm tròn xuống)
    [Theory]
    [InlineData(HangThanhVien.ThanhVien, 35_000, 0, 35, "1,0")]
    [InlineData(HangThanhVien.Bac, 35_000, 0, 42, "1,2")]
    [InlineData(HangThanhVien.Vang, 35_000, 0, 52, "1,5")]
    [InlineData(HangThanhVien.Bac, 35_000 - 10_000, 0, 30, "1,2")]     // đã trừ mã giảm 10.000 ₫
    [InlineData(HangThanhVien.Vang, 35_000, 40, 12, "1,5")]            // trừ điểm nợ
    [InlineData(HangThanhVien.Vang, 35_000, 100, 0, "1,5")]            // nợ nhiều hơn điểm: không âm
    public void GoiY_DiemTheoHang(HangThanhVien hang, int tienTinhDiem, int diemNo, int diemMongDoi, string heSo)
    {
        var g = LoyaltyRules.GoiY(LoyaltyRules.ThongTin(hang), 0m, tienTinhDiem, diemNo);
        Assert.Equal(diemMongDoi, g.Diem);
        Assert.Equal(heSo, g.HeSo);
        Assert.True(g.DangNhap);
    }

    [Fact]
    public void GoiY_TienDoChiHienChoHangThanhVien()
    {
        var tv = LoyaltyRules.GoiY(LoyaltyRules.ThongTin(HangThanhVien.ThanhVien), 800_000m, 100_000m, 0);
        Assert.True(tv.HienTienDo);
        Assert.Equal("Bạc", tv.TenHangTiep);
        Assert.Equal(5_000_000m, tv.Nguong);
        Assert.Equal(4_200_000m, tv.ConThieu);
        Assert.Equal(16, tv.PhanTramTienDo);
        Assert.False(LoyaltyRules.GoiY(LoyaltyRules.ThongTin(HangThanhVien.Bac), 6_000_000m, 100_000m, 0).HienTienDo);
        Assert.False(LoyaltyRules.GoiY(LoyaltyRules.ThongTin(HangThanhVien.Vang), 12_000_000m, 100_000m, 0).HienTienDo);
        Assert.False(GoiYDonHang.KhachChuaDangNhap.DangNhap);
    }

    [Fact]
    public async Task GioHang_HienKhoiDiemVaPhiGiaoTheoHang()
    {
        // Thành viên: thấy thanh tiến độ, phí giao "từ"; Bạc: gạch giá gốc + Miễn phí, không có thanh
        var tv = await app.TaoKhach("tomtat-tv@pawcare.test");
        var bac = await app.TaoKhach("tomtat-bac@pawcare.test");
        await app.WithDb(async db =>
        {
            var now = BookingRules.Now();
            db.LoyaltyAccounts.Add(new LoyaltyAccount { UserId = bac, Tier = HangThanhVien.Bac, TierSince = now, UpdatedAt = now });
            var p = await db.Products.Where(x => x.Type == ItemType.SanPham && x.IsActive && x.Stock > 3).OrderBy(x => x.Id).FirstAsync();
            db.CartItems.Add(new CartItem { UserId = tv, ProductId = p.Id, Quantity = 1 });
            db.CartItems.Add(new CartItem { UserId = bac, ProductId = p.Id, Quantity = 1 });
            await db.SaveChangesAsync();
            return true;
        });
        var htmlTv = await app.Client(tv).Html("/Cart");
        Assert.Contains("chi tiêu nữa để lên hạng Bạc, miễn phí giao", htmlTv);
        Assert.Contains("role=\"progressbar\"", htmlTv);
        Assert.DoesNotContain("Miễn phí</strong>", htmlTv);
        Assert.Contains("sau khi đơn hoàn tất", htmlTv);

        var htmlBac = await app.Client(bac).Html("/Cart");
        Assert.DoesNotContain("role=\"progressbar\"", htmlBac);
        Assert.Contains("<s class=\"cart-phi-goc\">", htmlBac);
        Assert.Contains("Miễn phí</strong>", htmlBac);
        Assert.DoesNotContain("Phí giao từ", htmlBac);
        Assert.Contains("Hạng Bạc ×1,2", htmlBac);
    }
}
