using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

// Admin paneli: yalnızca Admin rolü hizmetleri yönetebilir
[Authorize(Roles = IdentitySeed.AdminRolu)]
public class HizmetController : Controller
{
    private readonly KlinikDbContext _db;

    public HizmetController(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _db.Hizmetler.Include(h => h.Klinik).OrderBy(h => h.Ad).ToListAsync();
        return View(hizmetler);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await KlinikListesiHazirla();
        return View(new Hizmet { SureDakika = 30 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,SureDakika,Fiyat,KlinikId")] Hizmet hizmet)
    {
        await KlinikKontrolEt(hizmet.KlinikId);

        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla();
            return View(hizmet);
        }

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        await KlinikListesiHazirla();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,SureDakika,Fiyat,KlinikId")] Hizmet model)
    {
        if (id != model.Id) return NotFound();

        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        await KlinikKontrolEt(model.KlinikId);

        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla();
            return View(model);
        }

        hizmet.Ad = model.Ad;
        hizmet.SureDakika = model.SureDakika;
        hizmet.Fiyat = model.Fiyat;
        hizmet.KlinikId = model.KlinikId;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        try
        {
            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Bu hizmete bağlı randevu varsa silinemez
            TempData["Hata"] = "Bu hizmete bağlı randevular olduğu için silinemez.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikKontrolEt(int klinikId)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == klinikId))
        {
            ModelState.AddModelError(nameof(Hizmet.KlinikId), "Geçerli bir klinik seçin.");
        }
    }

    private async Task KlinikListesiHazirla()
    {
        ViewBag.Klinikler = new SelectList(await _db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
    }
}
