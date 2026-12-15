using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class MusaitlikSaati
{
    public int Id { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    public TimeSpan Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    public TimeSpan Bitis { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }
}
