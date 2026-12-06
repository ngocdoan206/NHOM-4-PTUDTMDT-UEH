using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Dùng ApplicationUser (có Họ tên) thay cho IdentityUser; bật vai trò để phân quyền Admin.
// Không yêu cầu xác nhận email vì website không gửi email (F01).
builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews(options =>
{
// Đăng ký bộ đọc số thập phân hỗ trợ cả dấu chấm (6.5) và dấu phẩy (6,5)
    options.ModelBinderProviders.Insert(0, new PawCare.Web.Services.DecimalModelBinderProvider());
});

// Đăng ký Service tính báo giá tự động (F07)
builder.Services.AddScoped<PawCare.Web.Services.IPricingService, PawCare.Web.Services.PricingService>();

builder.Services.AddControllersWithViews();

builder.Services.Configure<PawCare.Web.Services.VnPayOptions>(
    builder.Configuration.GetSection("VnPay"));
builder.Services.AddScoped<PawCare.Web.Services.VnPayService>();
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
app.UseRouting();
var vi = new CultureInfo("vi-VN");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(vi),
    SupportedCultures = new[] { vi },
    SupportedUICultures = new[] { vi }
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
