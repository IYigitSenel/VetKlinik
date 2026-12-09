using System.Security.Claims;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public static class RandevuSorguExtensions
{
    // Admin tüm randevuları, Veteriner yalnızca kendisine ait randevuları,
    // Üye yalnızca kendi hayvanlarının randevularını görür.
    // Başka birinin randevu id'si yazıldığında kayıt bulunamaz (404), böylece IDOR engellenir.
    public static IQueryable<Randevu> GorebilecegiRandevular(this IQueryable<Randevu> sorgu, ClaimsPrincipal kullanici)
    {
        if (kullanici.IsInRole(IdentitySeed.AdminRolu))
        {
            return sorgu;
        }

        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

        if (kullanici.IsInRole(IdentitySeed.VeterinerRolu))
        {
            return sorgu.Where(r => r.Veteriner != null && r.Veteriner.KullaniciId == kullaniciId);
        }

        return sorgu.Where(r => r.Hayvan != null && r.Hayvan.Sahip != null && r.Hayvan.Sahip.KullaniciId == kullaniciId);
    }
}
