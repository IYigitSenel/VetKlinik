using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = "";

    [StringLength(100, ErrorMessage = "Uzmanlık en fazla 100 karakter olabilir.")]
    [Display(Name = "Uzmanlık")]
    public string? Uzmanlik { get; set; }

    // Identity kullanicisi ile baglanti (Veteriner rolu icin)
    public string? KullaniciId { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public List<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
