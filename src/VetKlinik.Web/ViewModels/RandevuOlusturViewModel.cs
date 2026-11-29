using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

public class RandevuOlusturViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Hayvan seçin.")]
    [Display(Name = "Hayvan")]
    public int HayvanId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat zorunludur.")]
    [DataType(DataType.DateTime)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-ddTHH:mm}", ApplyFormatInEditMode = true)]
    [Display(Name = "Tarih ve saat")]
    public DateTime? Baslangic { get; set; }
}
