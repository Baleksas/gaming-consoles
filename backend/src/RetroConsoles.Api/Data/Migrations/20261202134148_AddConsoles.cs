using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RetroConsoles.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConsoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Consoles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReleaseYear = table.Column<int>(type: "int", nullable: false),
                    UnitsSold = table.Column<long>(type: "bigint", nullable: false),
                    ManufacturerId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Consoles", x => x.Id);
                    table.CheckConstraint("CK_Consoles_ReleaseYear", "[ReleaseYear] BETWEEN 1850 AND 2100");
                    table.CheckConstraint("CK_Consoles_UnitsSold", "[UnitsSold] >= 0");
                    table.ForeignKey(
                        name: "FK_Consoles_Manufacturers_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "Manufacturers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Consoles",
                columns: new[] { "Id", "ManufacturerId", "Name", "ReleaseYear", "UnitsSold" },
                values: new object[,]
                {
                    { 1, 1, "NES", 1983, 61910000L },
                    { 2, 1, "SNES", 1990, 49100000L },
                    { 3, 2, "Mega Drive", 1988, 30750000L },
                    { 4, 2, "Dreamcast", 1998, 9130000L },
                    { 5, 3, "PlayStation", 1994, 102490000L },
                    { 6, 4, "Atari 2600", 1977, 30000000L }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Consoles_ManufacturerId_Name",
                table: "Consoles",
                columns: new[] { "ManufacturerId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Consoles");
        }
    }
}
