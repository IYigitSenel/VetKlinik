using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

// Admin paneli: özet sayılar, onay bekleyen randevular, hizmet bazında ciro ve yönetim bağlantıları
[Authorize(Roles = IdentitySeed.AdminRolu)]
public class AdminController : Controller
{
    private readonly KlinikDbContext _db;

    public AdminController(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var randevular = await _db.Randevular.AsNoTracking()
            .Select(r => new { r.HizmetId, r.Durum, r.Ucret })
            .ToListAsync();
        var hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();

        var model = new AdminPanelViewModel
        {
            Veteriner = await _db.Veterinerler.CountAsync(),
            Hizmet = hizmetler.Count,
            Hayvan = await _db.Hayvanlar.CountAsync(),
            Uye = await _db.Sahipler.CountAsync(),
            Bekleyenler = await _db.Randevular.AsNoTracking()
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .Include(r => r.Hayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .OrderBy(r => r.Baslangic)
                .Take(10)
                .ToListAsync(),
            // Ciro yalnızca onaylanan randevulardan, randevudaki ücretle hesaplanır
            Hizmetler = hizmetler
                .Select(h => new HizmetOzeti(
                    h.Ad,
                    randevular.Count(r => r.HizmetId == h.Id),
                    randevular.Where(r => r.HizmetId == h.Id && r.Durum == RandevuDurumu.Onaylandi).Sum(r => r.Ucret)))
                .ToList()
        };

        return View(model);
    }
}
