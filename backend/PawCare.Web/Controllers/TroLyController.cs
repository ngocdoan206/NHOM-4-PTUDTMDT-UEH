using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// Trợ lý PawCare (B7): API JSON cho khung trợ lý. Chỉ đọc dữ liệu và gọi lại service sẵn có;
// giá, giờ trống, đơn hàng đều do PricingService, BookingService, OrderService trả về.
// Khách chưa đăng nhập dùng được; dữ liệu cá nhân chỉ lấy theo tài khoản đang đăng nhập, không nhận mã người dùng từ trình duyệt.
[Route("TroLy"), ValidateAntiForgeryToken, TroLyGioiHan]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class TroLyController(
    ApplicationDbContext db,
    IPricingService pricing,
    IBookingService booking,
    IPetService petService,
    OrderService orders,
    UserManager<ApplicationUser> userManager) : Controller
{
    private record BeHoi(int Id, string Ten, PetSpecies Species, decimal WeightKg, CoatLength Coat);

    // Danh sách bé (nếu đã đăng nhập) và dịch vụ để dựng ô chọn
    [HttpPost("KhoiDong")]
    public async Task<IActionResult> KhoiDong()
    {
        var pets = await petService.GetUserPetsAsync(userManager.GetUserId(User));
        var services = await pricing.GetActiveServicesForQuoteAsync();
        return Json(new
        {
            ok = true,
            pets = pets.Select(p => new { id = p.Id, ten = p.Name, species = p.Species.ToString(), moTa = MoTa(p.Species, p.WeightKg, p.Coat) }),
            services = services.Select(s => new { id = s.Id, ten = s.Name })
        });
    }

    [HttpPost("BaoGia")]
    public async Task<IActionResult> BaoGia(int serviceId, int? petId, PetSpecies? species, decimal? weight, CoatLength? coat)
    {
        var (be, loi) = await DocBeAsync(petId, species, weight, coat);
        if (loi != null) return Loi(loi);

        var q = await pricing.CalculateServiceQuoteAsync(serviceId, be.Species, be.WeightKg, be.Coat);
        if (!q.Success) return Loi(q.ErrorMessage);

        return Json(new
        {
            ok = true,
            dichVu = q.ServiceName,
            be = TenVaMoTa(be),
            giaGoc = q.OriginalPrice,
            giaApDung = q.AppliedServicePrice,
            khuyenMai = q.IsOnSale,
            phuThu = q.WeightCoatSurcharge,
            phuThuMeo = q.CatSurcharge,
            tamTinh = q.TotalPrice,
            // Cùng bộ tham số với nút "Đặt lịch với giá này" ở trang Báo giá
            url = UrlDatLich(serviceId, be, null)
        });
    }

    // 3 mốc gần nhất cho 1 bé, 1 dịch vụ, xếp Nối tiếp, groomer bất kỳ
    [HttpPost("GioTrong")]
    public async Task<IActionResult> GioTrong(int serviceId, int? petId, PetSpecies? species, decimal? weight, CoatLength? coat)
    {
        var (be, loi) = await DocBeAsync(petId, species, weight, coat);
        if (loi != null) return Loi(loi);

        var q = await pricing.CalculateServiceQuoteAsync(serviceId, be.Species, be.WeightKg, be.Coat);
        if (!q.Success) return Loi(q.ErrorMessage);

        var req = new YeuCauDatLich
        {
            CachXep = CachXep.NoiTiep,
            Pets = { new BeDatLich { PetId = be.Id, PetName = be.Ten ?? "Bé", PetSpecies = be.Species, WeightKg = be.WeightKg, Coat = be.Coat, ServiceIds = { serviceId } } }
        };
        loi = await booking.ChuanBiAsync(req);
        if (loi != null) return Loi(loi);

        // Khách chưa đăng nhập dùng chuỗi rỗng: null sẽ khớp nhầm các đơn tạo tại quầy (UserId để trống)
        var userId = userManager.GetUserId(User) ?? "";
        var now = BookingRules.Now();
        if (userId != "")
        {
            loi = await booking.KiemTraTaiKhoanAsync(userId, Array.Empty<int>(), null, now);
            if (loi != null) return Loi(loi);
        }

        var moc = await booking.GoiYAsync(req, now, now, userId);
        string[] thu = { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };
        return Json(new
        {
            ok = true,
            dichVu = q.ServiceName,
            be = TenVaMoTa(be),
            coHoSo = be.Id > 0,
            dangNhap = userId != "",
            moc = moc.Select(m => new
            {
                nhan = $"{thu[(int)m.Start.DayOfWeek]} {m.Start:dd/MM} · {m.Start:HH:mm}",
                url = UrlDatLich(serviceId, be, m.Start)
            })
        });
    }

    // 3 đơn gần nhất của chính người đang đăng nhập
    [HttpPost("DonCuaToi")]
    public async Task<IActionResult> DonCuaToi()
    {
        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Json(new { ok = true, dangNhap = false, url = Url.Action("Login", "Account", new { ReturnUrl = Url.Content("~/Orders") }) });

        var ds = await orders.ListAsync(userId, null);
        return Json(new
        {
            ok = true,
            dangNhap = true,
            don = ds.Rows.Take(3).Select(o => new
            {
                ma = o.Code,
                ngay = o.CreatedAt.ToString("dd/MM/yyyy"),
                trangThai = OrderText.Status(o.Status),
                tong = o.Total,
                url = Url.Action("Details", "Orders", new { code = o.Code })
            })
        });
    }

    // Câu khách tự gõ
    [HttpPost("Hoi")]
    public async Task<IActionResult> Hoi(string cau)
    {
        if (string.IsNullOrWhiteSpace(cau) || cau.Length > 200) return Loi("Bạn nhập câu hỏi ngắn hơn 200 ký tự nhé.");

        var dichVu = await db.Products.AsNoTracking().Where(p => p.Type == ItemType.DichVu && p.IsActive).ToListAsync();
        var y = TroLyHieuCau.Doc(cau, dichVu);
        return Json(new
        {
            ok = true,
            loai = y.Loai,
            species = y.Species?.ToString(),
            serviceId = y.ServiceId,
            weight = y.WeightKg,
            coat = y.Coat?.ToString(),
            cauHoi = y.CauHoi
        });
    }

    // Lấy thông tin bé: từ hồ sơ của chính khách (chống IDOR) hoặc từ 3 thông số khách nhập
    private async Task<(BeHoi Be, string Loi)> DocBeAsync(int? petId, PetSpecies? species, decimal? weight, CoatLength? coat)
    {
        if (petId != null)
        {
            var pet = await petService.GetActiveOwnedPetAsync(petId.Value, userManager.GetUserId(User));
            return pet == null
                ? (null, "Không tìm thấy hồ sơ bé thuộc tài khoản của bạn.")
                : (new BeHoi(pet.Id, pet.Name, pet.Species, pet.WeightKg, pet.Coat), null);
        }
        if (species == null || !Enum.IsDefined(species.Value)) return (null, "Vui lòng chọn loài.");
        if (weight is not (>= 1m and <= 70m)) return (null, "Cân nặng phải từ 1 kg đến 70 kg.");
        if (coat == null || !Enum.IsDefined(coat.Value)) return (null, "Vui lòng chọn độ dài lông.");
        return (new BeHoi(0, null, species.Value, weight.Value, coat.Value), null);
    }

    private string UrlDatLich(int serviceId, BeHoi be, DateTime? gio)
    {
        var kg = be.WeightKg.ToString("0.##", CultureInfo.InvariantCulture);
        string q;
        if (gio != null && be.Id > 0) // Mở thẳng bước chọn giờ, đã chọn sẵn bé và dịch vụ
            q = $"chon={be.Id}-{serviceId}-0&cach={(int)CachXep.NoiTiep}&groomerId=0";
        else
            q = $"serviceId={serviceId}&species={be.Species}&weightKg={kg}&coat={be.Coat}" + (be.Id > 0 ? $"&petId={be.Id}" : "");
        if (gio != null) q += $"&ngay={gio:yyyy-MM-dd}&gio={gio.Value.ToString("HH:mm", CultureInfo.InvariantCulture)}";
        return Url.Content("~/Booking?" + q);
    }

    private static string MoTa(PetSpecies s, decimal kg, CoatLength c) =>
        $"{(s == PetSpecies.Meo ? "mèo" : "chó")} {kg:0.##} kg, lông {(c == CoatLength.Dai ? "dài" : "ngắn")}";

    private static string TenVaMoTa(BeHoi be) =>
        be.Ten == null ? MoTa(be.Species, be.WeightKg, be.Coat) : $"{be.Ten} ({MoTa(be.Species, be.WeightKg, be.Coat)})";

    private JsonResult Loi(string message) => Json(new { ok = false, message });
}
