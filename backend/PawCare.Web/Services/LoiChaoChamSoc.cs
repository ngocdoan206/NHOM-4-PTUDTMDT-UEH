using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

namespace PawCare.Web.Services;

// Một bé cùng lần chăm sóc gần nhất đã hoàn tất (null: chưa có lịch sử)
public record BeChamSoc(int Id, string Ten, PetSpecies Loai, string Giong, CoatLength Long, DateOnly? LanGanNhat);

// Việc đến hạn của một bé; SoNgay âm là đã quá hạn, null là chưa có lịch sử
public record HanChamSoc(BeChamSoc Be, bool CatTia, int? SoNgay);

// Ten: tên gọi (từ cuối của họ tên); Dong: dòng chính; Nut: chữ trên nút đặt lịch
public record LoiChao(string Ten, string Dong, string Nut, int PetId, int ServiceId);

// Dải chào trên Trang chủ (F22): dùng đúng nhóm lông (CareBreeds) và cách sinh mốc (CareService.SinhNgay) của trang Lộ trình.
public static class LoiChaoChamSoc
{
    // Hạn gần nhất tính từ lần chăm sóc cuối. Đã qua cả hạn cắt tỉa thì nhắc cắt tỉa (combo cắt tỉa đã gồm tắm).
    public static HanChamSoc TinhHan(BeChamSoc be, DateOnly today)
    {
        if (be.LanGanNhat is not { } cuoi) return new(be, false, null);
        var nhom = CareBreeds.Find(be.Loai, be.Giong)?.Group ?? CareBreeds.GroupFor(be.Loai, be.Long);
        if (nhom.TrimDays > 0 && cuoi.AddDays(nhom.TrimDays) <= today)
            return new(be, true, cuoi.AddDays(nhom.TrimDays).DayNumber - today.DayNumber);
        var moc = CareService.SinhNgay(nhom, cuoi, false).First();
        return new(be, moc.Value, moc.Key.DayNumber - today.DayNumber);
    }

    // Bé sắp đến hạn nhất (quá hạn lâu nhất đứng trước); bé chưa có lịch sử chỉ được nhắc khi không bé nào có lịch sử
    public static HanChamSoc Chon(IEnumerable<BeChamSoc> dsBe, DateOnly today) =>
        dsBe.Select(b => TinhHan(b, today)).OrderBy(h => h.SoNgay ?? int.MaxValue).ThenBy(h => h.Be.Id).FirstOrDefault();

    // Chỉ nhắc khi còn tối đa 7 ngày nữa là đến hạn (hoặc đã quá hạn); còn xa hơn thì ẩn dải
    public const int NgayNhacTruoc = 7;
    // Quá hạn quá số ngày này thì đổi sang cách nói theo tháng / năm
    public const int NgayQuaHanNoiTheoThang = 30;

    // Dòng chính của dải chào theo trạng thái; null nghĩa là không nhắc (còn xa hạn)
    public static string Dong(HanChamSoc h, DateOnly today)
    {
        var viec = h.CatTia ? "cắt tỉa" : "tắm";
        var be = h.Be.Ten;
        if (h.SoNgay is not { } n) return $"Đặt lịch lần đầu cho {be}";
        if (n > NgayNhacTruoc) return null;
        if (n == 0) return $"{be} đến hạn {viec} hôm nay";
        if (n > 0) return $"{be} sắp đến hạn {viec}, còn {n} ngày";
        if (-n <= NgayQuaHanNoiTheoThang) return $"{be} đã quá hạn {viec} {-n} ngày";
        // Quá hạn lâu: tính theo số ngày kể từ lần chăm sóc gần nhất
        var thang = h.Be.LanGanNhat is { } cuoi ? (today.DayNumber - cuoi.DayNumber) / 30 : -n / 30;
        return thang >= 12 ? $"{be} hơn {thang / 12} năm chưa được {viec}" : $"{be} hơn {thang} tháng chưa được {viec}";
    }

    // Chữ trên nút: chưa có lịch sử thì chỉ "Đặt lịch"
    public static string Nut(HanChamSoc h) => h.SoNgay == null ? "Đặt lịch" : $"Đặt lịch cho {h.Be.Ten}";

    // Tên gọi: từ cuối của họ tên; chỉ một từ thì giữ nguyên
    public static string TenGoi(string hoTen)
    {
        var tu = (hoTen ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tu.Length == 0 ? "bạn" : tu[^1];
    }

    // Trả null khi không có bé cần nhắc hoặc không tính được: trang không hiện dải
    public static async Task<LoiChao> TaiAsync(ApplicationDbContext db, string userId, DateTime now, CancellationToken ct = default)
    {
        var pets = await db.Pets.AsNoTracking().Where(p => p.OwnerId == userId && p.IsActive)
            .Select(p => new
            {
                p.Id, p.Name, p.Species, p.Breed, p.Coat,
                DaLam = p.Appointments.Where(a => a.Status == OrderStatus.HoanTat)
                    .OrderByDescending(a => a.StartAt).Select(a => (DateTime?)a.StartAt).FirstOrDefault(),
                // Bé đã có lịch sắp tới thì không nhắc đặt nữa
                CoLich = p.Appointments.Any(a => a.StartAt >= now && a.Status != OrderStatus.DaHuy
                                                 && a.Status != OrderStatus.KhongDen && a.Status != OrderStatus.HoanTat
                                                 && (a.Status != OrderStatus.ChoThanhToan || a.Order.HoldExpiresAt > now))
            })
            .ToListAsync(ct);

        var han = Chon(pets.Where(p => !p.CoLich && Enum.IsDefined(p.Species))
            .Select(p => new BeChamSoc(p.Id, p.Name, p.Species, p.Breed, p.Coat,
                p.DaLam is { } d ? DateOnly.FromDateTime(d) : null)), DateOnly.FromDateTime(now));
        if (han == null) return null;

        var sku = han.CatTia ? CareService.GroomingSku : CareService.BathSku;
        var dichVu = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && p.Type == ItemType.DichVu && p.Sku == sku).Select(p => (int?)p.Id).FirstOrDefaultAsync(ct);
        if (dichVu == null) return null;

        var dong = Dong(han, DateOnly.FromDateTime(now));
        if (dong == null) return null;

        var hoTen = await db.Users.Where(u => u.Id == userId).Select(u => u.FullName).FirstOrDefaultAsync(ct);
        return new LoiChao(TenGoi(hoTen), dong, Nut(han), han.Be.Id, dichVu.Value);
    }
}
