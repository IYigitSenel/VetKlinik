namespace VetKlinik.Web.Models;

// Durumun ekranda nasıl görüneceği tek yerde tanımlanır
public static class RandevuDurumuExtensions
{
    public static string Metin(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        _ => "Bekliyor"
    };

    public static string RozetSinifi(this RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Onaylandi => "bg-success",
        RandevuDurumu.Reddedildi => "bg-danger",
        _ => "bg-warning text-dark"
    };
}
