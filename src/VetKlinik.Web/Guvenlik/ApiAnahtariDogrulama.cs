using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Web.Data;

namespace VetKlinik.Web.Guvenlik;

public static class ApiAnahtariYardimci
{
    public const string Sema = "ApiAnahtari";
    public const string KarmaSema = "CerezVeyaApiAnahtari";
    private const string Onek = "vk_";

    // 32 rastgele bayt -> tahmin edilemez anahtar. Kullaniciya yalnizca bir kez gosterilir.
    public static string YeniAnahtarUret() =>
        Onek + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    public static string OzetAl(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    // "Authorization: Bearer vk_..." basligindan anahtari okur
    public static string? BasliktanAnahtar(HttpRequest istek)
    {
        var baslik = istek.Headers.Authorization.ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return null;
        var anahtar = baslik["Bearer ".Length..].Trim();
        return anahtar.StartsWith(Onek, StringComparison.Ordinal) ? anahtar : null;
    }
}

// "Authorization: Bearer vk_..." basligi ile gelen istegi, anahtarin sahibi olan kullanici olarak tanir.
// Kullanicinin rolleri (Admin/Veteriner/Uye) de eklenir, boylece [Authorize(Roles=...)] aynen calisir.
public class ApiAnahtariHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly KlinikDbContext _db;
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly IUserClaimsPrincipalFactory<IdentityUser> _principalFabrikasi;

    public ApiAnahtariHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        KlinikDbContext db,
        UserManager<IdentityUser> kullaniciYoneticisi,
        IUserClaimsPrincipalFactory<IdentityUser> principalFabrikasi)
        : base(options, logger, encoder)
    {
        _db = db;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _principalFabrikasi = principalFabrikasi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var anahtar = ApiAnahtariYardimci.BasliktanAnahtar(Request);
        if (anahtar == null) return AuthenticateResult.NoResult();

        var ozet = ApiAnahtariYardimci.OzetAl(anahtar);
        var kayit = await _db.ApiAnahtarlari.AsNoTracking().FirstOrDefaultAsync(a => a.AnahtarOzeti == ozet);
        if (kayit == null) return AuthenticateResult.Fail("Geçersiz API anahtarı.");

        var kullanici = await _kullaniciYoneticisi.FindByIdAsync(kayit.KullaniciId);
        if (kullanici == null) return AuthenticateResult.Fail("Anahtarın sahibi bulunamadı.");

        var principal = await _principalFabrikasi.CreateAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}
