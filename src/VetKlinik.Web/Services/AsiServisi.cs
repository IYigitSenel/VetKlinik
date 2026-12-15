using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

// Aşı takvimi: REST API ve MCP aynı hesabı kullanır
public interface IAsiServisi
{
    // Kullanıcının görebildiği hayvanlardan id ya da ada göre eşleşenlerin aşı takvimi
    Task<List<AsiTakvimiDto>> TakvimGetirAsync(ClaimsPrincipal kullanici, int? hayvanId = null, string? hayvanAdi = null);
}

public class AsiServisi : IAsiServisi
{
    private readonly KlinikDbContext _db;

    public AsiServisi(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<List<AsiTakvimiDto>> TakvimGetirAsync(ClaimsPrincipal kullanici, int? hayvanId = null, string? hayvanAdi = null)
    {
        var sorgu = _db.Hayvanlar.AsNoTracking().GorebilecegiHayvanlar(kullanici);
        if (hayvanId != null) sorgu = sorgu.Where(h => h.Id == hayvanId);

        var hayvanlar = await sorgu
            .Include(h => h.Sahip)
            .Include(h => h.Asilar)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        // Ad karşılaştırması bellekte yapılır: SQLite Türkçe harflerde büyük/küçük ayrımını doğru yapmaz
        if (!string.IsNullOrWhiteSpace(hayvanAdi))
        {
            var tr = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
            hayvanlar = hayvanlar
                .Where(h => tr.Compare(h.Ad.Trim(), hayvanAdi.Trim(), CompareOptions.IgnoreCase) == 0)
                .ToList();
        }

        var bugun = DateTime.Today;
        return hayvanlar.Select(h => new AsiTakvimiDto(
            h.Id,
            h.Ad,
            h.Sahip?.AdSoyad,
            h.Asilar.OrderByDescending(a => a.UygulamaTarihi)
                .Select(a => new AsiKaydiDto(a.Ad, a.UygulamaTarihi, a.SonrakiTarih))
                .ToList(),
            // Her aşının en son uygulamasındaki sonraki doz; kalan gün eksiyse aşı gecikmiş demektir
            h.Asilar.GroupBy(a => a.Ad)
                .Select(g => g.OrderByDescending(a => a.UygulamaTarihi).First())
                .Where(a => a.SonrakiTarih != null)
                .OrderBy(a => a.SonrakiTarih)
                .Select(a => new SonrakiDozDto(a.Ad, a.SonrakiTarih!.Value, (a.SonrakiTarih!.Value.Date - bugun).Days))
                .ToList()))
            .ToList();
    }
}
