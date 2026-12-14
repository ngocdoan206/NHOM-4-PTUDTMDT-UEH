using Microsoft.EntityFrameworkCore;
using PawCare.Web.Data;
using PawCare.Web.Models;
using PawCare.Web.Services;

namespace PawCare.Tests;

// Kiểm thử gợi ý ở ô tìm kiếm trên SQL Server LocalDB (CSDL tạm, xóa sau khi chạy).
public class GoiYTimKiemTests : IDisposable
{
    private readonly ApplicationDbContext _db;
    private readonly CatalogService _catalog;

    public GoiYTimKiemTests()
    {
        var goc = Environment.GetEnvironmentVariable("PAWCARE_TEST_CHUOI_KET_NOI")
                  ?? "Server=(localdb)\\mssqllocaldb;Trusted_Connection=True;TrustServerCertificate=True";
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer($"{goc};Database=PawCare_Test_{Guid.NewGuid():N}").Options);
        _db.Database.EnsureCreated();

        var nhom = new Category { Name = "Thức ăn", Type = ItemType.SanPham };
        for (var i = 1; i <= 8; i++)
            _db.Products.Add(new Product { Sku = $"T{i}", Name = $"Thức ăn hạt {i}", Type = ItemType.SanPham, Category = nhom, Price = 1000 });
        _db.Products.Add(new Product { Sku = "AN", Name = "Thức ăn đã ẩn", Type = ItemType.SanPham, Category = nhom, Price = 1000, IsActive = false });
        _db.SaveChanges();
        _catalog = new CatalogService(_db, TimeProvider.System);
    }

    public void Dispose()
    {
        _db.Database.EnsureDeleted();
        _db.Dispose();
    }

    [Fact]
    public async Task GoKhongDau_RaTenCoDau_ToiDa6_BoHangDaAn()
    {
        var ds = await _catalog.SuggestAsync("THUC AN");
        Assert.Equal(6, ds.Count);
        Assert.DoesNotContain(ds, p => !p.IsActive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("t")]
    [InlineData("  a  ")]
    [InlineData("<script>")]
    public async Task TuKhoaQuaNganHoacKhongKhop_TraVeRong(string q) =>
        Assert.Empty(await _catalog.SuggestAsync(q));
}
