using System.Security.Claims;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public static class HayvanSorguExtensions
{
    // Admin ve Veteriner tüm hayvanları görür. Üye yalnızca kendi hayvanlarını görür.
    // Adres çubuğunda id değiştirerek başkasının hayvanına ulaşma (IDOR) bu sorguyla engellenir.
    public static IQueryable<Hayvan> GorebilecegiHayvanlar(this IQueryable<Hayvan> sorgu, ClaimsPrincipal kullanici)
    {
        if (kullanici.IsInRole(IdentitySeed.AdminRolu) || kullanici.IsInRole(IdentitySeed.VeterinerRolu))
        {
            return sorgu;
        }

        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
        return sorgu.Where(h => h.Sahip != null && h.Sahip.KullaniciId == kullaniciId);
    }
}
