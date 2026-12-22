using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PawCare.Web.Models;

namespace PawCare.Web.Data;

// Nạp dữ liệu mẫu khi khởi động website.
// Dữ liệu nằm trong các file JSON ở thư mục Data/Seed để thành viên thêm sản phẩm mà không phải sửa code.
// Mỗi phần chỉ nạp khi bảng tương ứng còn trống, nên chạy lại nhiều lần cũng không bị nhân đôi dữ liệu.
public static class SeedData
{
    public const string AdminRole = "Admin";

    // Đọc JSON: không phân biệt hoa thường tên trường, enum ghi bằng chữ (ví dụ "DichVu", "Meo")
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var env = services.GetRequiredService<IWebHostEnvironment>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILogger<ApplicationDbContext>>();
        var seedDir = Path.Combine(env.ContentRootPath, "Data", "Seed");

        await SeedCatalogAsync(db, seedDir);
        await SeedGroomersAsync(db, seedDir);
        await SeedSimpleTableAsync<SurchargeRule>(db, seedDir, "surcharges.json");
        await SeedSimpleTableAsync<ShippingZone>(db, seedDir, "shipping-zones.json");
        await SeedSimpleTableAsync<BreedCareCycle>(db, seedDir, "breed-care.json");
        await SeedVouchersAsync(db, seedDir);
        await SeedSimpleTableAsync<Banner>(db, seedDir, "banners.json");
        await SeedAdminAsync(services, config, logger);
        // Dữ liệu demo (đánh giá mẫu, tài khoản @pawcare.test): chỉ chạy ở Development hoặc khi Seed:Demo:Enabled = true
        if (SeedDemo.DuocPhepChay(env, config))
        {
            await SeedDemoReviewsAsync(services, db, config, logger);
            await SeedDemo.ChayAsync(services, config, logger);
        }
        // Production: chỉ bổ sung dữ liệu cho khachdemo đã có sẵn khi bật cờ Seed:KhachDemo:Enabled (mặc định tắt)
        await SeedKhachDemo.ChayAsync(services, config, logger);
    }

    // Danh mục và mặt hàng: danh mục con lấy từ cột "category", nhóm (danh mục cha) lấy từ cột "group" trong products.json
    private static async Task SeedCatalogAsync(ApplicationDbContext db, string seedDir)
    {
        if (await db.Products.AnyAsync()) return;

        var items = Read<List<ProductSeed>>(seedDir, "products.json");
        var groups = new Dictionary<string, Category>();
        var categories = new Dictionary<string, Category>();
        var order = 0;

        foreach (var item in items)
        {
            // Tạo nhóm (danh mục cha) nếu chưa có
            Category group = null;
            if (!string.IsNullOrWhiteSpace(item.Group) && !groups.TryGetValue(item.Group, out group))
            {
                group = new Category { Name = item.Group, Type = item.Type, SortOrder = ++order };
                groups[item.Group] = group;
                db.Categories.Add(group);
            }

            // Tạo danh mục con nếu chưa có, gắn vào nhóm
            if (!categories.TryGetValue(item.Category, out var category))
            {
                category = new Category { Name = item.Category, Type = item.Type, SortOrder = ++order, Parent = group };
                categories[item.Category] = category;
                db.Categories.Add(category);
            }

            var product = new Product
            {
                Sku = item.Sku,
                Name = item.Name,
                Type = item.Type,
                Category = category,
                Species = item.Species,
                Price = item.Price,
                SalePrice = item.SalePrice,
                SaleStartAt = item.SaleStartAt,
                SaleEndAt = item.SaleEndAt,
                LowStockThreshold = item.LowStockThreshold ?? 10,
                IsPriceFrom = item.IsPriceFrom,
                SurchargeMultiplier = item.SurchargeMultiplier,
                ThanhPhan = item.ThanhPhan,
                DurationMinutes = item.DurationMinutes,
                Stock = item.Stock,
                ImageUrl = item.ImageUrl,
                Description = item.Description,
                IsFeatured = item.IsFeatured
            };

            var sort = 0;
            foreach (var url in item.Images ?? new List<string>())
                product.Images.Add(new ProductImage { Url = url, SortOrder = ++sort });

            db.Products.Add(product);
        }

        await db.SaveChangesAsync();
    }

    // Groomer, dịch vụ groomer làm được (theo mã SKU), ca làm việc hằng tuần và ngày nghỉ riêng
    private static async Task SeedGroomersAsync(ApplicationDbContext db, string seedDir)
    {
        if (await db.Groomers.AnyAsync()) return;

        var items = Read<List<GroomerSeed>>(seedDir, "groomers.json");
        var services = await db.Products.Where(p => p.Type == ItemType.DichVu)
                                        .ToDictionaryAsync(p => p.Sku);

        foreach (var item in items)
        {
            var groomer = new Groomer
            {
                Name = item.Name,
                Title = item.Title,
                ExperienceYears = item.ExperienceYears,
                Bio = item.Bio,
                PhotoUrl = item.PhotoUrl,
                Specialties = item.Specialties
            };

            foreach (var sku in item.ServiceSkus)
                if (services.TryGetValue(sku, out var service))
                    groomer.Services.Add(new GroomerService { Product = service });

            foreach (var s in item.Shifts)
                groomer.Shifts.Add(new WorkShift
                {
                    DayOfWeek = (DayOfWeek)s.DayOfWeek,
                    StartTime = TimeOnly.Parse(s.Start),
                    EndTime = TimeOnly.Parse(s.End),
                    BreakStart = s.BreakStart == null ? null : TimeOnly.Parse(s.BreakStart),
                    BreakEnd = s.BreakEnd == null ? null : TimeOnly.Parse(s.BreakEnd)
                });

            foreach (var day in item.DaysOff ?? new List<string>())
                groomer.DaysOff.Add(new GroomerDayOff { Date = DateOnly.Parse(day) });

            db.Groomers.Add(groomer);
        }

        await db.SaveChangesAsync();
    }

    // Bảng đơn giản: tên trường trong JSON trùng tên thuộc tính trong Model nên đọc thẳng
    // Thêm các mã trong vouchers.json chưa có trong CSDL (so theo Code), nên thêm mã mới vào file là có ngay
    private static async Task SeedVouchersAsync(ApplicationDbContext db, string seedDir)
    {
        var coSan = await db.Vouchers.Select(v => v.Code).ToListAsync();
        var moi = Read<List<Voucher>>(seedDir, "vouchers.json").Where(v => !coSan.Contains(v.Code)).ToList();
        if (moi.Count == 0) return;
        db.Vouchers.AddRange(moi);
        await db.SaveChangesAsync();
    }

    private static async Task SeedSimpleTableAsync<T>(ApplicationDbContext db, string seedDir, string file)
        where T : class
    {
        if (await db.Set<T>().AnyAsync()) return;
        db.Set<T>().AddRange(Read<List<T>>(seedDir, file));
        await db.SaveChangesAsync();
    }

    // Vai trò Admin và một tài khoản Admin.
    // Email và mật khẩu đọc từ cấu hình (user-secrets trên máy, biến môi trường trên Somee),
    // không viết thẳng trong code. Chưa cấu hình mật khẩu thì bỏ qua và ghi cảnh báo.
    private static async Task SeedAdminAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        if (!await roleManager.RoleExistsAsync(AdminRole))
            await roleManager.CreateAsync(new IdentityRole(AdminRole));

        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Chưa cấu hình Seed:AdminEmail / Seed:AdminPassword nên chưa tạo tài khoản Admin.");
            return;
        }

        if (await userManager.FindByEmailAsync(email) != null) return;

        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "Quản trị PawCare"
        };

        var result = await userManager.CreateAsync(admin, password);
        if (result.Succeeded)
            await userManager.AddToRoleAsync(admin, AdminRole);
        else
            logger.LogWarning("Không tạo được Admin: {Errors}",
                string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    // Mã đơn mẫu bắt đầu bằng tiền tố này; Dashboard và danh sách đơn mặc định của Admin không tính các đơn đó
    public const string DemoOrderPrefix = "DEMO-";

    // 5 đánh giá mẫu cho trang chủ, gắn với tài khoản khách demo.
    // Chỉ chạy khi cấu hình có Seed:DemoCustomerPassword (user-secrets hoặc biến môi trường); không ghi mật khẩu vào code.
    // Mỗi đánh giá gắn một bé và một lịch hẹn mẫu (đã hoàn tất, 0 đồng, trong quá khứ) thuộc một đơn mã "DEMO-",
    // nên không tính vào doanh thu, lịch groomer và xếp hạng dịch vụ. Chạy lại nhiều lần không nhân đôi dữ liệu.
    // public để SeedDemoTests dựng tài khoản khachdemo trước khi chạy dữ liệu demo
    public static async Task SeedDemoReviewsAsync(IServiceProvider services, ApplicationDbContext db,
        IConfiguration config, ILogger logger)
    {
        var password = config["Seed:DemoCustomerPassword"];
        if (string.IsNullOrWhiteSpace(password)) return;

        const string email = "khachdemo@pawcare.vn";
        const string maDon = DemoOrderPrefix + "DANHGIA";
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Khách demo" };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogWarning("Không tạo được tài khoản khách demo: {Errors}",
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return;
            }
        }

        // Bé và nhận xét theo mã dịch vụ có thật trong products.json
        // NgayTruoc tính từ hôm nay (không dùng ngày cố định) để dải chào của khách demo lúc nào cũng hợp lý:
        // Đậu cắt tỉa cách 36 ngày và tắm lại cách 22 ngày (còn khoảng 6 ngày là đến hạn tắm), các bé còn lại tắm hoặc tỉa cách khoảng 12–20 ngày.
        var mau = new (string Sku, string Be, PetSpecies Loai, string Giong, decimal Kg, CoatLength Long, int Sao, int NgayTruoc, string NhanXet)[]
        {
            ("SPA-002", "Mochi", PetSpecies.Cho, "Poodle", 4, CoatLength.Dai, 5, 12, "Dáng lông tỉa gọn, nhân viên hỏi kỹ mong muốn trước khi làm."),
            ("SPA-001", "Xám", PetSpecies.Meo, "Anh lông ngắn", 5, CoatLength.Ngan, 5, 15, "Tắm sấy xong lông khô hẳn và thơm nhẹ. Đến đúng giờ hẹn là được làm ngay."),
            ("SPA-005", "Bơ", PetSpecies.Cho, "Corgi", 11, CoatLength.Ngan, 4, 18, "Đặt combo một lần là đủ, giá đúng như báo trên web."),
            ("SPA-004", "Miu", PetSpecies.Meo, "Mèo ta", 4, CoatLength.Ngan, 5, 20, "Cắt móng nhẹ tay, đầu móng được mài nhẵn."),
            ("SPA-006", "Đậu", PetSpecies.Cho, "Shih Tzu", 6, CoatLength.Dai, 5, NgayCatTiaGanNhatDemo, "Lông được gỡ rối và tỉa đều. Bé về nhà vẫn thoải mái.")
        };
        var skus = mau.Select(m => m.Sku).ToList();
        var dichVu = await db.Products.Where(p => skus.Contains(p.Sku)).ToDictionaryAsync(p => p.Sku);
        var groomerId = await db.Groomers.OrderBy(g => g.Id).Select(g => g.Id).FirstOrDefaultAsync();
        if (groomerId == 0) return;

        var now = PawCare.Web.Services.BookingRules.Now();
        var order = await db.Orders.Include(o => o.Appointments).FirstOrDefaultAsync(o => o.Code == maDon);
        if (order == null)
        {
            order = new Order
            {
                Code = maDon,
                Status = OrderStatus.HoanTat,
                PaymentMethod = PaymentMethod.TraTaiTiem,
                Note = "Đơn mẫu gắn đánh giá mẫu",
                CreatedAt = now
            };
            db.Orders.Add(order);
        }
        order.UserId = user.Id;

        var pets = await db.Pets.Where(p => p.OwnerId == user.Id).ToListAsync();
        var reviews = await db.Reviews.Where(r => r.UserId == user.Id && r.Order.Code == maDon).ToListAsync();
        // Đánh giá mẫu kiểu cũ (dịch vụ không còn trong danh sách) thì bỏ
        var ids = dichVu.Values.Select(p => p.Id).ToHashSet();
        db.Reviews.RemoveRange(reviews.Where(r => !ids.Contains(r.ProductId)));

        foreach (var m in mau)
        {
            if (!dichVu.TryGetValue(m.Sku, out var sp)) continue;

            var pet = pets.FirstOrDefault(p => p.Name == m.Be);
            if (pet == null)
            {
                pet = new Pet
                {
                    OwnerId = user.Id, Name = m.Be, Species = m.Loai, Breed = m.Giong, WeightKg = m.Kg, Coat = m.Long,
                    // Tuổi mẫu (tháng) để hồ sơ bé có sẵn tuổi khi xem thử
                    AgeMonthsAtRecord = m.Be switch { "Mochi" => 28, "Xám" => 40, "Bơ" => 18, "Miu" => 60, _ => 27 },
                    AgeRecordedOn = DateOnly.FromDateTime(now)
                };
                db.Pets.Add(pet);
                pets.Add(pet);
            }

            var lich = order.Appointments.FirstOrDefault(a => a.ServiceId == sp.Id && a.PetName == m.Be);
            if (lich == null)
            {
                var batDau = now.Date.AddDays(-m.NgayTruoc).AddHours(10);
                var ketThuc = batDau.AddMinutes(sp.DurationMinutes ?? 60);
                lich = new Appointment
                {
                    Pet = pet, PetName = pet.Name, PetSpecies = pet.Species, WeightKg = pet.WeightKg, Coat = pet.Coat,
                    ServiceId = sp.Id, GroomerId = groomerId, StartAt = batDau, EndAt = ketThuc,
                    Price = 0, Status = OrderStatus.HoanTat, CompletedAt = ketThuc
                };
                order.Appointments.Add(lich);
            }
            else if (lich.StartAt.Date != now.Date.AddDays(-m.NgayTruoc))
            {
                // Dòng demo có từ trước với ngày cũ: dời về ngày tương đối so với hôm nay (chỉ đơn mã DEMO-DANHGIA)
                var dai = lich.EndAt - lich.StartAt;
                lich.StartAt = now.Date.AddDays(-m.NgayTruoc).AddHours(10);
                lich.EndAt = lich.StartAt + dai;
                lich.CompletedAt = lich.EndAt;
            }

            var dg = reviews.FirstOrDefault(r => r.ProductId == sp.Id);
            if (dg == null)
            {
                dg = new Review { UserId = user.Id, ProductId = sp.Id, Order = order };
                db.Reviews.Add(dg);
            }
            dg.Rating = m.Sao;
            dg.Comment = m.NhanXet;
            dg.CreatedAt = lich.EndAt.AddDays(1);
        }
        // Đậu có thêm một lần tắm gần đây (không kèm đánh giá): bé vừa cắt tỉa cách 36 ngày, vừa tắm cách 22 ngày
        if (dichVu.TryGetValue("SPA-001", out var tam) && pets.FirstOrDefault(p => p.Name == "Đậu") is { } dau)
        {
            var luc = now.Date.AddDays(-NgayTamGanNhatDemo).AddHours(10);
            var lichTam = order.Appointments.FirstOrDefault(a => a.ServiceId == tam.Id && a.PetName == dau.Name);
            if (lichTam == null)
            {
                var ketThuc = luc.AddMinutes(tam.DurationMinutes ?? 60);
                order.Appointments.Add(new Appointment
                {
                    Pet = dau, PetName = dau.Name, PetSpecies = dau.Species, WeightKg = dau.WeightKg, Coat = dau.Coat,
                    ServiceId = tam.Id, GroomerId = groomerId, StartAt = luc, EndAt = ketThuc,
                    Price = 0, Status = OrderStatus.HoanTat, CompletedAt = ketThuc
                });
            }
            else if (lichTam.StartAt.Date != luc.Date)
            {
                var dai = lichTam.EndAt - lichTam.StartAt;
                lichTam.StartAt = luc; lichTam.EndAt = luc + dai; lichTam.CompletedAt = lichTam.EndAt;
            }
        }
        await db.SaveChangesAsync();
    }

    public const int NgayTamGanNhatDemo = 22;      // Lần tắm gần nhất của bé Đậu (khách demo)
    public const int NgayCatTiaGanNhatDemo = 36;   // Lần cắt tỉa gần nhất của bé Đậu (khách demo) cách hôm nay chừng này ngày

    private static T Read<T>(string seedDir, string file)
    {
        var json = File.ReadAllText(Path.Combine(seedDir, file));
        return JsonSerializer.Deserialize<T>(json, JsonOptions);
    }

    // Cấu trúc một dòng trong products.json
    private class ProductSeed
    {
        public string Sku { get; set; }
        public string Name { get; set; }
        public ItemType Type { get; set; }
        public string Category { get; set; }
        public string Group { get; set; }
        public decimal? SalePrice { get; set; }
        public DateTime? SaleStartAt { get; set; }
        public DateTime? SaleEndAt { get; set; }
        public int? LowStockThreshold { get; set; }
        public PetSpecies? Species { get; set; }
        public decimal Price { get; set; }
        public bool IsPriceFrom { get; set; }
        public int SurchargeMultiplier { get; set; }
        public ThanhPhanDichVu ThanhPhan { get; set; } // "Tam, Tai, Mong" (cờ bit, Bước 2)
        public int? DurationMinutes { get; set; }
        public int? Stock { get; set; }
        public string ImageUrl { get; set; }
        public List<string> Images { get; set; }
        public string Description { get; set; }
        public bool IsFeatured { get; set; }
    }

    // Cấu trúc một dòng trong groomers.json
    private class GroomerSeed
    {
        public string Name { get; set; }
        public string Title { get; set; }
        public int ExperienceYears { get; set; }
        public string Bio { get; set; }
        public string PhotoUrl { get; set; }
        public string Specialties { get; set; }
        public List<string> ServiceSkus { get; set; }
        public List<ShiftSeed> Shifts { get; set; }
        public List<string> DaysOff { get; set; }
    }

    private class ShiftSeed
    {
        public int DayOfWeek { get; set; }
        public string Start { get; set; }
        public string End { get; set; }
        public string BreakStart { get; set; }
        public string BreakEnd { get; set; }
    }
}
