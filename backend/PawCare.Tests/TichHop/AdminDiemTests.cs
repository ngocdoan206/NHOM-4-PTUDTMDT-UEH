using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Tests.TichHop;

// Admin > Điểm thân thiết: liệt kê mọi khách (trừ Admin), lọc, sắp xếp, phân trang, số dư khớp SoDuAsync
[Collection("app")]
public class AdminDiemTests(TestApp app)
{
    private async Task<AdminDiemIndexViewModel> Tim(AdminDiemQuery q)
    {
        using var scope = app.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<LoyaltyService>().TimKhachAsync(q);
    }

    private Task<bool> TaoDiem(string userId, HangThanhVien? hang, int dung = 0, int cho = 0, decimal chiTieu = 0m, int diemNo = 0) =>
        app.WithDb(async db =>
        {
            var now = BookingRules.Now();
            if (hang != null) db.LoyaltyAccounts.Add(new LoyaltyAccount { UserId = userId, Tier = hang.Value, TierSince = now, UpdatedAt = now, DiemNo = diemNo });
            // Dùng bút toán điều chỉnh cho lô điểm (chỉ bút toán Cộng bị ràng buộc duy nhất theo đơn); chi tiêu ghi qua một dòng thu hồi mô phỏng
            if (dung > 0)
                db.LoyaltyTransactions.Add(new LoyaltyTransaction { UserId = userId, Type = LoyaltyTxType.DieuChinh, Points = dung, ConLai = dung, AvailableAt = now.AddDays(-1),
                    ExpiresAt = now.AddMonths(6), CreatedAt = now.AddDays(-10) });
            if (cho > 0)
                db.LoyaltyTransactions.Add(new LoyaltyTransaction { UserId = userId, Type = LoyaltyTxType.DieuChinh, Points = cho, ConLai = cho, AvailableAt = now.AddDays(3),
                    ExpiresAt = now.AddMonths(6), CreatedAt = now });
            if (chiTieu > 0)
                db.LoyaltyTransactions.Add(new LoyaltyTransaction { UserId = userId, Type = LoyaltyTxType.ThuHoi, Points = 0, ConLai = 0, SoTienTinhDiem = chiTieu,
                    ThoiDiemHoanTat = now.AddDays(-10), CreatedAt = now.AddDays(-10) });
            await db.SaveChangesAsync();
            return true;
        });

    private async Task<string> TaoAdmin(string email)
    {
        using var scope = app.Services.CreateScope();
        var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Quan tri thu" };
        Assert.True((await um.CreateAsync(u, TestApp.MatKhauTest)).Succeeded);
        Assert.True((await um.AddToRoleAsync(u, SeedData.AdminRole)).Succeeded);
        return u.Id;
    }

    [Fact]
    public async Task KhachChuaCoTaiKhoanDiem_VanHien_KhongTaoDong_AdminKhongHien()
    {
        var khach = await app.TaoKhach("ad-moi@pawcare.test");
        var admin = await TaoAdmin("ad-quantri@pawcare.test");

        var vm = await Tim(new AdminDiemQuery(Q: "ad-moi@"));
        var dong = Assert.Single(vm.Rows);
        Assert.Equal(khach, dong.UserId);
        Assert.Equal(HangThanhVien.ThanhVien, dong.Hang.Hang);
        Assert.Equal(0, dong.DungDuoc);
        Assert.Equal(0, dong.DangCho);
        Assert.Null(dong.ChoDen);
        Assert.False(await app.WithDb(db => db.LoyaltyAccounts.AnyAsync(a => a.UserId == khach)));   // chỉ xem: không tạo dòng

        Assert.Empty((await Tim(new AdminDiemQuery(Q: "ad-quantri@"))).Rows);
        Assert.Empty((await Tim(new AdminDiemQuery(Q: ""))).Rows.Where(r => r.UserId == admin));
        Assert.Null((await Tim(new AdminDiemQuery())).Rows.FirstOrDefault(r => r.UserId == admin));
    }

    [Fact]
    public async Task TrangMacDinh_KhongGoQ_ThayKhachMoiTao()
    {
        var u = await app.TaoKhach("ad-macdinh@pawcare.test");
        // Mặc định hạng giảm dần rồi dùng được giảm dần: khách mới (hạng Thành viên, 0 điểm) nằm ở các trang sau, nhưng tổng số phải tính cả họ
        var vm = await Tim(new AdminDiemQuery());
        Assert.True(vm.TongKhach >= 1);
        var tatCa = await Tim(new AdminDiemQuery(Q: "ad-macdinh"));
        Assert.Equal(u, Assert.Single(tatCa.Rows).UserId);
        Assert.Equal("hang", vm.Sort);
        Assert.Equal("desc", vm.Dir);
    }

    [Fact]
    public async Task SoDuKhopSoDuAsync_VaChoDenVaChiTieu()
    {
        var u = await app.TaoKhach("ad-sodu@pawcare.test");
        await TaoDiem(u, HangThanhVien.Bac, dung: 120, cho: 30, chiTieu: 1_500_000m, diemNo: 5);

        var dong = Assert.Single((await Tim(new AdminDiemQuery(Q: "ad-sodu@"))).Rows);
        var soDu = await app.WithDb(db => LoyaltyService.SoDuAsync(db, u, BookingRules.Now()));
        Assert.Equal(soDu.DungDuoc, dong.DungDuoc);
        Assert.Equal(soDu.DangCho, dong.DangCho);
        Assert.Equal(120, dong.DungDuoc);
        Assert.Equal(30, dong.DangCho);
        Assert.Equal(5, dong.DiemNo);
        Assert.Equal(1_500_000m, dong.ChiTieu12Thang);
        Assert.Equal(BookingRules.Now().AddDays(3).Date, dong.ChoDen!.Value.Date);
        Assert.Equal(HangThanhVien.Bac, dong.Hang.Hang);
    }

    [Fact]
    public async Task LocTheoHang_SapXep_TimKiem()
    {
        var a = await app.TaoKhach("ad-sx-a@pawcare.test");
        var b = await app.TaoKhach("ad-sx-b@pawcare.test");
        var c = await app.TaoKhach("ad-sx-c@pawcare.test");
        await TaoDiem(a, HangThanhVien.Vang, dung: 50, chiTieu: 10_000_000m);
        await TaoDiem(b, HangThanhVien.Bac, dung: 900, chiTieu: 6_000_000m);
        await TaoDiem(c, null, dung: 10);   // chưa có tài khoản điểm nhưng có lô điểm: vẫn là hạng Thành viên

        // Mặc định: hạng giảm dần rồi dùng được giảm dần
        var mac = (await Tim(new AdminDiemQuery(Q: "ad-sx-"))).Rows.Select(r => r.UserId).ToList();
        Assert.Equal([a, b, c], mac);
        // Hạng tăng dần
        Assert.Equal([c, b, a], (await Tim(new AdminDiemQuery("ad-sx-", "hang", "asc"))).Rows.Select(r => r.UserId).ToList());
        // Dùng được giảm dần
        Assert.Equal([b, a, c], (await Tim(new AdminDiemQuery("ad-sx-", "dungduoc", "desc"))).Rows.Select(r => r.UserId).ToList());
        // Chi tiêu tăng dần
        Assert.Equal(b, (await Tim(new AdminDiemQuery("ad-sx-", "chitieu", "asc"))).Rows.Select(r => r.UserId).Skip(1).First());
        // Mới tham gia: người tạo sau đứng trước
        Assert.Equal([c, b, a], (await Tim(new AdminDiemQuery("ad-sx-", "moi", "desc"))).Rows.Select(r => r.UserId).ToList());
        // Lọc hạng
        Assert.Equal([b], (await Tim(new AdminDiemQuery("ad-sx-", Hang: "bac"))).Rows.Select(r => r.UserId).ToList());
        Assert.Equal([a], (await Tim(new AdminDiemQuery("ad-sx-", Hang: "vang"))).Rows.Select(r => r.UserId).ToList());
        Assert.Equal([c], (await Tim(new AdminDiemQuery("ad-sx-", Hang: "thanhvien"))).Rows.Select(r => r.UserId).ToList());
        // Tham số lạ về mặc định
        var la = await Tim(new AdminDiemQuery("ad-sx-", "xyz", "abc", "kimcuong", -5));
        Assert.Equal(("hang", "desc", "tatca", 1), (la.Sort, la.Dir, la.Hang, la.Page));
        // Tìm theo tên và số điện thoại
        await app.WithDb(async db =>
        {
            var ub = await db.Users.FirstAsync(x => x.Id == b);
            ub.FullName = "Tran Thi Doremon"; ub.PhoneNumber = "0987000111";
            await db.SaveChangesAsync();
            return true;
        });
        Assert.Equal(b, Assert.Single((await Tim(new AdminDiemQuery(Q: "doremon"))).Rows).UserId);
        Assert.Equal(b, Assert.Single((await Tim(new AdminDiemQuery(Q: "0987000111"))).Rows).UserId);
    }

    [Fact]
    public async Task PhanTrang_20DongMoiTrang_VaDaiTomTat()
    {
        for (var i = 0; i < 25; i++) await app.TaoKhach($"ad-pt-{i:00}@pawcare.test");

        var t1 = await Tim(new AdminDiemQuery("ad-pt-", Page: 1));
        Assert.Equal(25, t1.TotalItems);
        Assert.Equal(2, t1.TotalPages);
        Assert.Equal(20, t1.Rows.Count);
        var t2 = await Tim(new AdminDiemQuery("ad-pt-", Page: 2));
        Assert.Equal(5, t2.Rows.Count);
        Assert.Empty(t1.Rows.Select(r => r.UserId).Intersect(t2.Rows.Select(r => r.UserId)));
        Assert.Equal(2, (await Tim(new AdminDiemQuery("ad-pt-", Page: 99))).Page);   // trang quá lớn: về trang cuối

        // Dải tóm tắt tính trên mọi khách: tổng các hạng = tổng khách
        Assert.Equal(t1.TongKhach, t1.KhachTheoHang.Values.Sum());
        Assert.True(t1.TongDiemLuuHanh >= 0);
    }

    // Razor coi "chữ@Tên" là địa chỉ email nên in nguyên mã thay vì chạy: quét HTML các trang chính tìm mã Razor lọt ra
    private static readonly System.Text.RegularExpressions.Regex MaRazorLot = new(@"@[A-Za-z_]\w*\(|@(Model|Context|Html|Url|Seo|ViewData|if|foreach)\b");

    [Fact]
    public async Task TrangChinh_KhongInNguyenMaRazor_MuiTenSapXepHienDung()
    {
        var khach = await app.TaoKhach("ad-razor@pawcare.test");
        var admin = await TaoAdmin("ad-razor-admin@pawcare.test");
        var cacTrang = new List<(HttpClient c, string url)>
        {
            (app.Client(), "/"), (app.Client(), "/Products"), (app.Client(), "/Cart"), (app.Client(), "/FAQ"),
            (Khach(khach), "/ThanhVien"), (Khach(khach), "/Cart"), (Khach(khach), "/Checkout"), (Khach(khach), "/Orders"),
            (QuanTri(admin), "/Admin"), (QuanTri(admin), "/Admin/Orders"), (QuanTri(admin), "/Admin/Orders/Schedule"), (QuanTri(admin), "/Admin/Diem"),
            (QuanTri(admin), "/Admin/Diem?sort=hang&dir=desc"), (QuanTri(admin), "/Admin/Products"), (QuanTri(admin), "/Admin/Vouchers"),
        };
        foreach (var (c, url) in cacTrang)
        {
            var r = await c.GetAsync(url);
            if (r.StatusCode != HttpStatusCode.OK) continue;                                                 // /Checkout giỏ rỗng chuyển hướng: không có HTML để quét
            var html = WebUtility.HtmlDecode(await r.Content.ReadAsStringAsync());
            Assert.DoesNotContain("@Mui(", html);
            var lot = MaRazorLot.Match(html);
            Assert.False(lot.Success, $"{url} in nguyên mã Razor: {lot.Value}");
        }

        // Mũi tên chỉ hiện ở cột đang sắp xếp, đúng chiều
        var giam = await QuanTri(admin).Html("/Admin/Diem?sort=hang&dir=desc");
        Assert.Contains("Hạng ↓</a>", giam);
        Assert.DoesNotContain("Dùng được ↓", giam);
        var tang = await QuanTri(admin).Html("/Admin/Diem?sort=chitieu&dir=asc");
        Assert.Contains("Chi tiêu 12 tháng ↑</a>", tang);
        Assert.DoesNotContain("Hạng ↑", tang);
    }

    [Fact]
    public async Task TrangAdmin_ChiAdminVaoDuoc_ChiTietCoChuThich()
    {
        var khach = await app.TaoKhach("ad-quyen@pawcare.test");
        var admin = await TaoAdmin("ad-quyen-admin@pawcare.test");

        foreach (var url in new[] { "/Admin", "/Admin/Diem", "/Admin/Orders", "/Admin/Products", "/Admin/Groomers", "/Admin/Banners", "/Admin/Vouchers", "/Admin/GroomingReports" })
        {
            Assert.Equal(HttpStatusCode.Redirect, (await app.Client().GetAsync(url)).StatusCode);             // chưa đăng nhập: về trang Đăng nhập
            Assert.Equal(HttpStatusCode.Forbidden, (await Khach(khach).GetAsync(url)).StatusCode);            // khách thường: 403
            var r = await QuanTri(admin).GetAsync(url);
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{url} → {(int)r.StatusCode}");                   // Admin vào được
        }

        var html = await QuanTri(admin).Html("/Admin/Diem?q=ad-quyen");
        Assert.Contains("Tìm theo email, tên hoặc số điện thoại", html);
        Assert.Contains("đổi được ngay", html);
        Assert.Contains("chờ 7 ngày sau đơn", html);
        Assert.Contains("ngày điểm dùng được", html);
        Assert.Contains("đã dùng, đơn bị hoàn", html);
        // Chú thích cũ dài, bị bẻ dòng giữa cụm: không còn
        Assert.DoesNotContain("sau khi đơn hoàn tất", html);
        Assert.DoesNotContain("ngày điểm chờ dùng được", html);
        Assert.DoesNotContain("đã dùng nhưng đơn bị hoàn", html);
        // Chú thích tối đa 20 ký tự: vừa cột min-width 156px ở cỡ chữ 11,5px, không cần bẻ dòng
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(html, "dtm-chu-thich\">([^<]*)<"))
            Assert.True(m.Groups[1].Value.Length <= 22, m.Groups[1].Value);
        Assert.Contains("Chờ đến", html);
        Assert.Contains("Chi tiêu 12 tháng", html);
        Assert.DoesNotContain("xem khách có điểm gần đây", html);
        Assert.Contains("Tổng số khách", html);
        Assert.Contains("Điểm đang lưu hành", html);

        Assert.Contains("Điểm cộng được dùng sau 7 ngày kể từ khi đơn hoàn tất", await QuanTri(admin).Html($"/Admin/Diem/Khach/{khach}"));
    }

    private HttpClient Khach(string id) => app.Client(id);
    private HttpClient QuanTri(string id)
    {
        var c = app.Client(id);
        c.DefaultRequestHeaders.Add("X-Test-Role", SeedData.AdminRole);
        return c;
    }
}
