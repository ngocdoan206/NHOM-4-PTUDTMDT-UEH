using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Models;

namespace PawCare.Web.Data;

// Lớp kết nối CSDL: khai báo các bảng và các ràng buộc (khóa, chỉ mục, cách xóa)
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<SurchargeRule> SurchargeRules => Set<SurchargeRule>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<BreedCareCycle> BreedCareCycles => Set<BreedCareCycle>();
    public DbSet<Groomer> Groomers => Set<Groomer>();
    public DbSet<GroomerService> GroomerServices => Set<GroomerService>();
    public DbSet<WorkShift> WorkShifts => Set<WorkShift>();
    public DbSet<GroomerDayOff> GroomerDaysOff => Set<GroomerDayOff>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<ShippingZone> ShippingZones => Set<ShippingZone>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<GroomingReport> GroomingReports => Set<GroomingReport>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();
    public DbSet<ProductView> ProductViews => Set<ProductView>();
    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<LoyaltyAccount> LoyaltyAccounts => Set<LoyaltyAccount>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Bắt buộc gọi trước để tạo các bảng Identity (AspNetUsers, AspNetRoles...)
        base.OnModelCreating(builder);

        // Bảng nối groomer - dịch vụ dùng khóa ghép
        builder.Entity<GroomerService>().HasKey(x => new { x.GroomerId, x.ProductId });

        // Quan hệ một-một: mỗi lịch hẹn có tối đa một phiếu kết quả
        builder.Entity<Appointment>()
            .HasOne(a => a.Report).WithOne(r => r.Appointment)
            .HasForeignKey<GroomingReport>(r => r.AppointmentId);

        // Dịch vụ của lịch hẹn trỏ tới bảng Product
        builder.Entity<Appointment>()
            .HasOne(a => a.Service).WithMany()
            .HasForeignKey(a => a.ServiceId);

        // Các giá trị không được trùng
        builder.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        builder.Entity<Order>().HasIndex(o => o.Code).IsUnique();
        builder.Entity<Voucher>().HasIndex(v => v.Code).IsUnique();
        builder.Entity<Payment>().HasIndex(p => p.TxnRef).IsUnique();
        builder.Entity<CartItem>().HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();
        builder.Entity<Review>().HasIndex(r => new { r.UserId, r.ProductId, r.OrderId }).IsUnique();
        builder.Entity<WishlistItem>().HasIndex(w => new { w.UserId, w.ProductId }).IsUnique();

        // Khách hàng thân thiết: mỗi đơn chỉ được cộng điểm một lần, mỗi năm hạng chỉ tặng một mã quà Vàng
        builder.Entity<LoyaltyTransaction>().HasIndex(t => new { t.OrderId, t.Type }).IsUnique().HasFilter("[Type] = 1");
        builder.Entity<LoyaltyTransaction>().HasIndex(t => new { t.UserId, t.NamHang }).IsUnique().HasFilter("[Type] = 6");
        builder.Entity<ProductView>().HasIndex(v => new { v.UserId, v.ProductId }).IsUnique();

        // Danh mục cha - con (nhóm sản phẩm)
        builder.Entity<Category>()
            .HasOne(c => c.Parent).WithMany(c => c.Children)
            .HasForeignKey(c => c.ParentId);

        // Chỉ mục giúp tìm nhanh lịch của một groomer khi kiểm tra trùng giờ (F08)
        builder.Entity<Appointment>().HasIndex(a => new { a.GroomerId, a.StartAt, a.EndAt });

        // Không cho xóa dây chuyền ở các bảng của PawCare: SQL Server báo lỗi
        // "multiple cascade paths" nếu để mặc định, và xóa dây chuyền dễ làm mất đơn hàng cũ.
        // Bảng Identity giữ nguyên cách xóa mặc định.
        foreach (var fk in builder.Model.GetEntityTypes()
                     .Where(t => t.ClrType.Namespace == typeof(Product).Namespace)
                     .SelectMany(t => t.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }

        // Mã OTP xác thực email (F01): gắn với tài khoản, xóa tài khoản thì xóa luôn mã.
        // Khai báo sau vòng lặp trên vì bảng này cũng nằm trong namespace Models.
        builder.Entity<EmailOtp>(e =>
        {
            e.Property(o => o.MaBam).HasMaxLength(32);
            e.Property(o => o.MuoiNgauNhien).HasMaxLength(16);
            e.HasIndex(o => new { o.UserId, o.ThoiDiemGui });
            e.HasOne(o => o.User).WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
