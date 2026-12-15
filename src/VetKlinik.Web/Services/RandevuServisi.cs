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

    public async Task<List<DateTime>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih, int? haricRandevuId = null)
    {
        var sonuc = new List<DateTime>();

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null || !await HizmetiVeriyorMu(veterinerId, hizmetId)) return sonuc;

        var gun = tarih.Date;
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var pencereler = await CalismaPencereleri(veterinerId, gun.DayOfWeek);

        // O gunku dolu randevular (reddedilenler yer kaplamaz)
        var gunSonu = gun.AddDays(1);
        var doluRandevular = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                        && r.Id != haricRandevuId
                        && r.Durum != RandevuDurumu.Reddedildi
                        && r.Baslangic < gunSonu && r.Bitis > gun)
            .ToListAsync();

        var simdi = DateTime.Now;
        foreach (var (acilis, kapanis) in pencereler)
        {
            for (var t = acilis; t + sure <= kapanis; t += TimeSpan.FromMinutes(AdimDakika))
            {
                var baslangic = gun + t;
                var bitis = baslangic + sure;
                if (baslangic <= simdi) continue;
                if (doluRandevular.Any(r => r.Baslangic < bitis && r.Bitis > baslangic)) continue;
                sonuc.Add(baslangic);
            }
        }

        return sonuc.Distinct().OrderBy(s => s).ToList();
    }

    public async Task<List<VeterinerSaatleri>> UygunVeterinerleriGetirAsync(int hizmetId, DateTime tarih)
    {
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .Select(v => new { v.Id, v.AdSoyad })
            .ToListAsync();

        var sonuc = new List<VeterinerSaatleri>();
        foreach (var v in veterinerler)
        {
            var saatler = await MusaitSaatleriGetirAsync(v.Id, hizmetId, tarih);
            if (saatler.Count > 0) sonuc.Add(new VeterinerSaatleri(v.Id, v.AdSoyad, saatler));
        }
        return sonuc;
    }

    public async Task<RandevuSonucu> OlusturAsync(int hayvanId, int veterinerId, int hizmetId, DateTime baslangic)
    {
        var (hata, hizmet, zaman) = await ZamanKontrolAsync(hayvanId, veterinerId, hizmetId, baslangic, null);
        if (hata != null) return hata;

        var randevu = new Randevu
        {
            HayvanId = hayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Baslangic = zaman,
            Bitis = zaman.AddMinutes(hizmet!.SureDakika),
            Ucret = hizmet.Fiyat,
            Durum = RandevuDurumu.Bekliyor
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();
        return RandevuSonucu.Basari(randevu);
    }

    public async Task<RandevuSonucu> GuncelleAsync(int randevuId, int hayvanId, int veterinerId, int hizmetId, DateTime baslangic, bool yonetici)
    {
        var randevu = await _db.Randevular.Include(r => r.MuayeneNotu).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.", RandevuHataTuru.Bulunamadi);

        if (!RandevuKurallari.Duzenlenebilir(randevu, yonetici))
            return RandevuSonucu.Hatali("Bu randevu artık değiştirilemez.", RandevuHataTuru.Cakisma);

        var (hata, hizmet, zaman) = await ZamanKontrolAsync(hayvanId, veterinerId, hizmetId, baslangic, randevuId);
        if (hata != null) return hata;

        // Hizmet degismediyse randevunun alindigi andaki ucret korunur
        if (randevu.HizmetId != hizmetId) randevu.Ucret = hizmet!.Fiyat;

        randevu.HayvanId = hayvanId;
        randevu.VeterinerId = veterinerId;
        randevu.HizmetId = hizmetId;
        randevu.Baslangic = zaman;
        randevu.Bitis = zaman.AddMinutes(hizmet!.SureDakika);
        randevu.Durum = RandevuDurumu.Bekliyor;
        await _db.SaveChangesAsync();
        return RandevuSonucu.Basari(randevu);
    }

    public async Task<RandevuSonucu> SilAsync(int randevuId, bool yonetici)
    {
        var randevu = await _db.Randevular.Include(r => r.MuayeneNotu).FirstOrDefaultAsync(r => r.Id == randevuId);
        if (randevu == null)
            return RandevuSonucu.Hatali("Randevu bulunamadı.", RandevuHataTuru.Bulunamadi);

        if (!RandevuKurallari.Silinebilir(randevu, yonetici))
            return RandevuSonucu.Hatali("Geçmiş ya da muayene notu olan randevu silinemez.", RandevuHataTuru.Cakisma);

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();
        return RandevuSonucu.Basari(randevu);
    }

    private Task<bool> HizmetiVeriyorMu(int veterinerId, int hizmetId) =>
        _db.Veterinerler.AnyAsync(v => v.Id == veterinerId && v.Hizmetler.Any(h => h.Id == hizmetId));

    // Veterinerin o gunku calisma araliklari, kliniğin calisma saatleriyle kesistirilmis olarak.
    // TimeSpan SQLite'ta sorguda karsilastirilamadigi icin once cekilip bellekte islenir.
    private async Task<List<(TimeSpan Acilis, TimeSpan Kapanis)>> CalismaPencereleri(int veterinerId, DayOfWeek gun)
    {
        var klinik = await _db.Veterinerler.AsNoTracking()
            .Where(v => v.Id == veterinerId)
            .Select(v => v.Klinik!)
            .FirstOrDefaultAsync();
        if (klinik == null) return new();

        var saatler = await _db.MusaitlikSaatleri
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId)
            .ToListAsync();

        return saatler
            .Where(m => m.Gun == gun)
            .Select(m => (
                Acilis: m.Baslangic > klinik.AcilisSaati ? m.Baslangic : klinik.AcilisSaati,
                Kapanis: m.Bitis < klinik.KapanisSaati ? m.Bitis : klinik.KapanisSaati))
            .Where(p => p.Acilis < p.Kapanis)
            .ToList();
    }

    // Olusturma ve guncellemede ortak kurallar
    private async Task<(RandevuSonucu? Hata, Hizmet? Hizmet, DateTime Baslangic)> ZamanKontrolAsync(
        int hayvanId, int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId)
    {
        // Saniye ve alt birimler atilir
        baslangic = new DateTime(baslangic.Year, baslangic.Month, baslangic.Day, baslangic.Hour, baslangic.Minute, 0);

        (RandevuSonucu?, Hizmet?, DateTime) Red(string mesaj, RandevuHataTuru tur = RandevuHataTuru.Gecersiz) =>
            (RandevuSonucu.Hatali(mesaj, tur), null, baslangic);

        if (baslangic <= DateTime.Now)
            return Red("Geçmiş bir zamana randevu alınamaz.");

        if (!await _db.Hayvanlar.AnyAsync(h => h.Id == hayvanId))
            return Red("Hayvan bulunamadı.", RandevuHataTuru.Bulunamadi);

        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
            return Red("Hizmet bulunamadı.", RandevuHataTuru.Bulunamadi);

        if (!await _db.Veterinerler.AnyAsync(v => v.Id == veterinerId))
            return Red("Veteriner bulunamadı.", RandevuHataTuru.Bulunamadi);

        if (!await HizmetiVeriyorMu(veterinerId, hizmetId))
            return Red("Bu veteriner seçilen hizmeti sunmuyor.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        // 1) Veteriner o saatte calisiyor ve klinik acik olmali
        var pencereler = await CalismaPencereleri(veterinerId, baslangic.DayOfWeek);
        var calisiyor = bitis.Date == baslangic.Date
                        && pencereler.Any(p => p.Acilis <= baslangic.TimeOfDay && p.Kapanis >= bitis.TimeOfDay);
        if (!calisiyor)
            return Red("Veteriner seçilen gün ve saatte müsait değil.");

        // 2) Cakisma kontrolu: ayni veterinerin (reddedilmemis) randevusuyla ust uste binmemeli
        var veterinerCakisiyor = await _db.Randevular.AnyAsync(r =>
            r.VeterinerId == veterinerId
            && r.Id != haricRandevuId
            && r.Durum != RandevuDurumu.Reddedildi
            && r.Baslangic < bitis && r.Bitis > baslangic);
        if (veterinerCakisiyor)
            return Red("Veterinerin bu saatte başka bir randevusu var.", RandevuHataTuru.Cakisma);

        // 3) Ayni hayvan ayni anda iki yerde olamaz
        var hayvanCakisiyor = await _db.Randevular.AnyAsync(r =>
            r.HayvanId == hayvanId
            && r.Id != haricRandevuId
            && r.Durum != RandevuDurumu.Reddedildi
            && r.Baslangic < bitis && r.Bitis > baslangic);
        if (hayvanCakisiyor)
            return Red("Bu hayvanın aynı saatte başka bir randevusu var.", RandevuHataTuru.Cakisma);

        return (null, hizmet, baslangic);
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
