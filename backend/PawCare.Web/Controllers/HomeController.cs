using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

public class HomeController(ICatalogService catalog) : Controller
{
    // Trang chủ (F19): banner, flash sale, dịch vụ hot, sản phẩm bán chạy, báo giá nhanh, feedback
    public async Task<IActionResult> Index([FromServices] ApplicationDbContext db, CancellationToken cancellationToken)
    {
        // Dải chào cá nhân hóa: chỉ cho khách đã đăng nhập
        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.LoiChao = await LoiChaoChamSoc.TaiAsync(db, userId, BookingRules.Now(), cancellationToken);
            ViewBag.ThanhVien = await ThanhVienTrangChu.TaiAsync(db, userId, BookingRules.Now());
        }
        return View(await catalog.GetHomeAsync(cancellationToken));
    }

    // Trang Giới thiệu: chỉ đọc danh sách groomer đang nhận lịch để hiện thẻ ảnh
    public async Task<IActionResult> About([FromServices] ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var groomers = await db.Groomers.AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.Id)
            .ToListAsync(cancellationToken);
        return View(groomers);
    }

    // Câu hỏi thường gặp: bảng phụ thu và phí giao hàng đọc từ CSDL
    [HttpGet("/FAQ")]
    public async Task<IActionResult> Faq([FromServices] ApplicationDbContext db, CancellationToken cancellationToken)
    {
        return View(await DocBangGiaAsync(db, cancellationToken));
    }

    // Trang chính sách /ChinhSach/<slug>; không ghi slug thì mở chính sách đầu tiên, slug lạ thì 404
    [HttpGet("/ChinhSach/{slug?}")]
    public async Task<IActionResult> ChinhSach(string slug,
        [FromServices] ApplicationDbContext db, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(slug)) return Redirect("~/ChinhSach/" + TrangChinhSach.DanhSach[0].Slug);

        var trang = TrangChinhSach.Tim(slug);
        if (trang == null) return NotFound();

        var bangGia = await DocBangGiaAsync(db, cancellationToken);
        return View(new ChinhSachViewModel(trang, bangGia));
    }

    private static async Task<BangGiaViewModel> DocBangGiaAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var phuThu = await db.SurchargeRules.AsNoTracking().ToListAsync(cancellationToken);
        var khuVuc = await db.ShippingZones.AsNoTracking().OrderBy(z => z.Fee).ToListAsync(cancellationToken);
        return new BangGiaViewModel(phuThu, khuVuc);
    }

    // Trang 404 (được UseStatusCodePagesWithReExecute gọi lại); mã lỗi khác giữ nguyên, không có nội dung
    [Route("/loi/{ma:int}")]
    [IgnoreAntiforgeryToken]
    [ApiExplorerSettings(IgnoreApi = true)]
    public IActionResult TrangLoi(int ma) => ma == 404 ? View("KhongTimThay") : StatusCode(ma);

    // Địa chỉ cũ: chuyển hẳn (301) sang trang chính sách Bảo mật thông tin
    public IActionResult Privacy() => RedirectPermanent("~/ChinhSach/bao-mat");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
