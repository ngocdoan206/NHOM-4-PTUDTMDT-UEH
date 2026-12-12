using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Controllers;

// F08: chọn dịch vụ, groomer, ngày, giờ trống và giữ chỗ 10 phút.
// Luồng đầy đủ: Booking (F08) -> Đặt hàng (F10) -> thanh toán (F11). Trong lúc F10 chưa có,
// action Hold bên dưới tạo luôn đơn "Chờ thanh toán" để giữ chỗ; F10 sau này gọi IBookingService.HoldAsync y như vậy.
public class BookingController(ApplicationDbContext db, IBookingService booking, VoucherService vouchers,
                               IPricingService pricing) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // Bước 1 (chưa chọn dịch vụ) và bước 2 (đã chọn: chọn groomer, ngày, giờ).
    // Nhận thêm thông tin bé từ nút "Đặt lịch với dịch vụ này" ở trang Báo giá (tùy chọn):
    // petId chỉ dùng khi bé thuộc tài khoản đang đăng nhập và đang hoạt động; không thì dùng species/weightKg/coat nếu có.
    public async Task<IActionResult> Index(List<int> serviceIds, int? petId = null, PetSpecies? species = null,
                                           decimal? weightKg = null, CoatLength? coat = null)
    {
        var vm = await BuildPageAsync(serviceIds);

        if (petId != null && vm.Pets.Any(p => p.Id == petId))
            vm.Form.PetId = petId;
        else if (species != null && Enum.IsDefined(species.Value))
        {
            vm.Form.PetSpecies = species;
            if (weightKg is >= 1m and <= 70m) vm.Form.WeightKg = weightKg;
            if (coat != null && Enum.IsDefined(coat.Value)) vm.Form.Coat = coat;
        }

        await TinhGiaTrangAsync(vm);
        return View(vm);
    }

    // Giá dự kiến theo bé đang chọn trên trang Đặt lịch (JSON). Máy chủ tự tính, trang chỉ gửi lựa chọn.
    [HttpGet]
    public async Task<IActionResult> Gia(List<int> serviceIds, int? petId, PetSpecies? species, decimal? weightKg, CoatLength? coat)
    {
        Response.Headers.CacheControl = "no-store";
        var now = BookingRules.Now();
        var services = await LayDichVuDaChonAsync(serviceIds);
        if (services == null) return BadRequest(new { ok = false, message = "Dịch vụ đã chọn không hợp lệ." });

        if (petId != null)
        {
            var pet = UserId == null ? null
                : await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == UserId && p.IsActive);
            if (pet == null) return BadRequest(new { ok = false, message = "Không tìm thấy hồ sơ bé đã chọn." });
            (species, weightKg, coat) = (pet.Species, pet.WeightKg, pet.Coat);
        }
        if (species == null || weightKg == null || coat == null)
            return BadRequest(new { ok = false, message = "Nhập loài, cân nặng và độ dài lông để xem giá theo bé." });

        var (lines, error) = await TinhGiaAsync(services, species.Value, weightKg.Value, coat.Value, now);
        if (error != null) return BadRequest(new { ok = false, message = error });

        return Json(new
        {
            ok = true,
            total = lines.Sum(l => l.TotalPrice),
            lines = lines.Select(l => new
            {
                name = l.ServiceName,
                basePrice = l.AppliedServicePrice,
                weightCoat = l.WeightCoatSurcharge,
                cat = l.CatSurcharge,
                total = l.TotalPrice
            })
        });
    }

    // Trả về các giờ trống của một ngày (JSON) để trang tải lại không cần tải cả trang
    [HttpGet]
    public async Task<IActionResult> Slots(List<int> serviceIds, int groomerId, string date)
    {
        var now = BookingRules.Now();
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            || day < DateOnly.FromDateTime(now) || day > DateOnly.FromDateTime(now).AddDays(BookingRules.MaxAdvanceDays))
            return BadRequest(new { message = "Ngày không hợp lệ." });

        serviceIds = serviceIds.Distinct().ToList();
        var total = await booking.GetTotalMinutesAsync(serviceIds);
        if (total == null) return BadRequest(new { message = "Dịch vụ không hợp lệ." });

        var slots = await booking.GetAvailableSlotsAsync(serviceIds, groomerId, day, now);
        Response.Headers.CacheControl = "no-store";              // Giờ trống đổi liên tục, không để trình duyệt giữ bản cũ
        return Json(new
        {
            date = day.ToString("yyyy-MM-dd"),
            totalMinutes = total.Value,
            slots = slots.Select(s => new
            {
                start = s.Start.ToString("yyyy-MM-ddTHH:mm"),
                label = s.Start.ToString("HH:mm") + " – " + s.End.ToString("HH:mm"),
                groomerCount = s.GroomerIds.Count
            })
        });
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hold(HoldForm form)
    {
        var now = BookingRules.Now();
        var serviceIds = form.ServiceIds.Distinct().ToList();
        var vm = await BuildPageAsync(serviceIds);
        vm.Form = form;
        vm.GroomerId = form.GroomerId;
        await TinhGiaTrangAsync(vm);   // Hiện lại giá theo bé nếu phải trả trang về vì lỗi

        if (!DateTime.TryParseExact(form.StartAt, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var startAt))
        {
            vm.Error = "Bạn chưa chọn giờ.";
            return View("Index", vm);
        }
        vm.SelectedDate = DateOnly.FromDateTime(startAt);

        if (vm.Selected.Count == 0 || vm.Selected.Count != serviceIds.Count)
        {
            vm.Error = "Dịch vụ đã chọn không hợp lệ.";
            return View("Index", vm);
        }

        // Thông tin bé: lấy từ hồ sơ của chính khách (chống IDOR) hoặc nhập tay
        string petName; PetSpecies species; decimal weight; CoatLength coat; int? petId = null;
        if (form.PetId != null)
        {
            var pet = await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == form.PetId && p.OwnerId == UserId && p.IsActive);
            if (pet == null)
            {
                vm.Error = "Không tìm thấy hồ sơ bé đã chọn.";
                return View("Index", vm);
            }
            (petId, petName, species, weight, coat) = (pet.Id, pet.Name, pet.Species, pet.WeightKg, pet.Coat);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(form.PetName) || form.PetSpecies == null || form.WeightKg == null
                || form.WeightKg < 1m || form.WeightKg > 70 || form.Coat == null)
            {
                vm.Error = "Vui lòng nhập tên bé, loài, cân nặng (1–70 kg) và độ dài lông.";
                return View("Index", vm);
            }
            (petName, species, weight, coat) = (form.PetName.Trim(), form.PetSpecies.Value, form.WeightKg.Value, form.Coat.Value);
        }

        // Giá từng dịch vụ = giá dịch vụ + phụ thu cân nặng/lông + phụ thu mèo, tính bằng đúng hàm của trang Báo giá (F07)
        var (gia, loiGia) = await TinhGiaAsync(vm.Selected, species, weight, coat, now);
        if (loiGia != null)
        {
            vm.Error = loiGia;
            return View("Index", vm);
        }
        var lines = vm.Selected.Select((s, i) => new HoldLine(s.Id, gia[i].TotalPrice, petId, petName, species, weight, coat)).ToList();
        var subtotal = lines.Sum(l => l.Price);

        var order = new Order
        {
            Code = await NewOrderCodeAsync(now),
            UserId = UserId,
            Status = OrderStatus.ChoThanhToan,
            PaymentMethod = PaymentMethod.VNPay,
            Subtotal = subtotal,
            Total = subtotal,
            CreatedAt = now
        };

        var result = await booking.HoldAsync(new HoldRequest { Order = order, GroomerId = form.GroomerId, StartAt = startAt, Lines = lines }, now);
        if (!result.Success)
        {
            vm.Error = result.Message;
            vm.Suggestions = result.Suggestions;
            return View("Index", vm);
        }
        return RedirectToAction(nameof(Held), new { id = order.Id });
    }

    // Trang xác nhận đang giữ chỗ, có đồng hồ đếm ngược 10 phút
    [Authorize]
    public async Task<IActionResult> Held(int id)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order == null) return NotFound();
        ViewBag.SecondsLeft = SecondsLeft(order);

        // Chi tiết giá từng dòng. Bảng Appointment chỉ lưu thành tiền (Price), nên tính lại các khoản theo thông tin bé
        // đã lưu và bảng giá tại lúc tạo đơn. Chỉ hiện chi tiết khi tổng tính lại khớp Price đã lưu (đơn cũ không bị sửa giá).
        var chiTiet = new Dictionary<int, QuoteBreakdownResult>();
        foreach (var a in order.Appointments)
        {
            var q = await pricing.CalculateServiceQuoteAsync(a.ServiceId, a.PetSpecies, a.WeightKg, a.Coat, order.CreatedAt);
            if (q.Success && q.TotalPrice == a.Price) chiTiet[a.Id] = q;
        }
        ViewBag.ChiTietGia = chiTiet;
        return View(order);
    }

    // Khách bỏ giữ chỗ: mở lại khung giờ ngay
    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelHold(int id)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order == null) return NotFound();
        if (order.Status == OrderStatus.ChoThanhToan)
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            order.Status = OrderStatus.DaHuy;
            order.UpdatedAt = BookingRules.Now();
            foreach (var a in order.Appointments) a.Status = OrderStatus.DaHuy;
            await db.SaveChangesAsync();
            if (order.VoucherId != null) await vouchers.ReturnUseAsync(order.VoucherId.Value); // Trả lượt mã đã áp (F16)
            await tx.CommitAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // F16: áp mã giảm giá ở bước Xác nhận khi đơn còn đang giữ chỗ. Máy chủ kiểm tra, giữ lượt và tính lại tổng.
    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApDungMa(int id, string voucherCode)
    {
        var r = await vouchers.ApplyToOrderAsync(id, UserId, voucherCode, BookingRules.Now());
        TempData[r.Ok ? "MaOk" : "MaLoi"] = r.Message;
        return RedirectToAction(nameof(Held), new { id });
    }

    // F10 (phần lịch hẹn): khách tick điều kiện tiếp nhận rồi chọn cách thanh toán
    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChonThanhToan(int id, string cach, bool dongY)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order == null) return NotFound();

        if (order.Status != OrderStatus.ChoThanhToan || SecondsLeft(order) <= 0)
        {
            TempData["Loi"] = "Lịch giữ chỗ đã hết hạn hoặc đã được xử lý.";
            return RedirectToAction(nameof(Held), new { id });
        }
        if (!dongY)
        {
            TempData["Loi"] = "Bạn cần xác nhận điều kiện tiếp nhận trước khi đặt lịch.";
            return RedirectToAction(nameof(Held), new { id });
        }

        if (cach == "TraTaiTiem")
        {
            // Trả tại tiệm: đơn "Đã xác nhận" ngay, bỏ giữ chỗ (tiêu chí F10)
            order.PaymentMethod = PaymentMethod.TraTaiTiem;
            order.Status = OrderStatus.DaXacNhan;
            order.HoldExpiresAt = null;
            order.UpdatedAt = BookingRules.Now();
            foreach (var a in order.Appointments) a.Status = OrderStatus.DaXacNhan;
            await db.SaveChangesAsync();
            return RedirectToAction(nameof(Held), new { id });
        }

        // VNPay: chuyển sang F11, F11 tự kiểm tra chủ đơn và hạn giữ chỗ
        return RedirectToAction("TaoThanhToan", "ThanhToan", new { orderId = id });
    }

    // ---------------------------------------------------------------- hàm hỗ trợ

    private async Task<BookingPageViewModel> BuildPageAsync(List<int> serviceIds)
    {
        var now = BookingRules.Now();
        serviceIds = serviceIds?.Distinct().ToList() ?? new List<int>();

        var vm = new BookingPageViewModel
        {
            MinDate = DateOnly.FromDateTime(now),
            MaxDate = DateOnly.FromDateTime(now).AddDays(BookingRules.MaxAdvanceDays),
            AllServices = await db.Products
                .Where(p => p.Type == ItemType.DichVu && p.IsActive)
                .OrderBy(p => p.Category.SortOrder).ThenBy(p => p.Id)
                .AsNoTracking().ToListAsync()
        };
        vm.Form.ServiceIds = serviceIds;

        // Chỉ nhận các mã là dịch vụ đang bán, giữ đúng thứ tự khách chọn
        vm.Selected = serviceIds
            .Select(id => vm.AllServices.FirstOrDefault(s => s.Id == id))
            .Where(s => s != null).ToList();
        if (vm.Selected.Count != serviceIds.Count) vm.Selected.Clear();

        if (vm.Selected.Count > 0)
        {
            var ids = vm.Selected.Select(s => s.Id).ToList();
            vm.Groomers = await booking.GetEligibleGroomersAsync(ids);
            vm.TotalMinutes = await booking.GetTotalMinutesAsync(ids) ?? 0;
            vm.EstimatedPrice = vm.Selected.Sum(s => s.CurrentPrice(now));
        }
        if (User.Identity?.IsAuthenticated == true)
            vm.Pets = await db.Pets.Where(p => p.OwnerId == UserId && p.IsActive).OrderBy(p => p.Name).AsNoTracking().ToListAsync();
        return vm;
    }

    // Tính giá từng dịch vụ cho một bé bằng PricingService (cùng hàm với trang Báo giá). Lỗi đầu tiên (nếu có) trả về dạng chữ.
    private async Task<(List<QuoteBreakdownResult> Lines, string Error)> TinhGiaAsync(
        IEnumerable<Product> services, PetSpecies species, decimal weightKg, CoatLength coat, DateTime now)
    {
        var lines = new List<QuoteBreakdownResult>();
        foreach (var s in services)
        {
            var q = await pricing.CalculateServiceQuoteAsync(s.Id, species, weightKg, coat, now);
            if (!q.Success) return (null, q.ErrorMessage);
            lines.Add(q);
        }
        return (lines, null);
    }

    // Giá dự kiến trên trang Đặt lịch: nếu đã biết bé (hồ sơ hoặc đủ loài, cân nặng, lông) thì tính theo bé
    private async Task TinhGiaTrangAsync(BookingPageViewModel vm)
    {
        if (vm.Selected.Count == 0) return;

        PetSpecies? species = vm.Form.PetSpecies; decimal? weight = vm.Form.WeightKg; CoatLength? coat = vm.Form.Coat;
        if (vm.Form.PetId != null)
        {
            var pet = vm.Pets.FirstOrDefault(p => p.Id == vm.Form.PetId);
            if (pet == null) return;
            (species, weight, coat) = (pet.Species, pet.WeightKg, pet.Coat);
        }
        if (species == null || weight == null || coat == null) return;

        var (lines, error) = await TinhGiaAsync(vm.Selected, species.Value, weight.Value, coat.Value, BookingRules.Now());
        if (error != null) { vm.PriceError = error; return; }
        vm.PriceLines = lines;
        vm.EstimatedPrice = lines.Sum(l => l.TotalPrice);
    }

    // Lấy các dịch vụ đang bán theo đúng thứ tự khách chọn; null nếu có mã không hợp lệ
    private async Task<List<Product>> LayDichVuDaChonAsync(List<int> serviceIds)
    {
        serviceIds = serviceIds?.Distinct().ToList() ?? new List<int>();
        if (serviceIds.Count == 0) return null;
        var found = await db.Products.AsNoTracking()
            .Where(p => serviceIds.Contains(p.Id) && p.Type == ItemType.DichVu && p.IsActive).ToListAsync();
        if (found.Count != serviceIds.Count) return null;
        return serviceIds.Select(id => found.First(p => p.Id == id)).ToList();
    }

    private Task<Order> LoadOwnOrderAsync(int id) =>
        db.Orders
            .Include(o => o.Appointments).ThenInclude(a => a.Service)
            .Include(o => o.Appointments).ThenInclude(a => a.Groomer)
            .Include(o => o.Voucher)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);

    private static int SecondsLeft(Order order) =>
        order.Status == OrderStatus.ChoThanhToan && order.HoldExpiresAt != null
            ? Math.Max(0, (int)(order.HoldExpiresAt.Value - BookingRules.Now()).TotalSeconds)
            : 0;

    // Mã đơn dạng PC + yyMMdd + 6 số ngẫu nhiên, kiểm tra không trùng (cùng cách với F10 – CheckoutService)
    private async Task<string> NewOrderCodeAsync(DateTime now)
    {
        while (true)
        {
            var code = "PC" + now.ToString("yyMMdd")
                       + System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
            if (!await db.Orders.AnyAsync(o => o.Code == code)) return code;
        }
    }
}
