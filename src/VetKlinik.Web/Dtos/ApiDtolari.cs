using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Dtos;

// DTO (Data Transfer Object): API'nin disariya verdigi veri sekli.
// Entity'ler dogrudan donulmez; boylece KullaniciId gibi ic alanlar disari sizmaz,
// dongusel iliskiler (Hayvan -> Randevu -> Hayvan) JSON'u bozmaz ve sozlesme sabit kalir.

public record HataDto(string Hata);

public record HizmetDto(int Id, string Ad, int SureDakika, decimal Fiyat);

public record CalismaSaatiDto(DayOfWeek Gun, TimeSpan Baslangic, TimeSpan Bitis);

public record VeterinerDto(int Id, string AdSoyad, string? Uzmanlik, List<string> Hizmetler, List<CalismaSaatiDto> CalismaSaatleri)
{
    public static readonly Expression<Func<Veteriner, VeterinerDto>> Projeksiyon = v => new VeterinerDto(
        v.Id,
        v.AdSoyad,
        v.Uzmanlik,
        v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList(),
        v.MusaitlikSaatleri
            .OrderBy(m => m.Gun)
            .Select(m => new CalismaSaatiDto(m.Gun, m.Baslangic, m.Bitis))
            .ToList());
}

public record UygunVeterinerDto(int VeterinerId, string VeterinerAdi, List<MusaitSaatDto> Saatler);

public record AsiKaydiDto(string Ad, DateTime UygulamaTarihi, DateTime? SonrakiTarih);

public record SonrakiDozDto(string Ad, DateTime Tarih, int KalanGun);

public record AsiTakvimiDto(int HayvanId, string HayvanAdi, string? SahipAdi, List<AsiKaydiDto> Gecmis, List<SonrakiDozDto> SonrakiDozlar);

public record MusaitSaatDto(DateTime Baslangic, DateTime Bitis);

public record RandevuDto(
    int Id,
    DateTime Baslangic,
    DateTime Bitis,
    RandevuDurumu Durum,
    int HayvanId,
    string HayvanAdi,
    int VeterinerId,
    string VeterinerAdi,
    int HizmetId,
    string HizmetAdi,
    bool MuayeneNotuVar,
    decimal Ucret)
{
    // LINQ projeksiyonu: sorgu veritabaninda yalnizca gereken kolonlari ceker
    public static readonly Expression<Func<Randevu, RandevuDto>> Projeksiyon = r => new RandevuDto(
        r.Id,
        r.Baslangic,
        r.Bitis,
        r.Durum,
        r.HayvanId,
        r.Hayvan!.Ad,
        r.VeterinerId,
        r.Veteriner!.AdSoyad,
        r.HizmetId,
        r.Hizmet!.Ad,
        r.MuayeneNotu != null,
        r.Ucret);
}

public class RandevuOlusturDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hayvan id'si girin.")]
    public int HayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner id'si girin.")]
    public int VeterinerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet id'si girin.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }
}

public class RandevuDurumDto
{
    // "Onaylandi" ya da "Reddedildi"
    [Required(ErrorMessage = "Durum zorunludur.")]
    public RandevuDurumu? Durum { get; set; }
}

// ---- Rapor DTO'lari ----

public record HizmetRaporuDto(
    int HizmetId,
    string HizmetAdi,
    int ToplamRandevu,
    int Bekleyen,
    int Onaylanan,
    int Reddedilen,
    decimal OnaylananTutar);

public record VeterinerRaporuDto(
    int VeterinerId,
    string AdSoyad,
    int ToplamRandevu,
    int Bekleyen,
    int Onaylanan,
    int Reddedilen,
    int YazilanNot,
    double OnayOrani);

public record GunlukRandevuDto(DateTime Tarih, int Toplam, int Onaylanan, int Bekleyen, int Reddedilen);

public record YaklasanAsiDto(
    int AsiId,
    string AsiAdi,
    DateTime SonrakiTarih,
    int KalanGun,
    int HayvanId,
    string HayvanAdi,
    string? SahipAdi,
    string? SahipTelefon);
