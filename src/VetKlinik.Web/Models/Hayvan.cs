using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Hayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Doğum tarihi")]
    public DateTime DogumTarihi { get; set; }

    [Range(0.1, 200, ErrorMessage = "Kilo 0,1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    [Display(Name = "Sahip")]
    public int? SahipId { get; set; }
    public Sahip? Sahip { get; set; }

    public List<Asi> Asilar { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}
