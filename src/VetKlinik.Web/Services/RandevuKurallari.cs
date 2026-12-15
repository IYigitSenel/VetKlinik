using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// "Bu randevu degistirilebilir / silinebilir mi?" sorusunun tek cevabi.
// Hem servis (kurali uygular) hem gorunumler (butonu gosterir) kullanir.
public static class RandevuKurallari
{
    // Muayene notu yazilmis randevu gecmis kayittir, degistirilmez.
    // Uye yalnizca bekleyen randevusunu duzenler; Admin onaylanmis/reddedilmis olani da duzenleyebilir.
    public static bool Duzenlenebilir(Randevu r, bool yonetici) =>
        r.MuayeneNotu == null && (yonetici || r.Durum == RandevuDurumu.Bekliyor);

    // Admin her randevuyu siler. Uye, muayene notu olmayan randevusunu iptal edebilir;
    // gecmisteki onayli randevu kayit olarak kalir.
    public static bool Silinebilir(Randevu r, bool yonetici) =>
        yonetici || (r.MuayeneNotu == null && !(r.Durum == RandevuDurumu.Onaylandi && r.Baslangic <= DateTime.Now));
}
