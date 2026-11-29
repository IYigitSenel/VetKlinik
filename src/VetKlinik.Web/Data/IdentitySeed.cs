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
    }
}
