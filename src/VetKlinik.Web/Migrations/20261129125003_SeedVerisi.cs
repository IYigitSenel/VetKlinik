using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VetKlinik.Web.Migrations
{
    /// <inheritdoc />
    public partial class SeedVerisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Klinikler",
                columns: new[] { "Id", "Ad", "Adres", "Telefon" },
                values: new object[] { 1, "Pati Veteriner Kliniği", "Serdivan, Sakarya", "0264 000 00 00" });

            migrationBuilder.InsertData(
                table: "Hizmetler",
                columns: new[] { "Id", "Ad", "Fiyat", "KlinikId", "SureDakika" },
                values: new object[,]
                {
                    { 1, "Genel muayene", 400m, 1, 30 },
                    { 2, "Aşı uygulaması", 250m, 1, 15 },
                    { 3, "Tırnak ve tüy bakımı", 300m, 1, 45 }
                });

            migrationBuilder.InsertData(
                table: "Veterinerler",
                columns: new[] { "Id", "AdSoyad", "KlinikId", "KullaniciId", "Uzmanlik" },
                values: new object[,]
                {
                    { 1, "Dr. Ayşe Yılmaz", 1, null, "Kedi ve köpek hastalıkları" },
                    { 2, "Dr. Mehmet Kaya", 1, null, "Cerrahi" }
                });

            migrationBuilder.InsertData(
                table: "MusaitlikSaatleri",
                columns: new[] { "Id", "Baslangic", "Bitis", "Gun", "VeterinerId" },
                values: new object[,]
                {
                    { 1, new TimeSpan(0, 9, 0, 0, 0), new TimeSpan(0, 17, 0, 0, 0), 1, 1 },
                    { 2, new TimeSpan(0, 10, 0, 0, 0), new TimeSpan(0, 18, 0, 0, 0), 2, 2 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Hizmetler",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "MusaitlikSaatleri",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "MusaitlikSaatleri",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Veterinerler",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Veterinerler",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Klinikler",
                keyColumn: "Id",
                keyValue: 1);
        }
    }
}
