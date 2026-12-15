namespace VetKlinik.Web.Models;

public class Randevu
{
    public int Id { get; set; }
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Randevu alındığı andaki hizmet ücreti; fiyat sonradan değişse de eski kayıt değişmez
    public decimal Ucret { get; set; }

    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    public MuayeneNotu? MuayeneNotu { get; set; }
}
