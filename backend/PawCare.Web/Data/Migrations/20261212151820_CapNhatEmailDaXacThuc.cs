using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PawCare.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class CapNhatEmailDaXacThuc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Chỉ đổi dữ liệu, không đổi cấu trúc: mọi tài khoản đã có trước khi bật xác thực email
            // (Admin, khách demo, tài khoản của nhóm...) được coi là đã xác thực để không ai bị khóa.
            migrationBuilder.Sql(
                "UPDATE AspNetUsers SET EmailConfirmed = 1 WHERE EmailConfirmed = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Không hoàn tác: không biết tài khoản nào đã xác thực trước migration này.
        }
    }
}
