namespace VetKlinik.Web.Models;

// Veteriner - Hizmet çoktan çoğa ilişkisinin ara tablosu: hangi hekim hangi hizmeti veriyor
public class VeterinerHizmet
{
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
}
