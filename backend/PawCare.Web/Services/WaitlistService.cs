using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Services;

// ============================================================ Bước 3: danh sách chờ tại quầy
// Khách đến quầy mà chưa có khung trống: Admin ghi lại, hệ thống gợi ý 3 khung trống gần nhất hôm nay
// (BookingService), "Xếp vào lịch" tạo lịch tại quầy bằng đúng luồng Tạo lịch tại quầy (PricingService tính giá).

public record GoiYCho(DateTime Start, DateTime End, int GroomerId, string GroomerName);

public class DongCho
{
    public WaitlistEntry Entry { get; set; }
    public string ServiceName { get; set; }
    public List<GoiYCho> GoiY { get; set; } = new();
}

public record BeCuaKhach(int Id, string Name, int Species, decimal WeightKg, int Coat);

public class WaitlistForm
{
    public string GuestName { get; set; }
    public string GuestPhone { get; set; }
    public int? PetId { get; set; }
    public string PetName { get; set; }
    public PetSpecies PetSpecies { get; set; } = PetSpecies.Cho;
    public decimal WeightKg { get; set; } = 5;
    public CoatLength Coat { get; set; } = CoatLength.Ngan;
    public int ServiceId { get; set; }
    public string Note { get; set; }
}

public class WaitlistService(ApplicationDbContext db, IBookingService booking, IAdminOrderService orders)
{
    public const int SoGoiY = 3;

    public async Task<List<DongCho>> DanhSachAsync(DateTime now)
    {
        var entries = await db.WaitlistEntries.Include(w => w.Service).AsNoTracking()
            .OrderBy(w => w.ArrivedAt).ThenBy(w => w.Id).ToListAsync();
        var groomers = await booking.GetActiveGroomersAsync();
        var ten = groomers.ToDictionary(g => g.Id, g => g.Name);

        var result = new List<DongCho>();
        foreach (var e in entries)
        {
            var dong = new DongCho { Entry = e, ServiceName = e.Service?.Name ?? "Dịch vụ" };
            var req = await TaoYeuCauAsync(e);
            if (req != null)
            {
                var slots = await booking.GoiYTaiQuayAsync(req, now, SoGoiY);
                dong.GoiY = slots.Select(s => new GoiYCho(s.Start, s.End, s.PhanCong[0].GroomerId,
                    ten.GetValueOrDefault(s.PhanCong[0].GroomerId, "Groomer"))).ToList();
            }
            result.Add(dong);
        }
        return result;
    }

    // Bé trong hồ sơ của tài khoản có số điện thoại này (để chọn nhanh thay vì gõ lại)
    public async Task<List<BeCuaKhach>> BeCuaSdtAsync(string phone)
    {
        phone = PhoneHelper.Normalize(phone);
        if (string.IsNullOrWhiteSpace(phone)) return new();
        var uid = await db.Users.Where(u => u.PhoneNumber == phone).Select(u => u.Id).FirstOrDefaultAsync();
        if (uid == null) return new();
        return (await db.Pets.AsNoTracking().Where(p => p.OwnerId == uid && p.IsActive).OrderBy(p => p.Name).ToListAsync())
            .Select(p => new BeCuaKhach(p.Id, p.Name, (int)p.Species, p.WeightKg, (int)p.Coat)).ToList();
    }

    public async Task<(bool Ok, string Message)> ThemAsync(WaitlistForm f, DateTime now)
    {
        var ten = f.GuestName?.Trim();
        if (string.IsNullOrEmpty(ten)) return (false, "Vui lòng nhập tên khách.");
        if (ten.Length > 100) return (false, "Tên khách tối đa 100 ký tự.");
        if (!PhoneHelper.IsValid(f.GuestPhone)) return (false, "Số điện thoại chưa đúng (dạng 0912345678).");
        var sdt = PhoneHelper.Normalize(f.GuestPhone);

        var dv = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == f.ServiceId && p.Type == ItemType.DichVu && p.IsActive);
        if (dv == null) return (false, "Vui lòng chọn dịch vụ.");

        var e = new WaitlistEntry { GuestName = ten, GuestPhone = sdt, ServiceId = dv.Id, ArrivedAt = now, Note = f.Note?.Trim() };
        if (e.Note?.Length > 300) return (false, "Ghi chú tối đa 300 ký tự.");

        if (f.PetId != null)
        {
            // Bé phải thuộc tài khoản có đúng số điện thoại khách đưa
            var uid = await db.Users.Where(u => u.PhoneNumber == sdt).Select(u => u.Id).FirstOrDefaultAsync();
            var pet = uid == null ? null : await db.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == f.PetId && p.OwnerId == uid && p.IsActive);
            if (pet == null) return (false, "Không tìm thấy hồ sơ bé này theo số điện thoại.");
            e.PetId = pet.Id; e.PetName = pet.Name; e.PetSpecies = pet.Species; e.WeightKg = pet.WeightKg; e.Coat = pet.Coat;
        }
        else
        {
            var tenBe = f.PetName?.Trim();
            if (string.IsNullOrEmpty(tenBe)) return (false, "Vui lòng nhập tên bé.");
            if (tenBe.Length > 50) return (false, "Tên bé tối đa 50 ký tự.");
            if (!Enum.IsDefined(f.PetSpecies) || !Enum.IsDefined(f.Coat)) return (false, "Loài hoặc độ dài lông chưa hợp lệ.");
            if (f.WeightKg < 1m || f.WeightKg > 70m) return (false, "Cân nặng phải từ 1 kg đến 70 kg.");
            e.PetName = tenBe; e.PetSpecies = f.PetSpecies; e.WeightKg = f.WeightKg; e.Coat = f.Coat;
        }

        db.WaitlistEntries.Add(e);
        await db.SaveChangesAsync();
        return (true, $"Đã thêm {e.GuestName} vào danh sách chờ.");
    }

    public async Task<(bool Ok, string Message)> XoaAsync(int id)
    {
        var rows = await db.WaitlistEntries.Where(w => w.Id == id).ExecuteDeleteAsync();
        return rows == 0 ? (false, "Khách chờ không còn trong danh sách.") : (true, "Đã xóa khỏi danh sách chờ.");
    }

    // Tạo lịch tại quầy ở khung đã chọn rồi xóa khỏi danh sách chờ
    public async Task<(bool Ok, string Message, int? OrderId)> XepVaoLichAsync(int id, DateTime start, int groomerId)
    {
        var e = await db.WaitlistEntries.AsNoTracking().FirstOrDefaultAsync(w => w.Id == id);
        if (e == null) return (false, "Khách chờ không còn trong danh sách.", null);

        var model = new AdminWalkInViewModel
        {
            GuestName = e.GuestName, GuestPhone = e.GuestPhone,
            PetName = e.PetName, PetSpecies = e.PetSpecies, WeightKg = e.WeightKg, Coat = e.Coat,
            ServiceId = e.ServiceId, GroomerId = groomerId,
            Date = DateOnly.FromDateTime(start), StartTime = start.ToString("HH:mm"), Note = e.Note
        };
        var r = await orders.CreateWalkInAsync(model);
        if (!r.Success) return (false, r.Message, null);

        await db.WaitlistEntries.Where(w => w.Id == id).ExecuteDeleteAsync();
        return (true, $"Đã xếp {e.PetName} vào lịch ({start:HH:mm}). {r.Message}", r.CreatedOrderId);
    }

    private async Task<YeuCauDatLich> TaoYeuCauAsync(WaitlistEntry e)
    {
        var req = new YeuCauDatLich
        {
            CachXep = CachXep.NoiTiep,
            Pets = { new BeDatLich { PetId = e.PetId ?? 0, PetName = e.PetName, PetSpecies = e.PetSpecies, WeightKg = e.WeightKg, Coat = e.Coat,
                                      ServiceIds = new List<int> { e.ServiceId } } }
        };
        return await booking.ChuanBiAsync(req) == null ? req : null;
    }
}
