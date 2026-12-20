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

// F08 + Bước 2: đặt lịch cho 1–3 bé trong một lần hẹn, chọn cách xếp (Cùng lúc / Nối tiếp), groomer, ngày, giờ
// rồi giữ chỗ 10 phút. Trang Held là bước xác nhận và chọn cách thanh toán (F10, F11).
// Mọi con số (giá, thời lượng, groomer được giao) do máy chủ tính; trang chỉ gửi lựa chọn.
[Authorize]
public class BookingController(ApplicationDbContext db, IBookingService booking, VoucherService vouchers,
                               IPricingService pricing) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // Trang đặt lịch. Các tham số điền sẵn (tùy chọn):
    //  - serviceId / serviceIds, petId, species, weightKg, coat: từ nút "Đặt lịch với giá này" ở trang Báo giá
    //  - chon, cach, groomerId, ngay: từ nút "Đổi giờ" ở trang Held (mở thẳng màn 2)
    //  - datTiep: mã đơn vừa đặt, chọn sẵn các bé còn lại cho cùng ngày
    public async Task<IActionResult> Index(int? serviceId, List<int> serviceIds, int? petId = null, PetSpecies? species = null,
                                           decimal? weightKg = null, CoatLength? coat = null, List<string> chon = null,
                                           CachXep? cach = null, int groomerId = 0, string ngay = null, int? datTiep = null,
                                           string gio = null, string breed = null, string group = null)
    {
        var now = BookingRules.Now();
        var vm = await BuildPageAsync(now);
        var p = vm.Prefill;
        var dichVu = (serviceIds ?? new List<int>()).Concat(serviceId != null ? new[] { serviceId.Value } : Array.Empty<int>())
            .Distinct().Where(id => vm.Services.Any(s => s.Id == id)).Take(BookingRules.MaxServicesPerPet).ToList();

        if (DocNgay(ngay) is { } d && d >= vm.MinDate && d <= vm.MaxDate) p.Ngay = d.ToString("yyyy-MM-dd");
        // Có gửi ngày nhưng không đặt được (quá khứ, quá hạn, không tồn tại): không chọn sẵn, báo một dòng
        else if (!string.IsNullOrWhiteSpace(ngay)) p.ThongBaoNgay = "Ngày bạn chọn không đặt được. Vui lòng chọn ngày khác.";
        // Trợ lý gửi kèm giờ để chọn sẵn mốc; trang vẫn kiểm tra mốc đó còn trống không
        if (p.Ngay != null && TimeOnly.TryParseExact(gio, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            p.Gio = t.ToString("HH:mm", CultureInfo.InvariantCulture);

        var daChon = DocChon(chon);
        if (daChon != null && daChon.Count > 0)
        {
            // Đổi giờ: giữ đúng các bé, dịch vụ, cách xếp, groomer đã chọn
            p.Chon = daChon.Where(c => vm.Pets.Any(x => x.Id == c.PetId)).Take(BookingRules.MaxPetsPerOrder).ToList();
            p.CachXep = (int)(cach ?? CachXep.NoiTiep);
            p.GroomerId = groomerId;
            p.ManHai = p.Chon.Count > 0;
        }
        else if (datTiep != null)
        {
            // Đặt tiếp: các bé trong hồ sơ chưa có trong đơn vừa đặt và chưa có lịch ngày đó (tối đa 3), giữ ngày
            var order = await db.Orders.AsNoTracking().Include(o => o.Appointments)
                .FirstOrDefaultAsync(o => o.Id == datTiep && o.UserId == UserId);
            var first = order?.Appointments.OrderBy(a => a.StartAt).FirstOrDefault();
            if (first != null)
            {
                var day = DateOnly.FromDateTime(first.StartAt);
                var coLich = await PetCoLichAsync(day, now);
                p.Chon = vm.Pets.Where(x => !coLich.Contains(x.Id))
                    .Take(BookingRules.MaxPetsPerOrder)
                    .Select(x => new BeChon { PetId = x.Id }).ToList();
                if (day >= vm.MinDate) p.Ngay = day.ToString("yyyy-MM-dd");
            }
        }
        else if (petId != null && vm.Pets.Any(x => x.Id == petId))
        {
            p.Chon.Add(new BeChon { PetId = petId.Value, ServiceIds = dichVu });
        }
        else if (species != null && Enum.IsDefined(species.Value))
        {
            // Từ Báo giá mà chưa chọn hồ sơ bé: mở ô "Thêm nhanh bé" điền sẵn loài, cân nặng, lông
            // Giống và nhóm lông chỉ nhận khi nằm trong danh sách CareBreeds, còn lại bỏ qua
            var breedInfo = CareBreeds.Find(species.Value, breed);
            var laKhac = CareBreeds.IsOtherBreed(breed);
            var breedHopLe = breedInfo?.Name ?? (laKhac ? CareBreeds.OtherBreed : null);
            var groupHopLe = laKhac && CareBreeds.FindGroup(species.Value, group) != null ? group : null;
            p.ThemNhanh = new QuickAddPrefill((int)species.Value,
                weightKg is >= 1m and <= 70m ? weightKg : null,
                coat != null && Enum.IsDefined(coat.Value) ? (int)coat.Value : (int)CoatLength.Ngan,
                breedHopLe, groupHopLe);
            p.DichVuCho = dichVu;
        }
        else p.DichVuCho = dichVu;

        if (TempData["LoiDatLich"] is string loi) vm.Error = loi;
        return View(vm);
    }

    // Giá theo từng bé (JSON) + gợi ý Trọn gói + có thể xếp Cùng lúc hay không. Giá tính bằng PricingService.
    [HttpGet]
    public async Task<IActionResult> Gia(List<string> chon)
    {
        Response.Headers.CacheControl = "no-store";
        var now = BookingRules.Now();
        var (req, error) = await TaoYeuCauAsync(chon, CachXep.NoiTiep, 0, now);
        if (error != null) return BadRequest(new { ok = false, message = error });

        // Trọn gói = dịch vụ có đủ cả 4 phần
        const ThanhPhanDichVu du4 = ThanhPhanDichVu.Tam | ThanhPhanDichVu.CatTia | ThanhPhanDichVu.Tai | ThanhPhanDichVu.Mong;
        var tronGoi = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Type == ItemType.DichVu && x.IsActive && x.ThanhPhan == du4);

        var pets = new List<object>();
        foreach (var be in req.Pets)
        {
            var lines = new List<object>();
            decimal tong = 0;
            for (var i = 0; i < be.ServiceIds.Count; i++)
            {
                var q = await pricing.CalculateServiceQuoteAsync(be.ServiceIds[i], be.PetSpecies, be.WeightKg, be.Coat, now);
                if (!q.Success) return BadRequest(new { ok = false, message = q.ErrorMessage });
                tong += q.TotalPrice;
                lines.Add(new { serviceId = q.ServiceId, name = q.ServiceName, basePrice = q.AppliedServicePrice,
                                weightCoat = q.WeightCoatSurcharge, cat = q.CatSurcharge, total = q.TotalPrice });
            }

            // Gợi ý Trọn gói khi bé chọn từ 2 dịch vụ trở lên mà Trọn gói không đắt hơn
            object goiY = null;
            if (tronGoi != null && be.ServiceIds.Count >= 2 && !be.ServiceIds.Contains(tronGoi.Id))
            {
                var q = await pricing.CalculateServiceQuoteAsync(tronGoi.Id, be.PetSpecies, be.WeightKg, be.Coat, now);
                if (q.Success && q.TotalPrice <= tong)
                    goiY = new { serviceId = tronGoi.Id, name = tronGoi.Name, price = q.TotalPrice, tietKiem = tong - q.TotalPrice };
            }
            pets.Add(new { petId = be.PetId, name = be.PetName, minutes = be.Minutes, total = tong, lines, goiY });
        }

        return Json(new
        {
            ok = true,
            pets,
            total = req.Pets.Sum(x => x.Prices.Sum()),
            totalMinutes = req.TotalMinutes,
            cungLucOk = await booking.CoTheCungLucAsync(req)
        });
    }

    // Giờ trống của một ngày theo cách xếp đang chọn (JSON). Ngày hết chỗ thì kèm 3 mốc gợi ý gần nhất.
    [HttpGet]
    public async Task<IActionResult> Slots(List<string> chon, CachXep cach, int groomerId, string date)
    {
        Response.Headers.CacheControl = "no-store";                // Giờ trống đổi liên tục
        var now = BookingRules.Now();
        var day = DocNgay(date);
        if (day == null || day < DateOnly.FromDateTime(now) || day > DateOnly.FromDateTime(now).AddDays(BookingRules.MaxAdvanceDays))
            return BadRequest(new { ok = false, message = "Ngày không hợp lệ." });

        var (req, error) = await TaoYeuCauAsync(chon, cach, groomerId, now);
        if (error != null) return BadRequest(new { ok = false, message = error });

        var loi = await booking.KiemTraTaiKhoanAsync(UserId, req.Pets.Select(x => x.PetId), day, now);
        var slots = loi == null ? await booking.TimMocTrongAsync(req, day.Value, now, UserId) : new List<MocTrong>();

        string thongBao = loi;
        var chuyenNoiTiep = false;
        var goiY = new List<MocTrong>();
        if (loi == null && slots.Count == 0)
        {
            if (req.CachXep == CachXep.CungLuc)
            {
                // Không tự đổi sang Nối tiếp: báo để khách tự chọn
                thongBao = "Ngày này không đủ groomer làm cùng lúc. Chọn ngày khác hoặc chuyển sang Nối tiếp";
                chuyenNoiTiep = true;
            }
            else thongBao = "Ngày này đã hết chỗ cho lựa chọn của bạn.";
            goiY = await booking.GoiYAsync(req, day.Value.ToDateTime(TimeOnly.MinValue), now, UserId);
        }

        return Json(new
        {
            ok = true,
            date = day.Value.ToString("yyyy-MM-dd"),
            totalMinutes = req.SpanMinutes,
            message = thongBao,
            chuyenNoiTiep,
            gioiHan = loi != null && !loi.Contains("đã có lịch ngày"),
            slots = slots.Select(s => SlotJson(s, req)),
            suggestions = goiY.Select(s => SlotJson(s, req))
        });
    }

    // Số mốc trống của 7 ngày liên tiếp, theo cách xếp đang chọn (dải ngày có "Hết chỗ")
    [HttpGet]
    public async Task<IActionResult> Ngay(List<string> chon, CachXep cach, int groomerId, string from)
    {
        Response.Headers.CacheControl = "no-store";
        var now = BookingRules.Now();
        var today = DateOnly.FromDateTime(now);
        var start = DocNgay(from) ?? today;
        if (start < today) start = today;
        var last = today.AddDays(BookingRules.MaxAdvanceDays);
        var days = Math.Max(0, Math.Min(7, last.DayNumber - start.DayNumber + 1));

        var (req, error) = await TaoYeuCauAsync(chon, cach, groomerId, now);
        if (error != null) return BadRequest(new { ok = false, message = error });

        var counts = await booking.DemMocTrongAsync(req, start, days, now, UserId);
        string[] thu = { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };
        return Json(new
        {
            ok = true,
            min = today.ToString("yyyy-MM-dd"),
            max = last.ToString("yyyy-MM-dd"),
            days = counts.OrderBy(c => c.Key).Select(c => new
            {
                date = c.Key.ToString("yyyy-MM-dd"),
                thu = c.Key == today ? "Hôm nay" : thu[(int)c.Key.DayOfWeek],
                ngay = c.Key.ToString("dd/MM"),
                count = c.Value
            })
        });
    }

    // Ô "Thêm nhanh bé": lưu hồ sơ bé tối thiểu (tên, loài, cân nặng, lông) rồi trang tự chọn bé vừa thêm.
    // Cùng quy tắc với PetsController.Create.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemNhanhBe(QuickPetForm form)
    {
        var name = form.Name?.Trim();
        if (string.IsNullOrEmpty(name)) return BadRequest(new { ok = false, field = "name", message = "Vui lòng nhập tên bé." });
        if (name.Length > 50) return BadRequest(new { ok = false, field = "name", message = "Tên bé tối đa 50 ký tự." });
        if (!Enum.IsDefined(form.Species)) return BadRequest(new { ok = false, field = "species", message = "Vui lòng chọn loài." });
        if (form.WeightKg < 1m || form.WeightKg > 70m)
            return BadRequest(new { ok = false, field = "weight", message = "Cân nặng phải từ 1 kg đến 70 kg." });
        if (!Enum.IsDefined(form.Coat)) return BadRequest(new { ok = false, field = "coat", message = "Vui lòng chọn độ dài lông." });
        // Giống không bắt buộc ở đây, nhưng nếu có thì phải nằm trong danh sách; "Giống khác" cần nhóm lông
        string breed = null;
        if (!string.IsNullOrWhiteSpace(form.Breed))
        {
            if (CareBreeds.IsOtherBreed(form.Breed))
            {
                if (CareBreeds.FindGroup(form.Species, form.Group) == null)
                    return BadRequest(new { ok = false, field = "group", message = "Chọn nhóm lông." });
                breed = CareBreeds.OtherBreed;
            }
            else
            {
                breed = CareBreeds.Find(form.Species, form.Breed)?.Name;
                if (breed == null) return BadRequest(new { ok = false, field = "breed", message = "Chọn giống trong danh sách." });
            }
        }

        var pet = new Pet { OwnerId = UserId, Name = name, Species = form.Species, Breed = breed, WeightKg = form.WeightKg, Coat = form.Coat, IsActive = true };
        // Kiểm tra giới hạn bé và thêm dưới cùng một khóa người dùng (xem PetLimits.TaoCoGioiHanAsync)
        var gioiHan = await PetLimits.TaoCoGioiHanAsync(db, UserId, async () =>
        {
            db.Pets.Add(pet);
            await db.SaveChangesAsync();
        });
        if (gioiHan != null) return BadRequest(new { ok = false, field = "name", message = gioiHan });
        return Json(new { ok = true, pet = new BookingPetItem(pet.Id, pet.Name, pet.Species, pet.WeightKg, pet.Coat) });
    }

    // Giữ chỗ 10 phút cho cả lần hẹn. Gọi bằng fetch thì trả JSON; gửi form thường thì chuyển trang.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hold(HoldForm form)
    {
        var now = BookingRules.Now();
        var laFetch = Request.Headers["X-Requested-With"] == "fetch";

        IActionResult Loi(string message, IEnumerable<object> goiY = null)
        {
            if (laFetch) return BadRequest(new { ok = false, message, suggestions = goiY ?? Array.Empty<object>() });
            TempData["LoiDatLich"] = message;
            return Redirect(UrlDatLich(form.Chon, form.CachXep, form.GroomerId, null));
        }

        if (!DateTime.TryParseExact(form.StartAt, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var startAt))
            return Loi("Bạn chưa chọn giờ.");

        var (req, error) = await TaoYeuCauAsync(form.Chon, form.CachXep, form.GroomerId, now);
        if (error != null) return Loi(error);
        if (req.CachXep == CachXep.CungLuc && !await booking.CoTheCungLucAsync(req))
            return Loi("Không đủ groomer làm cùng lúc cho các bé đã chọn. Vui lòng chuyển sang Nối tiếp.");

        var subtotal = req.Pets.Sum(x => x.Prices.Sum());
        var hanMuc = await booking.LayHanMucAsync(UserId);
        var order = new Order
        {
            DepositAmount = hanMuc.PhaiCoc ? BookingRules.TinhCoc(subtotal) : 0,   // Bước 3: cọc 20% tổng trước giảm giá
            Code = await NewOrderCodeAsync(now),
            UserId = UserId,
            Status = OrderStatus.ChoThanhToan,
            PaymentMethod = PaymentMethod.VNPay,
            Subtotal = subtotal,
            Total = subtotal,
            CreatedAt = now
        };

        var result = await booking.GiuChoAsync(req, order, startAt, now, UserId);
        if (!result.Success) return Loi(result.Message, result.Suggestions.Select(s => SlotJson(s, req)));

        var url = Url.Action(nameof(Held), new { id = order.Id });
        return laFetch ? Json(new { ok = true, redirect = url }) : Redirect(url);
    }

    // Màn 3: đang giữ chỗ, xác nhận và chọn cách thanh toán
    public async Task<IActionResult> Held(int id)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order == null) return NotFound();
        var now = BookingRules.Now();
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

        // "Đặt tiếp cho bé còn lại": bé trong hồ sơ chưa có lịch ngày này; vẫn theo giới hạn số lần hẹn của tài khoản
        var first = order.Appointments.OrderBy(a => a.StartAt).FirstOrDefault();
        var conBe = 0;
        string gioiHan = null;
        if (first != null && order.Status is OrderStatus.ChoThanhToan or OrderStatus.DaXacNhan)
        {
            var coLich = await PetCoLichAsync(DateOnly.FromDateTime(first.StartAt), now);
            conBe = await db.Pets.CountAsync(p => p.OwnerId == UserId && p.IsActive && !coLich.Contains(p.Id));
            if (conBe > 0) gioiHan = await booking.KiemTraTaiKhoanAsync(UserId, Array.Empty<int>(), null, now);
        }
        ViewBag.ConBe = conBe;
        if (order.Status == OrderStatus.ChoThanhToan)
            ViewBag.MaGiamGia = await vouchers.ListForCustomerAsync(UserId, order.Subtotal, now, order.Voucher?.Code, order.Id);
        ViewBag.GioiHan = gioiHan;
        return View(order);
    }

    // Đổi giờ: bỏ giữ chỗ hiện tại rồi mở lại màn 2 với đúng các bé, dịch vụ, cách xếp, groomer đã chọn
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiGio(int id)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order == null) return NotFound();
        if (order.Status != OrderStatus.ChoThanhToan) return RedirectToAction(nameof(Held), new { id });

        var cungLuc = order.CachXep == CachXep.CungLuc;
        var chon = order.Appointments.OrderBy(a => a.StartAt).ThenBy(a => a.Id)
            .GroupBy(a => a.PetId ?? 0)
            .Select(g => $"{g.Key}-{string.Join(".", g.Select(a => a.ServiceId))}-{(cungLuc ? g.First().GroomerId : 0)}")
            .ToList();
        var groomerId = cungLuc ? 0 : order.Appointments.First().GroomerId;
        var ngay = order.Appointments.Min(a => a.StartAt).ToString("yyyy-MM-dd");

        await HuyGiuChoAsync(order);
        return Redirect(UrlDatLich(chon, order.CachXep, groomerId, ngay));
    }

    // Khách bỏ giữ chỗ: mở lại khung giờ ngay
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelHold(int id)
    {
        var order = await LoadOwnOrderAsync(id);
        if (order == null) return NotFound();
        if (order.Status == OrderStatus.ChoThanhToan) await HuyGiuChoAsync(order);
        return RedirectToAction(nameof(Index));
    }

    // F16: áp mã giảm giá ở bước Xác nhận khi đơn còn đang giữ chỗ. Máy chủ kiểm tra, giữ lượt và tính lại tổng.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApDungMa(int id, string voucherCode)
    {
        var r = await vouchers.ApplyToOrderAsync(id, UserId, voucherCode, BookingRules.Now());
        TempData[r.Ok ? "MaOk" : "MaLoi"] = r.Message;
        return RedirectToAction(nameof(Held), new { id });
    }

    // F16: bỏ mã đang áp ở bước Xác nhận
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BoMa(int id)
    {
        var r = await vouchers.RemoveFromOrderAsync(id, UserId, BookingRules.Now());
        TempData[r.Ok ? "MaOk" : "MaLoi"] = r.Message;
        return RedirectToAction(nameof(Held), new { id });
    }

    // F10 (phần lịch hẹn): khách tick "Chính sách lịch hẹn" rồi chọn cách thanh toán và bấm "Xác nhận đặt lịch"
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
            TempData["LoiDongY"] = "Bạn cần đồng ý chính sách lịch hẹn trước khi xác nhận.";
            return RedirectToAction(nameof(Held), new { id });
        }

        if (cach == "TraTaiTiem")
        {
            // Bước 3: tài khoản từng lỡ hẹn phải cọc qua VNPay, không được chọn trả tại tiệm toàn bộ
            if (order.DepositAmount > 0)
            {
                TempData["Loi"] = "Lịch hẹn của bạn cần đặt cọc qua VNPay. Vui lòng chọn Thanh toán cọc.";
                return RedirectToAction(nameof(Held), new { id });
            }
            // Trả tại tiệm: đơn "Đã xác nhận" ngay, bỏ giữ chỗ (tiêu chí F10)
            // Cập nhật có điều kiện (còn chờ thanh toán và còn hạn giữ chỗ) trong một transaction: nếu tác vụ nhả giờ
            // vừa hủy đơn thì không ghi đè lại thành "Đã xác nhận".
            var bayGio = BookingRules.Now();
            await using var tx = await db.Database.BeginTransactionAsync();
            var soDong = await db.Orders
                .Where(o => o.Id == id && o.Status == OrderStatus.ChoThanhToan && o.HoldExpiresAt > bayGio)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(o => o.PaymentMethod, PaymentMethod.TraTaiTiem)
                    .SetProperty(o => o.Status, OrderStatus.DaXacNhan)
                    .SetProperty(o => o.HoldExpiresAt, (DateTime?)null)
                    .SetProperty(o => o.UpdatedAt, (DateTime?)bayGio));
            if (soDong == 0)
            {
                TempData["Loi"] = "Lịch giữ chỗ đã hết hạn hoặc đã được xử lý.";
                return RedirectToAction(nameof(Held), new { id });
            }
            await db.Appointments.Where(x => x.OrderId == id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, OrderStatus.DaXacNhan));
            await tx.CommitAsync();
            return RedirectToAction(nameof(Held), new { id });
        }

        // VNPay: chuyển sang F11, F11 tự kiểm tra chủ đơn, hạn giữ chỗ và cấu hình VNPay
        return RedirectToAction("TaoThanhToan", "ThanhToan", new { orderId = id });
    }

    // ---------------------------------------------------------------- hàm hỗ trợ

    private async Task<BookingPageViewModel> BuildPageAsync(DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        var vm = new BookingPageViewModel { MinDate = today, MaxDate = today.AddDays(BookingRules.MaxAdvanceDays) };

        vm.Pets = (await db.Pets.Where(p => p.OwnerId == UserId && p.IsActive).OrderBy(p => p.Name).AsNoTracking().ToListAsync())
            .Select(p => new BookingPetItem(p.Id, p.Name, p.Species, p.WeightKg, p.Coat)).ToList();

        vm.Services = (await db.Products
                .Where(p => p.Type == ItemType.DichVu && p.IsActive)
                .OrderBy(p => p.Category.SortOrder).ThenBy(p => p.Id)
                .AsNoTracking().ToListAsync())
            .Select(s => new BookingServiceItem(s.Id, s.Name, s.DurationMinutes ?? BookingRules.DefaultDurationMinutes,
                (int)s.ThanhPhan, s.CurrentPrice(now), s.IsPriceFrom,
                System.Numerics.BitOperations.PopCount((uint)s.ThanhPhan) > 1))
            .ToList();

        vm.Groomers = (await booking.GetActiveGroomersAsync())
            .Select(g => new BookingGroomerItem(g.Id, g.Name, g.Title, g.PhotoUrl,
                (g.Specialties ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(3).ToList(),
                CauDau(g.Bio),
                g.Services.Select(s => s.ProductId).ToList()))
            .ToList();

        vm.GioiHanLoi = await booking.KiemTraTaiKhoanAsync(UserId, Array.Empty<int>(), null, now);
        vm.HanMuc = await booking.LayHanMucAsync(UserId);
        vm.LanHenSapToi = await booking.DemLanHenSapToiAsync(UserId, now);
        return vm;
    }

    // Câu đầu của phần giới thiệu groomer (hiện một dòng ngắn trên thẻ)
    private static string CauDau(string bio)
    {
        if (string.IsNullOrWhiteSpace(bio)) return null;
        bio = bio.Trim();
        var i = bio.IndexOfAny(new[] { '.', '!', '?' });
        return i > 0 ? bio[..(i + 1)] : bio;
    }

    // Địa chỉ trang Đặt lịch điền sẵn lựa chọn (chon lặp lại nhiều lần nên tự dựng chuỗi truy vấn)
    private string UrlDatLich(IEnumerable<string> chon, CachXep cach, int groomerId, string ngay)
    {
        var q = (chon ?? Enumerable.Empty<string>()).Select(c => new KeyValuePair<string, string>("chon", c)).ToList();
        q.Add(new("cach", ((int)cach).ToString()));
        q.Add(new("groomerId", groomerId.ToString()));
        if (ngay != null) q.Add(new("ngay", ngay));
        return Url.Action(nameof(Index)) + QueryString.Create(q);
    }

    // Đọc lựa chọn "petId-dv1.dv2-groomerId" của từng bé; null nếu sai định dạng
    private static List<BeChon> DocChon(List<string> chon)
    {
        if (chon == null) return null;
        var result = new List<BeChon>();
        foreach (var raw in chon)
        {
            var parts = (raw ?? "").Split('-');
            if (parts.Length is < 1 or > 3 || !int.TryParse(parts[0], out var petId)) return null;
            var be = new BeChon { PetId = petId };
            if (parts.Length > 1 && parts[1].Length > 0)
            {
                foreach (var s in parts[1].Split('.'))
                {
                    if (!int.TryParse(s, out var sid)) return null;
                    be.ServiceIds.Add(sid);
                }
            }
            if (parts.Length > 2 && (!int.TryParse(parts[2], out var gid) || gid < 0)) return null;
            else if (parts.Length > 2) be.GroomerId = int.Parse(parts[2]);
            result.Add(be);
        }
        return result;
    }

    private static DateOnly? DocNgay(string s) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    // Dựng yêu cầu đặt lịch từ lựa chọn của khách: bé lấy từ hồ sơ của chính khách (chống IDOR),
    // thời lượng lấy từ CSDL, giá từng dịch vụ tính bằng PricingService
    private async Task<(YeuCauDatLich Req, string Error)> TaoYeuCauAsync(List<string> chon, CachXep cach, int groomerId, DateTime now)
    {
        var list = DocChon(chon);
        if (list == null || list.Count == 0) return (null, "Vui lòng chọn ít nhất một bé.");
        if (!Enum.IsDefined(cach)) cach = CachXep.NoiTiep;

        var ids = list.Select(c => c.PetId).Distinct().ToList();
        var pets = await db.Pets.AsNoTracking()
            .Where(p => ids.Contains(p.Id) && p.OwnerId == UserId && p.IsActive)
            .ToDictionaryAsync(p => p.Id);
        if (pets.Count != ids.Count) return (null, "Không tìm thấy hồ sơ bé đã chọn.");

        var req = new YeuCauDatLich { CachXep = list.Count < 2 ? CachXep.NoiTiep : cach, GroomerId = groomerId };
        foreach (var c in list)
        {
            var pet = pets[c.PetId];
            req.Pets.Add(new BeDatLich
            {
                PetId = pet.Id, PetName = pet.Name, PetSpecies = pet.Species, WeightKg = pet.WeightKg, Coat = pet.Coat,
                ServiceIds = c.ServiceIds, GroomerId = c.GroomerId
            });
        }

        var error = await booking.ChuanBiAsync(req);
        if (error != null) return (null, error);

        foreach (var be in req.Pets)
        {
            foreach (var sid in be.ServiceIds)
            {
                var q = await pricing.CalculateServiceQuoteAsync(sid, be.PetSpecies, be.WeightKg, be.Coat, now);
                if (!q.Success) return (null, $"{be.PetName}: {q.ErrorMessage}");
                be.Prices.Add(q.TotalPrice);
            }
        }
        return (req, null);
    }

    private static object SlotJson(MocTrong s, YeuCauDatLich req) => new
    {
        start = s.Start.ToString("yyyy-MM-ddTHH:mm"),
        date = s.Start.ToString("yyyy-MM-dd"),
        label = s.Start.ToString("HH:mm"),
        dayLabel = s.Start.ToString("dd/MM"),
        end = s.End.ToString("HH:mm"),
        buoi = s.Start.Hour < 12 ? "sang" : s.Start.Hour < 17 ? "chieu" : "toi",
        phanCong = s.PhanCong.Select(p => new
        {
            petId = req.Pets[p.PetIndex].PetId,
            groomerId = p.GroomerId,
            start = p.Start.ToString("HH:mm"),
            end = p.End.ToString("HH:mm")
        })
    };

    // Các bé của khách đã có lịch (chưa hủy, giữ chỗ còn hạn) trong ngày
    private async Task<List<int>> PetCoLichAsync(DateOnly day, DateTime now)
    {
        var from = day.ToDateTime(TimeOnly.MinValue);
        var to = from.AddDays(1);
        return await db.Appointments
            .Where(a => a.PetId != null && a.Pet.OwnerId == UserId && a.StartAt >= from && a.StartAt < to
                        && a.Status != OrderStatus.DaHuy
                        && (a.Status != OrderStatus.ChoThanhToan || a.Order.HoldExpiresAt == null || a.Order.HoldExpiresAt > now))
            .Select(a => a.PetId.Value).Distinct().ToListAsync();
    }

    private async Task HuyGiuChoAsync(Order order)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        order.Status = OrderStatus.DaHuy;
        order.UpdatedAt = BookingRules.Now();
        foreach (var a in order.Appointments) a.Status = OrderStatus.DaHuy;
        await db.SaveChangesAsync();
        if (order.VoucherId != null) await vouchers.ReturnUseAsync(order.VoucherId.Value); // Trả lượt mã đã áp (F16)
        await tx.CommitAsync();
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
