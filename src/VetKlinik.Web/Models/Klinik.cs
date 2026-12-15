using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Klinik adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(200, ErrorMessage = "Adres en fazla 200 karakter olabilir.")]
    public string Adres { get; set; } = "";

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    public string Telefon { get; set; } = "";

    // Kliniğin çalışma saatleri: randevular bu aralığın dışına taşamaz
    [Display(Name = "Açılış saati")]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    public TimeSpan AcilisSaati { get; set; }

    [Display(Name = "Kapanış saati")]
    [DisplayFormat(DataFormatString = "{0:hh\\:mm}", ApplyFormatInEditMode = true)]
    public TimeSpan KapanisSaati { get; set; }

    public List<Veteriner> Veterinerler { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
}
