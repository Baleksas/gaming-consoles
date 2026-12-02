using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RetroConsoles.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManufacturerDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "Manufacturers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "FoundedYear",
                table: "Manufacturers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "HeadquartersCity",
                table: "Manufacturers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "Latitude",
                table: "Manufacturers",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Longitude",
                table: "Manufacturers",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "Manufacturers",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Country", "FoundedYear", "HeadquartersCity", "Latitude", "Longitude" },
                values: new object[] { "Japan", 1889, "Kyoto", 34.969700m, 135.755600m });

            migrationBuilder.UpdateData(
                table: "Manufacturers",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Country", "FoundedYear", "HeadquartersCity", "Latitude", "Longitude" },
                values: new object[] { "Japan", 1960, "Tokyo", 35.629800m, 139.778700m });

            migrationBuilder.UpdateData(
                table: "Manufacturers",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Country", "FoundedYear", "HeadquartersCity", "Latitude", "Longitude" },
                values: new object[] { "Japan", 1946, "Tokyo", 35.619500m, 139.743200m });

            migrationBuilder.UpdateData(
                table: "Manufacturers",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Country", "FoundedYear", "HeadquartersCity", "Latitude", "Longitude" },
                values: new object[] { "United States", 1972, "Sunnyvale", 37.368800m, -122.036300m });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Manufacturers_FoundedYear",
                table: "Manufacturers",
                sql: "[FoundedYear] BETWEEN 1850 AND 2100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Manufacturers_Latitude",
                table: "Manufacturers",
                sql: "[Latitude] BETWEEN -90 AND 90");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Manufacturers_Longitude",
                table: "Manufacturers",
                sql: "[Longitude] BETWEEN -180 AND 180");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Manufacturers_FoundedYear",
                table: "Manufacturers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Manufacturers_Latitude",
                table: "Manufacturers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Manufacturers_Longitude",
                table: "Manufacturers");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "Manufacturers");

            migrationBuilder.DropColumn(
                name: "FoundedYear",
                table: "Manufacturers");

            migrationBuilder.DropColumn(
                name: "HeadquartersCity",
                table: "Manufacturers");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Manufacturers");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Manufacturers");
        }
    }
}
