using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Web.Migrations
{
    /// <inheritdoc />
    public partial class VeterinerAdlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Veterinerler",
                keyColumn: "Id",
                keyValue: 1,
                column: "AdSoyad",
                value: "Dr. Ahmet Onur Bal");

            migrationBuilder.UpdateData(
                table: "Veterinerler",
                keyColumn: "Id",
                keyValue: 2,
                column: "AdSoyad",
                value: "Dr. Yiğit Şenel");

            // Mevcut veritabanındaki veteriner giriş hesaplarının e-postaları da yeni adlara göre değişir
            foreach (var (eski, yeni) in new[]
            {
                ("ayse.yilmaz@vetklinik.com", "ahmet.bal@vetklinik.com"),
                ("mehmet.kaya@vetklinik.com", "yigit.senel@vetklinik.com")
            })
            {
                migrationBuilder.Sql(
                    $"UPDATE AspNetUsers SET UserName = '{yeni}', Email = '{yeni}', " +
                    $"NormalizedUserName = '{yeni.ToUpperInvariant()}', NormalizedEmail = '{yeni.ToUpperInvariant()}' " +
                    $"WHERE Email = '{eski}';");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Veterinerler",
                keyColumn: "Id",
                keyValue: 1,
                column: "AdSoyad",
                value: "Dr. Ayşe Yılmaz");

            migrationBuilder.UpdateData(
                table: "Veterinerler",
                keyColumn: "Id",
                keyValue: 2,
                column: "AdSoyad",
                value: "Dr. Mehmet Kaya");
        }
    }
}
