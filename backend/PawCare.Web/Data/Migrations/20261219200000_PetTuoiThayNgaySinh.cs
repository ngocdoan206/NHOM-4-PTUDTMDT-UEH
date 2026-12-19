using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PawCare.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class PetTuoiThayNgaySinh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AgeMonthsAtRecord",
                table: "Pets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "AgeRecordedOn",
                table: "Pets",
                type: "date",
                nullable: true);

            // Đổi ngày sinh cũ thành tuổi (tháng) tại thời điểm chạy migration: trừ 1 tháng nếu chưa đến ngày trong tháng,
            // ngày sinh ở tương lai thì tính 0, tối đa 360 tháng. Bé không có ngày sinh thì giữ "chưa rõ tuổi".
            migrationBuilder.Sql(@"
UPDATE p
SET p.AgeMonthsAtRecord = CASE WHEN t.Thang < 0 THEN 0 WHEN t.Thang > 360 THEN 360 ELSE t.Thang END,
    p.AgeRecordedOn = CAST(GETDATE() AS date)
FROM Pets AS p
CROSS APPLY (SELECT DATEDIFF(month, p.BirthDate, GETDATE())
                    - CASE WHEN DAY(GETDATE()) < DAY(p.BirthDate) THEN 1 ELSE 0 END AS Thang) AS t
WHERE p.BirthDate IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "BirthDate",
                table: "Pets");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "BirthDate",
                table: "Pets",
                type: "date",
                nullable: true);

            // Khôi phục gần đúng: ngày sinh = hôm nay trừ tuổi hiện tại (tuổi lúc ghi + số tháng đã trôi qua)
            migrationBuilder.Sql(@"
UPDATE Pets
SET BirthDate = DATEADD(month, -(AgeMonthsAtRecord + DATEDIFF(month, AgeRecordedOn, GETDATE())), CAST(GETDATE() AS date))
WHERE AgeMonthsAtRecord IS NOT NULL AND AgeRecordedOn IS NOT NULL;");

            migrationBuilder.DropColumn(
                name: "AgeMonthsAtRecord",
                table: "Pets");

            migrationBuilder.DropColumn(
                name: "AgeRecordedOn",
                table: "Pets");
        }
    }
}
