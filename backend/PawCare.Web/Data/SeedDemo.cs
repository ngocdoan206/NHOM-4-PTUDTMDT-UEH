using Microsoft.AspNetCore.Identity;
using PawCare.Web.Models;
using PawCare.Web.Services;
using PawCare.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace PawCare.Web.Data;

// Dữ liệu demo để trình diễn (tài khoản đuôi @pawcare.test). Chỉ chạy ở Development hoặc khi cấu hình Seed:Demo:Enabled = true,
// nên production (tự migrate trên Somee) không bao giờ tự thêm tài khoản demo.
// Mật khẩu đọc từ cấu hình Seed:DemoCustomerPassword (user-secrets hoặc appsettings.Development.json không commit), không ghi trong mã.
// Chạy lại nhiều lần không nhân đôi: tài khoản tìm theo email, bé tìm theo tên trong tài khoản.
public static class SeedDemo
{
    public const string EmailDuoi = "@pawcare.test";

    // Seed demo (cũ lẫn mới) chỉ chạy khi môi trường là Development hoặc bật Seed:Demo:Enabled
    public static bool DuocPhepChay(IHostEnvironment env, IConfiguration config) =>
        env.IsDevelopment() || config.GetValue<bool>("Seed:Demo:Enabled");

    private record BeMau(string Ten, PetSpecies Loai, string Giong, decimal Kg, CoatLength Long, int? Nam, int? Thang);

    public static async Task ChayAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var password = config["Seed:DemoCustomerPassword"];
        if (string.IsNullOrWhiteSpace(password)) return;

        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var pets = services.GetRequiredService<IPetService>();

        // Khách mới: không có bé, 0 điểm
        await TaoKhachAsync(users, "khachmoi", "Khách mới", password, logger);

        // Khách hạng Bạc: 3 bé theo yêu cầu demo (Poodle lông xoăn có tuổi, mèo lông ngắn Miu 4 kg, Corgi lông kép)
        var bac = await TaoKhachAsync(users, "khachbac", "Khách thân thiết hạng Bạc", password, logger);
        if (bac != null)
        {
            await TaoBeAsync(pets, bac.Id, new("Mochi", PetSpecies.Cho, "Poodle", 4m, CoatLength.Dai, 2, 4));
            await TaoBeAsync(pets, bac.Id, new("Miu", PetSpecies.Meo, "Anh lông ngắn", 4m, CoatLength.Ngan, 3, 0));
            await TaoBeAsync(pets, bac.Id, new("Bơ", PetSpecies.Cho, "Corgi", 11m, CoatLength.Ngan, 1, 6));
        }

        // Khách hạng Vàng: 2 bé
        var vang = await TaoKhachAsync(users, "khachvang", "Khách hạng Vàng", password, logger);
        if (vang != null)
        {
            await TaoBeAsync(pets, vang.Id, new("Đậu", PetSpecies.Cho, "Shih Tzu", 6m, CoatLength.Dai, 2, 3));
            await TaoBeAsync(pets, vang.Id, new("Xám", PetSpecies.Meo, "Anh lông dài", 5m, CoatLength.Dai, 4, 0));
        }

        // Lịch sử (đơn, lịch hẹn, điểm, voucher): chèn trực tiếp dữ liệu quá khứ nhưng điểm vẫn do LoyaltyService tính
        var loyalty = services.GetRequiredService<LoyaltyService>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        if (bac != null) await LichSuBacAsync(db, loyalty, bac.Id);
        if (vang != null) await LichSuVangAsync(db, loyalty, vang.Id);

        // Quản trị demo: chỉ tạo khi hệ thống chưa có tài khoản Admin nào, không đụng tài khoản hiện có
        if (await roles.RoleExistsAsync(SeedData.AdminRole) && (await users.GetUsersInRoleAsync(SeedData.AdminRole)).Count == 0)
        {
            var admin = await TaoKhachAsync(users, "quantri", "Quản trị demo", password, logger);
            if (admin != null) await users.AddToRoleAsync(admin, SeedData.AdminRole);
        }
    }

    private static async Task<ApplicationUser> TaoKhachAsync(UserManager<ApplicationUser> users, string ten, string hoTen, string password, ILogger logger)
    {
        var email = ten + EmailDuoi;
        var user = await users.FindByEmailAsync(email);
        if (user != null) return user;
        user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = hoTen };
        var r = await users.CreateAsync(user, password);
        if (r.Succeeded) return user;
        logger.LogWarning("Không tạo được tài khoản demo {Email}: {Errors}", email, string.Join("; ", r.Errors.Select(e => e.Description)));
        return null;
    }

    private static async Task TaoBeAsync(IPetService pets, string ownerId, BeMau b)
    {
        // Dùng PetService như luồng thật; đã có bé cùng tên thì bỏ qua
        var co = (await pets.GetUserPetsAsync(ownerId)).Any(p => p.Name == b.Ten);
        if (co) return;
        await pets.CreateAsync(ownerId, new PetFormViewModel
        {
            Name = b.Ten, Species = b.Loai, Breed = b.Giong, WeightKg = b.Kg, Coat = b.Long, AgeYears = b.Nam, AgeMonths = b.Thang
        });
    }

    // ================= Lịch sử demo =================
    // Mã đơn bắt đầu bằng "DEMO-" nên Dashboard và danh sách đơn mặc định của Admin không tính các đơn này.
    // Mỗi khách là một transaction và kiểm tra theo mã đơn đầu tiên: chạy lại không tạo trùng, lỗi giữa chừng không để dữ liệu nửa vời.
    // Điểm do LoyaltyService.GhiNhanHoanTatAsync tính (hằng số trong LoyaltyRules); số tiền đơn suy ra từ ngưỡng hạng, không viết số cứng.

    private static DateTime Truoc(int ngay) => BookingRules.Now().Date.AddDays(-ngay).AddHours(10);

    // Đơn sản phẩm có tổng tạm tính >= mucTieu: gom từ các sản phẩm đắt nhất (Quantity tối đa 99 theo Model)
    private static async Task<Order> DonSanPhamAsync(ApplicationDbContext db, string ma, string userId, DateTime luc, decimal mucTieu,
        OrderStatus tt, DeliveryStatus giao)
    {
        var sp = (await db.Products.Where(p => p.IsActive && p.Type == ItemType.SanPham).ToListAsync())
            .OrderByDescending(p => p.CurrentPrice(BookingRules.Now())).ToList();
        var order = new Order
        {
            Code = ma, UserId = userId, Status = tt, PaymentMethod = PaymentMethod.TraTaiTiem, FulfillmentMethod = FulfillmentMethod.LayTaiTiem,
            DeliveryStatus = giao, DeliveredAt = giao == DeliveryStatus.DaGiao ? luc.AddDays(1) : null,
            CreatedAt = luc, UpdatedAt = luc, Note = "Đơn mẫu để trình diễn"
        };
        decimal tong = 0;
        foreach (var p in sp)
        {
            if (tong >= mucTieu) break;
            var gia = p.CurrentPrice(BookingRules.Now());
            var sl = (int)Math.Min(99, Math.Ceiling((mucTieu - tong) / gia));
            order.Items.Add(new OrderItem { ProductId = p.Id, Quantity = sl, UnitPrice = gia });
            tong += sl * gia;
        }
        order.Subtotal = tong;
        order.Total = tong;
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    private static async Task<Order> DonLichAsync(ApplicationDbContext db, string ma, string userId, Pet be, string sku, int groomerId, DateTime luc,
        OrderStatus tt)
    {
        var dv = await db.Products.FirstAsync(p => p.Sku == sku);
        var gia = dv.CurrentPrice(BookingRules.Now());
        var order = new Order
        {
            Code = ma, UserId = userId, Status = tt, PaymentMethod = PaymentMethod.TraTaiTiem, Subtotal = gia, Total = gia,
            CreatedAt = luc.AddDays(tt == OrderStatus.DaXacNhan ? -1 : 0), UpdatedAt = luc, Note = "Đơn mẫu để trình diễn"
        };
        order.Appointments.Add(new Appointment
        {
            PetId = be.Id, PetName = be.Name, PetSpecies = be.Species, WeightKg = be.WeightKg, Coat = be.Coat,
            ServiceId = dv.Id, GroomerId = groomerId, StartAt = luc, EndAt = luc.AddMinutes(dv.DurationMinutes ?? BookingRules.DefaultDurationMinutes),
            Price = gia, Status = tt, CompletedAt = tt == OrderStatus.HoanTat ? luc.AddMinutes(dv.DurationMinutes ?? BookingRules.DefaultDurationMinutes) : null
        });
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    // Khách hạng Bạc: lịch sử đủ dùng ngưỡng hạng Bạc, có điểm dùng được và điểm đang chờ, một voucher đổi từ điểm chưa dùng
    private static async Task LichSuBacAsync(ApplicationDbContext db, LoyaltyService loyalty, string userId)
    {
        if (await db.Orders.AnyAsync(o => o.Code == "DEMO-BAC-01")) return;
        var groomerId = await db.Groomers.OrderBy(g => g.Id).Select(g => g.Id).FirstOrDefaultAsync();
        if (groomerId == 0) return;
        var pets = await db.Pets.Where(p => p.OwnerId == userId).ToListAsync();
        var muc = LoyaltyRules.CacHang.First(h => h.Hang == HangThanhVien.Bac).NguongChiTieu;

        await using var tx = await db.Database.BeginTransactionAsync();
        // Ba đơn hàng đã giao cộng lại vượt ngưỡng Bạc: hai đơn cũ (điểm dùng được), một đơn mới 3 ngày trước (điểm đang chờ)
        foreach (var (ma, ngay, phan) in new[] { ("DEMO-BAC-01", 40, 0.5m), ("DEMO-BAC-02", 20, 0.4m), ("DEMO-BAC-03", 3, 0.2m) })
        {
            var luc = Truoc(ngay);
            var o = await DonSanPhamAsync(db, ma, userId, luc, muc * phan, OrderStatus.HoanTat, DeliveryStatus.DaGiao);
            await LoyaltyService.GhiNhanHoanTatAsync(db, o, luc);
            await db.SaveChangesAsync();
        }
        // Đơn hàng đang xử lý
        await DonSanPhamAsync(db, "DEMO-BAC-04", userId, Truoc(1), muc * 0.05m, OrderStatus.DaXacNhan, DeliveryStatus.DangGiao);

        var mochi = pets.FirstOrDefault(p => p.Name == "Mochi");
        var miu = pets.FirstOrDefault(p => p.Name == "Miu");
        if (mochi != null)
        {
            var xong = await DonLichAsync(db, "DEMO-BAC-05", userId, mochi, "SPA-006", groomerId, Truoc(25), OrderStatus.HoanTat);   // đã hoàn thành
            await LoyaltyService.GhiNhanHoanTatAsync(db, xong, Truoc(25));
            await DonLichAsync(db, "DEMO-BAC-06", userId, mochi, "SPA-001", groomerId, Truoc(12), OrderStatus.DaHuy);                // đã hủy
        }
        if (miu != null)
            await DonLichAsync(db, "DEMO-BAC-07", userId, miu, "SPA-001", groomerId, BookingRules.Now().Date.AddDays(5).AddHours(10), OrderStatus.DaXacNhan);   // sắp tới
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        // Đổi điểm lấy một voucher chưa dùng (qua service thật, có đủ kiểm tra)
        await loyalty.DoiDiemAsync(userId, LoyaltyRules.DiemToiThieuDoi);
    }

    // Khách hạng Vàng: đạt ngưỡng Vàng từ hơn 7 ngày trước nên có quà Vàng; một đơn bị hoàn trả để thấy điểm bị thu hồi
    private static async Task LichSuVangAsync(ApplicationDbContext db, LoyaltyService loyalty, string userId)
    {
        if (await db.Orders.AnyAsync(o => o.Code == "DEMO-VANG-01")) return;
        var muc = LoyaltyRules.CacHang.First(h => h.Hang == HangThanhVien.Vang).NguongChiTieu;

        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            foreach (var (ma, ngay, phan) in new[] { ("DEMO-VANG-01", 60, 0.6m), ("DEMO-VANG-02", 30, 0.5m), ("DEMO-VANG-03", 15, 0.2m) })
            {
                var luc = Truoc(ngay);
                var o = await DonSanPhamAsync(db, ma, userId, luc, muc * phan, OrderStatus.HoanTat, DeliveryStatus.DaGiao);
                await LoyaltyService.GhiNhanHoanTatAsync(db, o, luc);
                await db.SaveChangesAsync();
            }
            await tx.CommitAsync();
        }

        // Quà hạng Vàng (voucher giảm 10%) và đơn hoàn trả: thu hồi điểm của đơn VANG-03 qua service thật
        var acc = await db.LoyaltyAccounts.FirstAsync(a => a.UserId == userId);
        await loyalty.CapQuaVangNeuChuaAsync(acc, BookingRules.Now());
        await loyalty.ThuHoiDonAsync(userId, "DEMO-VANG-03", "Khách trả hàng (dữ liệu demo)", "demo");
        await db.Orders.Where(o => o.Code == "DEMO-VANG-03")
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Note, "Đơn mẫu đã hoàn trả để trình diễn thu hồi điểm"));
    }
}
