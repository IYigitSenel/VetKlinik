using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    public string Ad { get; set; } = "";

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "Fiyat 0 ile 100000 arasında olmalıdır.")]
    [Display(Name = "Fiyat (TL)")]
    public decimal Fiyat { get; set; }

    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    public List<Veteriner> Veterinerler { get; set; } = new();
}
