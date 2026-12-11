using VetKlinik.Web.Models;

namespace VetKlinik.Web.ViewModels;

// Ana sayfada gösterilen veriler. Özet sayılar giriş yapan kullanıcının rolüne göre doldurulur;
// ilgisiz olanlar null kalır ve sayfada gösterilmez.
public class AnaSayfaViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();

    public int? BekleyenRandevu { get; set; }
    public int? BugunkuRandevu { get; set; }
    public int? HayvanSayisi { get; set; }
    public DateTime? SonrakiRandevu { get; set; }
    public int? YaklasanAsi { get; set; }

    private static readonly string[] GunAdlari =
        { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };

    // Veterinerin çalıştığı günler, pazartesiden başlayarak
    public static string CalismaGunleri(Veteriner v) =>
        string.Join(", ", v.MusaitlikSaatleri
            .Select(m => m.Gun)
            .Distinct()
            .OrderBy(g => ((int)g + 6) % 7)
            .Select(g => GunAdlari[(int)g]));
}
