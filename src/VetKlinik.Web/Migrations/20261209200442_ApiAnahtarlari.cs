using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Web.Migrations
{
    /// <inheritdoc />
    public partial class ApiAnahtarlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiAnahtarlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    AnahtarOzeti = table.Column<string>(type: "TEXT", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiAnahtarlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiAnahtarlari_AnahtarOzeti",
                table: "ApiAnahtarlari",
                column: "AnahtarOzeti",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApiAnahtarlari_KullaniciId",
                table: "ApiAnahtarlari",
                column: "KullaniciId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiAnahtarlari");
        }
    }
}
