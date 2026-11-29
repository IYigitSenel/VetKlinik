using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Asi
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Uygulama tarihi")]
    public DateTime UygulamaTarihi { get; set; }

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Sonraki aşı tarihi")]
    public DateTime? SonrakiTarih { get; set; }

    public int HayvanId { get; set; }
    public Hayvan? Hayvan { get; set; }
}
