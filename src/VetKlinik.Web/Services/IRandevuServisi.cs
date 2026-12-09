using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// Randevu islemlerinin sonucu: ya basarili (Randevu dolu) ya da hata mesaji dolu
public record RandevuSonucu(bool Basarili, string? Hata, Randevu? Randevu)
{
    public static RandevuSonucu Basari(Randevu r) => new(true, null, r);
    public static RandevuSonucu Hatali(string mesaj) => new(false, mesaj, null);
}

// Randevu is kurallari burada toplanir. Controller (web) ve ileride MCP sunucusu
// ayni servisi kullanir, boylece kurallar tek yerde kalir.
public interface IRandevuServisi
{
    // Belirli gunde, veterinerin hizmet suresine uyan bos baslangic saatlerini dondurur
    Task<List<DateTime>> MusaitSaatleriGetirAsync(int veterinerId, int hizmetId, DateTime tarih);

    // Kurallari kontrol edip randevuyu "Bekliyor" durumunda olusturur
    Task<RandevuSonucu> OlusturAsync(int hayvanId, int veterinerId, int hizmetId, DateTime baslangic);

    // Bekleyen randevuyu Onaylandi ya da Reddedildi yapar
    Task<RandevuSonucu> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum);

    // Onaylanmis randevuya muayene notu yazar (varsa gunceller)
    Task<RandevuSonucu> MuayeneNotuKaydetAsync(int randevuId, string not);
}
