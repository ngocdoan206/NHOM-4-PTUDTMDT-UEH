using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PawCare.Web.Data.Migrations
{
    // Bước 2 – Đặt lịch nhiều bé:
    // - Products.ThanhPhan: cờ bit thành phần dịch vụ (Tắm=1, Cắt tỉa=2, Tai=4, Móng=8) để chặn chọn trùng trong một bé.
    // - Orders.CachXep: Cùng lúc = 1, Nối tiếp = 2. Đơn cũ nhận mặc định 2 (Nối tiếp, coi như 1 bé).
    // Không xóa hay đổi tên cột cũ.
    /// <inheritdoc />
    public partial class B2_DatLichNhieuBe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ThanhPhan",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CachXep",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 2);   // Đơn cũ = Nối tiếp

            // Seed thành phần cho 7 dịch vụ có sẵn (CSDL mới được seed từ Data/Seed/products.json)
            migrationBuilder.Sql(@"
UPDATE Products SET ThanhPhan = 1  WHERE Sku = 'SPA-001'; -- Tắm sấy = Tắm
UPDATE Products SET ThanhPhan = 2  WHERE Sku = 'SPA-002'; -- Cắt tỉa tạo kiểu = Cắt tỉa
UPDATE Products SET ThanhPhan = 4  WHERE Sku = 'SPA-003'; -- Vệ sinh tai = Tai
UPDATE Products SET ThanhPhan = 8  WHERE Sku = 'SPA-004'; -- Cắt móng = Móng
UPDATE Products SET ThanhPhan = 13 WHERE Sku = 'SPA-005'; -- Combo tắm + tai + móng
UPDATE Products SET ThanhPhan = 3  WHERE Sku = 'SPA-006'; -- Combo tắm + cắt tỉa
UPDATE Products SET ThanhPhan = 15 WHERE Sku = 'SPA-007'; -- Trọn gói
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ThanhPhan",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "CachXep",
                table: "Orders");
        }
    }
}
