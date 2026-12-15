using VetKlinik.Web.Models;

namespace VetKlinik.Web.ViewModels;

public record HizmetOzeti(string Ad, int Randevu, decimal Ciro);

public class AdminPanelViewModel
{
    public int Veteriner { get; set; }
    public int Hizmet { get; set; }
    public int Hayvan { get; set; }
    public int Uye { get; set; }
    public List<Randevu> Bekleyenler { get; set; } = new();
    public List<HizmetOzeti> Hizmetler { get; set; } = new();
}
