using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public class RandevuServisi : IRandevuServisi
{
    // Musait saat listesi 15 dakikalik adimlarla uretilir
    private const int AdimDakika = 15;

    private readonly KlinikDbContext _db;

    public RandevuServisi(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<List<DateTime>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih)
    {
        var sonuc = new List<DateTime>();

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        var veteriner = await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hizmet == null || veteriner == null || hizmet.KlinikId != veteriner.KlinikId) return sonuc;

        var gun = tarih.Date;
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

        // TimeSpan SQLite'ta sorguda karsilastirilamadigi icin once cekilip bellekte islenir
        var pencereler = (await _db.MusaitlikSaatleri
                .AsNoTracking()
                .Where(m => m.VeterinerId == veterinerId)
                .ToListAsync())
            .Where(m => m.Gun == gun.DayOfWeek)
            .ToList();

        // O gunku dolu randevular (reddedilenler yer kaplamaz)
        var gunSonu = gun.AddDays(1);
        var doluRandevular = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                        && r.Durum != RandevuDurumu.Reddedildi
                        && r.Baslangic < gunSonu && r.Bitis > gun)
            .ToListAsync();

        var simdi = DateTime.Now;
        foreach (var pencere in pencereler)
        {
            for (var t = pencere.Baslangic; t + sure <= pencere.Bitis; t += TimeSpan.FromMinutes(AdimDakika))
            {
                var baslangic = gun + t;
                var bitis = baslangic + sure;
                if (baslangic <= simdi) continue;
                if (doluRandevular.Any(r => r.Baslangic < bitis && r.Bitis > baslangic)) continue;
                sonuc.Add(baslangic);
            }
        }

        return sonuc.OrderBy(s => s).ToList();
    }

    public async Task<RandevuSonucu> OlusturAsync(int hayvanId, int veterinerId, int hizmetId, DateTime baslangic)
    {
        // Saniye ve alt birimler atilir
        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);

        if (baslangic <= DateTime.Now)
            return RandevuSonucu.Hatali("Geçmiş bir zamana randevu alınamaz.");

        if (!await _db.Hayvanlar.AnyAsync(h => h.Id == hayvanId))
            return RandevuSonucu.Hatali("Hayvan bulunamadı.", RandevuHataTuru.Bulunamadi);

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
            return RandevuSonucu.Hatali("Hizmet bulunamadı.", RandevuHataTuru.Bulunamadi);

        var veteriner = await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null)
            return RandevuSonucu.Hatali("Veteriner bulunamadı.", RandevuHataTuru.Bulunamadi);

        if (veteriner.KlinikId != hizmet.KlinikId)
            return RandevuSonucu.Hatali("Bu veteriner seçilen hizmeti sunmuyor.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        // 1) Veterinerin o gun ve saatte calisiyor olmasi gerekir
        var pencereler = (await _db.MusaitlikSaatleri
                .AsNoTracking()
                .Where(m => m.VeterinerId == veterinerId)
                .ToListAsync())
            .Where(m => m.Gun == baslangic.DayOfWeek)
            .ToList();

        var calisiyor = pencereler.Any(m => m.Baslangic <= baslangic.TimeOfDay
                                            && m.Bitis >= bitis.TimeOfDay
                                            && bitis.Date == baslangic.Date);
        if (!calisiyor)
            return RandevuSonucu.Hatali("Veteriner seçilen gün ve saatte müsait değil.");

        // 2) Cakisma kontrolu: ayni veterinerin (reddedilmemis) randevusuyla ust uste binmemeli
        var veterinerCakisiyor = await _db.Randevular.AnyAsync(r =>
            r.VeterinerId == veterinerId
            && r.Durum != RandevuDurumu.Reddedildi
            && r.Baslangic < bitis && r.Bitis > baslangic);
        if (veterinerCakisiyor)
            return RandevuSonucu.Hatali("Veterinerin bu saatte başka bir randevusu var.", RandevuHataTuru.Cakisma);

        // 3) Ayni hayvan ayni anda iki yerde olamaz
        var hayvanCakisiyor = await _db.Randevular.AnyAsync(r =>
            r.HayvanId == hayvanId
            && r.Durum != RandevuDurumu.Reddedildi
            && r.Baslangic < bitis && r.Bitis > baslangic);
        if (hayvanCakisiyor)
            return RandevuSonucu.Hatali("Bu hayvanın aynı saatte başka bir randevusu var.", RandevuHataTuru.Cakisma);

        var randevu = new Randevu
        {
            HayvanId = hayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Baslangic = baslangic,
            Bitis = bitis,
            Durum = RandevuDurumu.Bekliyor
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return RandevuSonucu.Basari(randevu);
    }

    public async Task<RandevuSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum)
    {
        if (yeniDurum == RandevuDurumu.Bekliyor)
            return RandevuSonucu.Hatali("Randevu tekrar beklemeye alınamaz.");

        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.", RandevuHataTuru.Bulunamadi);

        // Karar bir kez verilir: onaylanan ya da reddedilen randevu tekrar degistirilemez
        if (randevu.Durum != RandevuDurumu.Bekliyor)
            return RandevuSonucu.Hatali("Yalnızca bekleyen randevular onaylanabilir veya reddedilebilir.", RandevuHataTuru.Cakisma);

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return RandevuSonucu.Basari(randevu);
    }

    public async Task<RandevuSonucu> MuayeneNotuKaydetAsync(int randevuId, string not)
    {
        not = (not ?? "").Trim();
        if (not.Length == 0)
            return RandevuSonucu.Hatali("Muayene notu boş olamaz.");
        if (not.Length > 2000)
            return RandevuSonucu.Hatali("Muayene notu en fazla 2000 karakter olabilir.");

        var randevu = await _db.Randevular
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.", RandevuHataTuru.Bulunamadi);

        if (randevu.Durum != RandevuDurumu.Onaylandi)
            return RandevuSonucu.Hatali("Muayene notu yalnızca onaylanmış randevulara yazılabilir.", RandevuHataTuru.Cakisma);

        // Her randevunun en fazla bir notu vardir (1-1 iliski): varsa guncellenir
        if (randevu.MuayeneNotu == null)
        {
            randevu.MuayeneNotu = new MuayeneNotu { Not = not, Tarih = DateTime.Now };
        }
        else
        {
            randevu.MuayeneNotu.Not = not;
            randevu.MuayeneNotu.Tarih = DateTime.Now;
        }

        await _db.SaveChangesAsync();
        return RandevuSonucu.Basari(randevu);
    }
}
