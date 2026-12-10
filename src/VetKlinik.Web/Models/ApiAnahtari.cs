namespace VetKlinik.Web.Models;

// Kullanicinin REST API ve MCP icin kullandigi anahtar.
// Anahtarin kendisi saklanmaz, yalnizca SHA-256 ozeti saklanir (veritabani sizsa bile anahtar ele gecmez).
public class ApiAnahtari
{
    public int Id { get; set; }
    public string KullaniciId { get; set; } = "";
    public string AnahtarOzeti { get; set; } = "";
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}
