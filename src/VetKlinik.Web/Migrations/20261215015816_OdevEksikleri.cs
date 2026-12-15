using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VetKlinik.Web.Migrations
{
    /// <inheritdoc />
    public partial class OdevEksikleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Ucret",
                table: "Randevular",
                type: "TEXT",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "AcilisSaati",
                table: "Klinikler",
                type: "TEXT",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<TimeSpan>(
                name: "KapanisSaati",
                table: "Klinikler",
                type: "TEXT",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.CreateTable(
                name: "VeterinerHizmet",
                columns: table => new
                {
                    VeterinerId = table.Column<int>(type: "INTEGER", nullable: false),
                    HizmetId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VeterinerHizmet", x => new { x.HizmetId, x.VeterinerId });
                    table.ForeignKey(
                        name: "FK_VeterinerHizmet_Hizmetler_HizmetId",
                        column: x => x.HizmetId,
                        principalTable: "Hizmetler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VeterinerHizmet_Veterinerler_VeterinerId",
                        column: x => x.VeterinerId,
                        principalTable: "Veterinerler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "AcilisSaati", "KapanisSaati" },
                values: new object[] { new TimeSpan(0, 9, 0, 0, 0), new TimeSpan(0, 18, 0, 0, 0) });

            migrationBuilder.InsertData(
                table: "VeterinerHizmet",
                columns: new[] { "HizmetId", "VeterinerId" },
                values: new object[,]
                {
                    { 1, 1 },
                    { 1, 2 },
                    { 2, 1 },
                    { 2, 2 },
                    { 3, 1 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_VeterinerHizmet_VeterinerId",
                table: "VeterinerHizmet",
                column: "VeterinerId");

            // Mevcut randevuların ücreti, o anki hizmet fiyatından doldurulur
            migrationBuilder.Sql(
                "UPDATE Randevular SET Ucret = (SELECT Fiyat FROM Hizmetler WHERE Hizmetler.Id = Randevular.HizmetId);");

            // Sonradan eklenmiş veteriner ve hizmetler eskisi gibi randevuya açık kalsın
            migrationBuilder.Sql(
                "INSERT OR IGNORE INTO VeterinerHizmet (HizmetId, VeterinerId) " +
                "SELECT h.Id, v.Id FROM Hizmetler h JOIN Veterinerler v ON v.KlinikId = h.KlinikId WHERE v.Id > 2 OR h.Id > 3;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VeterinerHizmet");

            migrationBuilder.DropColumn(
                name: "Ucret",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "AcilisSaati",
                table: "Klinikler");

            migrationBuilder.DropColumn(
                name: "KapanisSaati",
                table: "Klinikler");
        }
    }
}
