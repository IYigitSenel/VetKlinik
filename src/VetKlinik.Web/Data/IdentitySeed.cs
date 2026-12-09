using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Data;

public static class IdentitySeed
{
    public const string AdminRolu = "Admin";
    public const string VeterinerRolu = "Veteriner";
    public const string UyeRolu = "Uye";

    // Odev gereksinimi: Admin = ogrencinumarasi@sakarya.edu.tr / Sifre: sau
    private const string AdminEposta = "b251210370@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task BaslatAsync(IServiceProvider services)
    {
        var rolYoneticisi = services.GetRequiredService<RoleManager<IdentityRole>>();
        var kullaniciYoneticisi = services.GetRequiredService<UserManager<IdentityUser>>();

        // Roller yoksa olustur
        foreach (var rol in new[] { AdminRolu, VeterinerRolu, UyeRolu })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
            {
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
            }
        }

        // Admin kullanicisi yoksa olustur
        var admin = await kullaniciYoneticisi.FindByEmailAsync(AdminEposta);
        if (admin == null)
        {
            admin = new IdentityUser
            {
                UserName = AdminEposta,
                Email = AdminEposta,
                EmailConfirmed = true
            };

            var sonuc = await kullaniciYoneticisi.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin kullanicisi olusturulamadi: {hatalar}");
            }
        }

        if (!await kullaniciYoneticisi.IsInRoleAsync(admin, AdminRolu))
        {
            await kullaniciYoneticisi.AddToRoleAsync(admin, AdminRolu);
        }

        await VeterinerHesaplariniOlusturAsync(services, kullaniciYoneticisi);
    }

    // Seed'deki veterinerler icin giris hesabi (Veteriner rolu) acilir ve
    // Veteriner.KullaniciId alanina baglanir. Boylece veteriner kendi randevularini gorur.
    private static readonly (int VeterinerId, string Eposta)[] VeterinerHesaplari =
    {
        (1, "ayse.yilmaz@vetklinik.com"),
        (2, "mehmet.kaya@vetklinik.com")
    };
    private const string VeterinerSifre = "sau";

    private static async Task VeterinerHesaplariniOlusturAsync(IServiceProvider services, UserManager<IdentityUser> kullaniciYoneticisi)
    {
        var db = services.GetRequiredService<KlinikDbContext>();

        foreach (var (veterinerId, eposta) in VeterinerHesaplari)
        {
            var veteriner = await db.Veterinerler.FindAsync(veterinerId);
            if (veteriner == null || veteriner.KullaniciId != null) continue;

            var kullanici = await kullaniciYoneticisi.FindByEmailAsync(eposta);
            if (kullanici == null)
            {
                kullanici = new IdentityUser { UserName = eposta, Email = eposta, EmailConfirmed = true };
                var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, VeterinerSifre);
                if (!sonuc.Succeeded)
                {
                    var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Veteriner kullanicisi olusturulamadi: {hatalar}");
                }
            }

            if (!await kullaniciYoneticisi.IsInRoleAsync(kullanici, VeterinerRolu))
            {
                await kullaniciYoneticisi.AddToRoleAsync(kullanici, VeterinerRolu);
            }

            veteriner.KullaniciId = kullanici.Id;
        }

        await db.SaveChangesAsync();
    }
}
