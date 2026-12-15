using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers.Api;

// LINQ ile üretilen raporlar. Hesaplamaların çoğu veritabanında (SQL'e çevrilerek) yapılır.
[ApiController]
[Route("api/raporlar")]
public class RaporlarApiController : ControllerBase
{
    private readonly KlinikDbContext _db;

    public RaporlarApiController(KlinikDbContext db)
    {
        _db = db;
    }

    // GET api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    // Her hizmetin randevu sayıları ve onaylanan randevulardan elde edilen tutar
    [HttpGet("hizmetler")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<HizmetRaporuDto>>> HizmetRaporu(DateTime? baslangic, DateTime? bitis)
    {
        if (baslangic != null && bitis != null && bitis < baslangic)
            return BadRequest(new HataDto("Bitiş tarihi başlangıçtan önce olamaz."));

        var randevular = TarihFiltresi(_db.Randevular.AsNoTracking(), baslangic, bitis);

        // Her hizmet için alt sorgularla sayım (randevusu olmayan hizmetler de 0 ile listelenir)
        var satirlar = await _db.Hizmetler
            .AsNoTracking()
            .Select(h => new
            {
                h.Id,
                h.Ad,
                Toplam = randevular.Count(r => r.HizmetId == h.Id),
                Bekleyen = randevular.Count(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Bekliyor),
                Onaylanan = randevular.Count(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Onaylandi),
                Reddedilen = randevular.Count(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Reddedildi)
            })
            .ToListAsync();

        // Ciro, randevuda saklanan ücretten hesaplanır. SQLite decimal toplayamadığı için toplama bellekte yapılır.
        var tutarlar = (await randevular
                .Where(r => r.Durum == RandevuDurumu.Onaylandi)
                .Select(r => new { r.HizmetId, r.Ucret })
                .ToListAsync())
            .GroupBy(r => r.HizmetId)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Ucret));

        return satirlar
            .Select(s => new HizmetRaporuDto(s.Id, s.Ad, s.Toplam, s.Bekleyen, s.Onaylanan, s.Reddedilen, tutarlar.GetValueOrDefault(s.Id)))
            .OrderByDescending(s => s.OnaylananTutar)
            .ThenBy(s => s.HizmetAdi)
            .ToList();
    }

    // GET api/raporlar/veterinerler
    // Veteriner bazında randevu dağılımı, yazılan muayene notu sayısı ve onay oranı
    [HttpGet("veterinerler")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<VeterinerRaporuDto>>> VeterinerRaporu(DateTime? baslangic, DateTime? bitis)
    {
        if (baslangic != null && bitis != null && bitis < baslangic)
            return BadRequest(new HataDto("Bitiş tarihi başlangıçtan önce olamaz."));

        var randevular = TarihFiltresi(_db.Randevular.AsNoTracking(), baslangic, bitis);

        var satirlar = await _db.Veterinerler
            .AsNoTracking()
            .Select(v => new
            {
                v.Id,
                v.AdSoyad,
                Toplam = randevular.Count(r => r.VeterinerId == v.Id),
                Bekleyen = randevular.Count(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Bekliyor),
                Onaylanan = randevular.Count(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Onaylandi),
                Reddedilen = randevular.Count(r => r.VeterinerId == v.Id && r.Durum == RandevuDurumu.Reddedildi),
                Not = randevular.Count(r => r.VeterinerId == v.Id && r.MuayeneNotu != null)
            })
            .ToListAsync();

        return satirlar
            .Select(s =>
            {
                var karar = s.Onaylanan + s.Reddedilen;
                var oran = karar == 0 ? 0 : Math.Round(100.0 * s.Onaylanan / karar, 1);
                return new VeterinerRaporuDto(s.Id, s.AdSoyad, s.Toplam, s.Bekleyen, s.Onaylanan, s.Reddedilen, s.Not, oran);
            })
            .OrderByDescending(s => s.ToplamRandevu)
            .ToList();
    }

    // GET api/raporlar/gunluk?baslangic=2026-12-01&bitis=2026-12-31
    // Günlere göre gruplanmış randevu sayıları (GroupBy)
    [HttpGet("gunluk")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<GunlukRandevuDto>>> GunlukRapor(DateTime baslangic, DateTime bitis)
    {
        if (bitis < baslangic)
            return BadRequest(new HataDto("Bitiş tarihi başlangıçtan önce olamaz."));
        if ((bitis - baslangic).TotalDays > 366)
            return BadRequest(new HataDto("En fazla bir yıllık aralık seçilebilir."));

        // Gruplama ve sayım veritabanında yapılır, DTO bellekte oluşturulur
        var gruplar = await TarihFiltresi(_db.Randevular.AsNoTracking(), baslangic, bitis)
            .GroupBy(r => r.Baslangic.Date)
            .Select(g => new
            {
                Tarih = g.Key,
                Toplam = g.Count(),
                Onaylanan = g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                Bekleyen = g.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                Reddedilen = g.Count(r => r.Durum == RandevuDurumu.Reddedildi)
            })
            .ToListAsync();

        return gruplar
            .OrderBy(g => g.Tarih)
            .Select(g => new GunlukRandevuDto(g.Tarih, g.Toplam, g.Onaylanan, g.Bekleyen, g.Reddedilen))
            .ToList();
    }

    // GET api/raporlar/yaklasan-asilar?gun=30
    // Önümüzdeki N gün içinde tekrar aşısı gelen hayvanlar.
    // Üye yalnızca kendi hayvanlarını, Admin ve Veteriner hepsini görür.
    [HttpGet("yaklasan-asilar")]
    [Authorize(Roles = "Admin,Veteriner,Uye")]
    public async Task<ActionResult<List<YaklasanAsiDto>>> YaklasanAsilar(int gun = 30)
    {
        if (gun < 1 || gun > 365)
            return BadRequest(new HataDto("gun 1 ile 365 arasında olmalıdır."));

        var bugun = DateTime.Today;
        var sinir = bugun.AddDays(gun + 1);

        var satirlar = await _db.Hayvanlar
            .AsNoTracking()
            .GorebilecegiHayvanlar(User)
            .SelectMany(h => h.Asilar)
            .Where(a => a.SonrakiTarih != null && a.SonrakiTarih >= bugun && a.SonrakiTarih < sinir)
            .OrderBy(a => a.SonrakiTarih)
            .Select(a => new
            {
                a.Id,
                a.Ad,
                SonrakiTarih = a.SonrakiTarih!.Value,
                a.HayvanId,
                HayvanAdi = a.Hayvan!.Ad,
                SahipAdi = a.Hayvan.Sahip != null ? a.Hayvan.Sahip.AdSoyad : null,
                SahipTelefon = a.Hayvan.Sahip != null ? a.Hayvan.Sahip.Telefon : null
            })
            .ToListAsync();

        return satirlar
            .Select(a => new YaklasanAsiDto(a.Id, a.Ad, a.SonrakiTarih, (a.SonrakiTarih.Date - bugun).Days,
                a.HayvanId, a.HayvanAdi, a.SahipAdi, a.SahipTelefon))
            .ToList();
    }

    private static IQueryable<Randevu> TarihFiltresi(IQueryable<Randevu> sorgu, DateTime? baslangic, DateTime? bitis)
    {
        if (baslangic != null) sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.Date);
        if (bitis != null) sorgu = sorgu.Where(r => r.Baslangic < bitis.Value.Date.AddDays(1));
        return sorgu;
    }
}
