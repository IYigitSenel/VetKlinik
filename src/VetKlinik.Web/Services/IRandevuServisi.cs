using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// Hatanin turu: API bunu HTTP durum koduna cevirir (400 / 404 / 409)
public enum RandevuHataTuru
{
    Yok,
    Gecersiz,    // istek kurallara uymuyor -> 400
    Bulunamadi,  // kayit yok -> 404
    Cakisma      // saat dolu ya da durum uygun degil -> 409
}

// Randevu islemlerinin sonucu: ya basarili (Randevu dolu) ya da hata mesaji dolu
public record RandevuSonucu(bool Basarili, string? Hata, Randevu? Randevu, RandevuHataTuru HataTuru)
{
    public static RandevuSonucu Basari(Randevu r) => new(true, null, r, RandevuHataTuru.Yok);
    public static RandevuSonucu Hatali(string mesaj, RandevuHataTuru tur = RandevuHataTuru.Gecersiz) => new(false, mesaj, null, tur);
}

// Bir veterinerin belirli gundeki bos saatleri
public record VeterinerSaatleri(int VeterinerId, string VeterinerAdi, List<DateTime> Saatler);

// Randevu is kurallari burada toplanir. Web sayfalari, REST API ve MCP sunucusu
// ayni servisi kullanir, boylece kurallar tek yerde kalir.
public interface IRandevuServisi
{
    // Belirli gunde, veterinerin hizmet suresine uyan bos baslangic saatlerini dondurur.
    // haricRandevuId: duzenlenen randevunun kendi saati dolu sayilmasin diye
    Task<List<DateTime>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih, int? haricRandevuId = null);

    // Hizmeti veren ve o gun bos saati olan tum veterinerler
    Task<List<VeterinerSaatleri>> UygunVeterinerleriGetirAsync(int hizmetId, DateTime tarih);

    // Kurallari kontrol edip randevuyu "Bekliyor" durumunda olusturur
    Task<RandevuSonucu> OlusturAsync(int hayvanId, int veterinerId, int hizmetId, DateTime baslangic);

    // Randevuyu degistirir; degisen randevu yeniden onay bekler. yonetici: Admin mi?
    Task<RandevuSonucu> GuncelleAsync(int randevuId, int hayvanId, int veterinerId, int hizmetId, DateTime baslangic, bool yonetici);

    // Randevuyu siler (iptal). yonetici: Admin mi?
    Task<RandevuSonucu> SilAsync(int randevuId, bool yonetici);

    // Bekleyen randevuyu Onaylandi ya da Reddedildi yapar
    Task<RandevuSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum);

    // Onaylanmis randevuya muayene notu yazar (varsa gunceller)
    Task<RandevuSonucu> MuayeneNotuKaydetAsync(int randevuId, string not);
}
