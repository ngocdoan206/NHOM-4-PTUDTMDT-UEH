using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký các dịch vụ cho ứng dụng.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Dùng ApplicationUser (có Họ tên) thay cho IdentityUser; bật vai trò để phân quyền Admin.
// Bắt buộc email không trùng, dùng thông báo lỗi tiếng Việt.
// Bật xác thực email bằng mã OTP (F01, Bước 4): tài khoản mới phải nhập mã gửi qua email mới đăng nhập được.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.User.RequireUniqueEmail = true;

    // Độ dài khóa các bảng Identity đặt rõ ràng (khớp snapshot migration), không phụ thuộc Identity UI ngầm đặt giúp
    options.Stores.MaxLengthForKeys = 128;

    // Quy tắc mật khẩu đã chốt: tối thiểu 8 ký tự, có chữ cái (LetterPasswordValidator) và chữ số;
    // không bắt chữ hoa, không bắt ký tự đặc biệt. Chỉ áp khi tạo/đổi mật khẩu, tài khoản cũ vẫn đăng nhập bình thường.
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    // Tạm khóa 15 phút sau 5 lần nhập sai mật khẩu
    PawCare.Web.Services.KhoaDangNhap.CauHinh(options.Lockout);
})
    .AddPasswordValidator<PawCare.Web.Services.LetterPasswordValidator>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<VietnameseIdentityErrorDescriber>();

// Trang chưa đăng nhập ([Authorize]) chuyển về trang Đăng nhập tiếng Việt của AccountController,
// không về trang mặc định tiếng Anh /Identity/Account/Login
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
});

builder.Services.AddControllersWithViews(o =>
{
    o.ModelBinderProviders.Insert(0, new PawCare.Web.Services.DecimalModelBinderProvider());

    // Câu lỗi mặc định khi gắn dữ liệu form (thay cho "The value '...' is not valid ..." tiếng Anh).
    // Dùng chung cho MVC và Razor Pages (trang Đăng ký); câu "phải là số" cũng được dùng cho kiểm tra phía trình duyệt.
    var m = o.ModelBindingMessageProvider;
    m.SetValueIsInvalidAccessor(v => $"Giá trị '{v}' không hợp lệ.");
    m.SetValueMustBeANumberAccessor(f => $"{f} phải là số.");
    m.SetValueMustNotBeNullAccessor(v => "Vui lòng điền mục này.");
    m.SetMissingBindRequiredValueAccessor(f => $"Thiếu giá trị cho {f}.");
    m.SetMissingKeyOrValueAccessor(() => "Thiếu giá trị.");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"Giá trị '{v}' không hợp lệ.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là số.");
    m.SetUnknownValueIsInvalidAccessor(f => $"Giá trị của {f} không hợp lệ.");
    m.SetAttemptedValueIsInvalidAccessor((v, f) => $"Giá trị '{v}' của {f} không hợp lệ.");
});
builder.Services.AddSession();
builder.Services.AddScoped<PawCare.Web.Services.KhoaDangNhap>();

// Nén file chữ (Brotli, Gzip) vì băng thông Somee thấp. CSS/JS đã nén sẵn khi publish thì được giữ nguyên.
// KHÔNG nén text/html: Somee chèn quảng cáo vào trang HTML, HTML đã nén thì không chèn được.
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;
    o.Providers.Add<BrotliCompressionProvider>();
    o.Providers.Add<GzipCompressionProvider>();
    // text/javascript là kiểu ASP.NET Core gắn cho file .js
    o.MimeTypes = new[] { "text/css", "application/javascript", "text/javascript", "application/json", "image/svg+xml" };
});
builder.Services.Configure<BrotliCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Optimal);
builder.Services.Configure<GzipCompressionProviderOptions>(o => o.Level = System.IO.Compression.CompressionLevel.Optimal);

builder.Services.Configure<PawCare.Web.Services.VnPayOptions>(
    builder.Configuration.GetSection("VnPay"));
builder.Services.AddScoped<PawCare.Web.Services.VnPayService>();

// Bước 4 (F01): xác thực email bằng OTP qua Gmail SMTP. Smtp:User / Smtp:Password lấy từ user-secrets hoặc appsettings.Production.json.
builder.Services.Configure<PawCare.Web.Services.SmtpOptions>(
    builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<PawCare.Web.Services.IEmailSender, PawCare.Web.Services.EmailSender>();
builder.Services.AddScoped<PawCare.Web.Services.EmailOtpService>();
builder.Services.AddScoped<PawCare.Web.Services.CareService>();
builder.Services.AddSingleton<PawCare.Web.Services.SiteSeo>();   // Địa chỉ gốc cho canonical, og:url, sitemap (khóa Site:BaseUrl)
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<PawCare.Web.Services.CartService>();
builder.Services.AddScoped<PawCare.Web.Services.CheckoutService>();
builder.Services.AddScoped<PawCare.Web.Services.OrderService>();
builder.Services.AddScoped<PawCare.Web.Services.VoucherService>();   // F16: mã giảm giá
builder.Services.AddScoped<PawCare.Web.Services.LoyaltyService>();   // Khách hàng thân thiết: điểm, hạng, đổi voucher
builder.Services.AddScoped<PawCare.Web.Services.ReviewService>();    // F18: đánh giá
builder.Services.AddScoped<PawCare.Web.Services.FavoriteService>();  // F23: yêu thích
builder.Services.AddHostedService<PawCare.Web.Services.ProductHoldExpiryService>();
builder.Services.AddHostedService<PawCare.Web.Services.LoyaltyBackgroundService>();   // Khách hàng thân thiết: điểm hết hạn, hạng, quà Vàng

// F08: tính giờ trống, giữ chỗ 10 phút, tự mở lại giờ quá hạn
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddHostedService<HoldCleanupService>();
builder.Services.AddScoped<PawCare.Web.Services.IAdminCatalogService, PawCare.Web.Services.AdminCatalogService>();
builder.Services.AddScoped<PawCare.Web.Services.IGroomerAdminService, PawCare.Web.Services.GroomerAdminService>();
builder.Services.AddScoped<PawCare.Web.Services.IAdminOrderService, PawCare.Web.Services.AdminOrderService>();
builder.Services.AddScoped<PawCare.Web.Services.LichKeoThaService>();   // Bước 3: kéo thả lịch Admin
builder.Services.AddScoped<PawCare.Web.Services.HuyLichService>();      // Bước 3: hủy lịch, lỡ hẹn, hoàn tiền
builder.Services.AddScoped<PawCare.Web.Services.WaitlistService>();     // Bước 3: danh sách chờ tại quầy
builder.Services.AddHostedService<PawCare.Web.Services.NoShowService>(); // Bước 3: tự nhả lịch sau 15 phút
builder.Services.AddScoped<PawCare.Web.Services.IDashboardService, PawCare.Web.Services.DashboardService>();
builder.Services.AddScoped<PawCare.Web.Services.IPetService, PawCare.Web.Services.PetService>();
builder.Services.AddScoped<PawCare.Web.Services.IPricingService, PawCare.Web.Services.PricingService>();
var app = builder.Build();

// Trên Somee không chạy được lệnh "dotnet ef", nên bản Production tự áp migration lúc khởi động.
// Lỗi thì ghi log rồi ném lại: không nạp dữ liệu mẫu vào CSDL thiếu bảng.
// Development vẫn tự chạy "dotnet ef database update" như cũ.
if (app.Environment.IsProduction())
{
    using var scope = app.Services.CreateScope();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.Migrate();
    }
    catch (Exception ex)
    {
        app.Logger.LogCritical(ex, "Không áp được migration: {Loi}", ex.Message);
        throw;
    }
}

// Nạp dữ liệu mẫu (danh mục, mặt hàng, groomer, phụ thu, phí giao hàng, voucher, tài khoản Admin).
// Chỉ nạp vào bảng còn trống, nên khởi động lại nhiều lần không bị nhân đôi dữ liệu.
using (var scope = app.Services.CreateScope())
{
    // Development không tự áp migration: còn migration chưa áp thì bảng hoặc cột có thể thiếu, seed sẽ làm sập ứng dụng lúc khởi động.
    // Trường hợp này chỉ ghi cảnh báo và bỏ qua seed; chạy "dotnet ef database update" rồi khởi động lại.
    var seedDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (app.Environment.IsDevelopment() && (await seedDb.Database.GetPendingMigrationsAsync()).Any())
        app.Logger.LogWarning("Còn migration chưa áp dụng, bỏ qua nạp dữ liệu mẫu. Chạy 'dotnet ef database update' trong backend/PawCare.Web rồi khởi động lại.");
    else
        await SeedData.InitializeAsync(scope.ServiceProvider);
}

// Cấu hình chuỗi xử lý yêu cầu HTTP.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // HSTS mặc định 30 ngày. Có thể đổi giá trị này khi chạy thật, xem https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Đặt trước mọi middleware trả nội dung (StaticFiles, MapStaticAssets, MVC)
app.UseResponseCompression();
app.UseHttpsRedirection();
// Trang 404 có linh vật và nút về trang chủ thay cho trang trắng của trình duyệt (Bước 6b)
app.UseStatusCodePagesWithReExecute("/loi/{0}");
// Link cũ tới trang đăng nhập mặc định tiếng Anh của Identity → trang tiếng Việt; giữ nguyên query (ReturnUrl).
// Có $ ở cuối để không bắt nhầm LoginWith2fa, LoginWithRecoveryCode. Bắt cả địa chỉ có dấu / ở cuối,
// nếu không trang mặc định (không khóa khi sai mật khẩu) vẫn đăng nhập được.
app.UseRewriter(new RewriteOptions().AddRedirect("(?i)^Identity/Account/Login/?$", "Account/Login"));

// Video/ảnh trong wwwroot/media đi qua StaticFiles (hỗ trợ đúng Range, trả 206 đúng đoạn được hỏi).
// Khi chạy local (Development), MapStaticAssets trả về CẢ FILE cho mỗi yêu cầu Range dù báo 206,
// nên trình duyệt tải lại 4,5 MB mỗi lần đệm/tua và video bị giật. Đặt trước UseRouting để được xử lý trước.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(
        Path.Combine(app.Environment.WebRootPath, "media")),
    RequestPath = "/media"
});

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
