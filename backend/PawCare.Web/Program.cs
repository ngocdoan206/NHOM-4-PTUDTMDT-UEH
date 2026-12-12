using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Dùng ApplicationUser (có Họ tên) thay cho IdentityUser; bật vai trò để phân quyền Admin.
// Bắt buộc email không trùng, dùng thông báo lỗi tiếng Việt, không yêu cầu xác nhận email (F01).
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<VietnameseIdentityErrorDescriber>();

// Trang chưa đăng nhập ([Authorize]) chuyển về trang Đăng nhập tiếng Việt của AccountController,
// không về trang mặc định tiếng Anh /Identity/Account/Login
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
});

builder.Services.AddControllersWithViews(o => o.ModelBinderProviders.Insert(0, new PawCare.Web.Services.DecimalModelBinderProvider()));
builder.Services.AddSession();

builder.Services.Configure<PawCare.Web.Services.VnPayOptions>(
    builder.Configuration.GetSection("VnPay"));
builder.Services.AddScoped<PawCare.Web.Services.VnPayService>();
builder.Services.AddScoped<PawCare.Web.Services.CareService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<PawCare.Web.Services.CartService>();
builder.Services.AddScoped<PawCare.Web.Services.CheckoutService>();
builder.Services.AddScoped<PawCare.Web.Services.OrderService>();
builder.Services.AddScoped<PawCare.Web.Services.VoucherService>();   // F16: mã giảm giá
builder.Services.AddScoped<PawCare.Web.Services.ReviewService>();    // F18: đánh giá
builder.Services.AddScoped<PawCare.Web.Services.FavoriteService>();  // F23: yêu thích
builder.Services.AddHostedService<PawCare.Web.Services.ProductHoldExpiryService>();

// F08: tính giờ trống, giữ chỗ 10 phút, tự mở lại giờ quá hạn
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddHostedService<HoldCleanupService>();
builder.Services.AddScoped<PawCare.Web.Services.IAdminCatalogService, PawCare.Web.Services.AdminCatalogService>();
builder.Services.AddScoped<PawCare.Web.Services.IGroomerAdminService, PawCare.Web.Services.GroomerAdminService>();
builder.Services.AddScoped<PawCare.Web.Services.IAdminOrderService, PawCare.Web.Services.AdminOrderService>();
builder.Services.AddScoped<PawCare.Web.Services.IDashboardService, PawCare.Web.Services.DashboardService>();
builder.Services.AddScoped<PawCare.Web.Services.IPetService, PawCare.Web.Services.PetService>();
builder.Services.AddScoped<PawCare.Web.Services.IPricingService, PawCare.Web.Services.PricingService>();
var app = builder.Build();

// Nạp dữ liệu mẫu (danh mục, mặt hàng, groomer, phụ thu, phí giao hàng, voucher, tài khoản Admin).
// Chỉ nạp vào bảng còn trống, nên khởi động lại nhiều lần không bị nhân đôi dữ liệu.
using (var scope = app.Services.CreateScope())
{
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// Link cũ tới trang đăng nhập mặc định tiếng Anh của Identity → trang tiếng Việt; giữ nguyên query (ReturnUrl).
// Có $ ở cuối để không bắt nhầm LoginWith2fa, LoginWithRecoveryCode.
app.UseRewriter(new RewriteOptions().AddRedirect("(?i)^Identity/Account/Login$", "Account/Login"));
app.UseRouting();
var vi = new CultureInfo("vi-VN");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(vi),
    SupportedCultures = new[] { vi },
    SupportedUICultures = new[] { vi }
});

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
