using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;

namespace PawCare.Web.Data;

// Bổ sung dữ liệu cho tài khoản khách demo chính (khachdemo@pawcare.vn) sau khi tài khoản này đã tồn tại.
// Hai đường vào:
//  - Local: SeedDemo.ChayAsync gọi NapAsync (Development hoặc Seed:Demo:Enabled = true).
//  - Production: cờ riêng Seed:KhachDemo:Enabled = true (mặc định tắt, không có trong appsettings*.json). Bật một lần rồi tắt.
//    Chỉ tác động đúng tài khoản này; không tạo tài khoản, không đổi mật khẩu, không nạp đơn, lịch hay mã giảm giá công khai.
//
// Nạp: 2 bé (chó, mèo), hạng Bạc, điểm dùng được, một dòng thu hồi điểm, một voucher đã đổi chưa dùng.
//
// Hạng Bạc ổn định: hạng do chi tiêu 12 tháng quyết định (LoyaltyService.ChiTieu12ThangAsync cộng SoTienTinhDiem của
// bút toán Cộng/Thu hồi có ThoiDiemHoanTat trong 12 tháng), còn tác vụ định kỳ sẽ hạ hạng sau ân hạn nếu chi tiêu không đủ.
// Vì vậy đưa lên Bạc bằng một bút toán Cộng có SoTienTinhDiem đúng ngưỡng Bạc, không gắn đơn hàng và có ghi chú "Dữ liệu demo",
// không chèn đơn giả. Hạng giữ ổn định trong 12 tháng kể từ ngày nạp; sau đó chi tiêu cũ trôi khỏi cửa sổ 12 tháng và
// hạng tụt theo đúng luật (có ân hạn 30 ngày), muốn giữ lâu hơn thì khách phải có đơn thật.
// Ràng buộc: chỉ mục duy nhất (OrderId, Cộng) coi các OrderId rỗng là trùng nhau, nên toàn hệ thống chỉ có đúng một bút toán
// Cộng không gắn đơn; việc này chặn nạp trùng ở mức CSDL nhưng cũng nghĩa là không dùng cách này cho khách thứ hai.
//
// Khóa nhận biết (idempotent): dòng Cộng có ghi chú bắt đầu bằng KhoaGhiChu. Sổ điểm chỉ thêm, không xóa nên khóa còn mãi;
// nếu người dùng xóa bé hay voucher sau đó thì lần chạy sau không tạo lại.
public static class SeedKhachDemo
{
    public const string KhoaGhiChu = "Dữ liệu demo khachdemo";
    public const int DiemNap = 1500;          // Điểm của bút toán Cộng
    public const int DiemThuHoi = 100;        // Điểm thu hồi mẫu
    public const int DiemDoiVoucher = 300;    // Voucher đã đổi sẵn (đúng bằng mức khách demo sẽ đổi tiếp khi trình diễn)

    public static bool DuocBat(IConfiguration config) => config.GetValue<bool>("Seed:KhachDemo:Enabled");

    // Đường production: kiểm tra cờ, tìm tài khoản theo email, không có thì cảnh báo và bỏ qua
    public static async Task ChayAsync(IServiceProvider services, IConfiguration config, ILogger logger, string email = SeedDemo.EmailKhachDemo)
    {
        if (!DuocBat(config)) return;
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        if (user == null)
        {
            logger.LogWarning("Seed:KhachDemo:Enabled đang bật nhưng chưa có tài khoản {Email}; bỏ qua, không tạo tài khoản.", email);
            return;
        }
        await NapAsync(services, user.Id, logger);
    }

    // Nạp dữ liệu cho một khách đã tồn tại. Chạy lại không làm gì nếu khóa đã có trong sổ điểm.
    public static async Task NapAsync(IServiceProvider services, string userId, ILogger logger)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        if (await db.LoyaltyTransactions.AnyAsync(t => t.UserId == userId && t.Note.StartsWith(KhoaGhiChu))) return;

        var now = BookingRules.Now();
        var bac = LoyaltyRules.ThongTin(HangThanhVien.Bac);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            var acc = await LoyaltyService.LayTaiKhoanAsync(db, userId, now);
            if (acc.Tier < HangThanhVien.Bac)
            {
                acc.Tier = HangThanhVien.Bac;
                acc.TierSince = now;
            }
            acc.TierGraceUntil = null;
            acc.UpdatedAt = now;

            // Bút toán Cộng: điểm dùng được ngay (điểm cộng tay không phải chờ), mang chi tiêu đúng ngưỡng Bạc
            var lo = new LoyaltyTransaction
            {
                UserId = userId, Type = LoyaltyTxType.Cong, Points = DiemNap, ConLai = DiemNap - DiemThuHoi,
                AvailableAt = now, ExpiresAt = now.AddMonths(LoyaltyRules.HanDiemThang),
                SoTienTinhDiem = bac.NguongChiTieu, ThoiDiemHoanTat = now, CreatedAt = now, CreatedBy = "demo",
                Note = $"{KhoaGhiChu}: tích lũy hạng Bạc"
            };
            db.LoyaltyTransactions.Add(lo);
            db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                UserId = userId, Type = LoyaltyTxType.ThuHoi, Points = -DiemThuHoi, CreatedAt = now, CreatedBy = "demo",
                Note = $"{KhoaGhiChu}: thu hồi điểm mẫu"
            });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException ex)
        {
            // Chỉ mục duy nhất (OrderId, Cộng): đã có một bút toán Cộng không gắn đơn ở nơi khác
            db.ChangeTracker.Clear();
            logger.LogWarning(ex, "Không nạp được điểm cho khách demo (có thể bút toán Cộng không gắn đơn đã tồn tại); bỏ qua.");
            return;
        }

        // Hai bé qua PetService như luồng thật; đã có bé cùng tên thì bỏ qua
        var pets = services.GetRequiredService<IPetService>();
        await TaoBeAsync(pets, userId, "Mochi", PetSpecies.Cho, "Poodle", 4m, CoatLength.Dai, 2, 4);
        await TaoBeAsync(pets, userId, "Xám", PetSpecies.Meo, "Anh lông ngắn", 5m, CoatLength.Ngan, 3, 4);

        // Voucher đã đổi sẵn, chưa dùng, gắn riêng cho tài khoản (qua service thật)
        var kq = await services.GetRequiredService<LoyaltyService>().DoiDiemAsync(userId, DiemDoiVoucher);
        if (!kq.Ok) logger.LogWarning("Không đổi được voucher cho khách demo: {Message}", kq.Message);
    }

    private static async Task TaoBeAsync(IPetService pets, string ownerId, string ten, PetSpecies loai, string giong, decimal kg, CoatLength longThu, int nam, int thang)
    {
        if ((await pets.GetUserPetsAsync(ownerId)).Any(p => p.Name == ten)) return;
        await pets.CreateAsync(ownerId, new PetFormViewModel
        {
            Name = ten, Species = loai, Breed = giong, WeightKg = kg, Coat = longThu, AgeYears = nam, AgeMonths = thang
        });
    }
}
