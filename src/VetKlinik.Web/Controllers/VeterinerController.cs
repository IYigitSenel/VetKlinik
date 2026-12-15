using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

// Admin paneli: yalnızca Admin rolü veterinerleri yönetebilir
[Authorize(Roles = IdentitySeed.AdminRolu)]
public class VeterinerController : Controller
{
    private readonly KlinikDbContext _db;

    public VeterinerController(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var veterinerler = await _db.Veterinerler.Include(v => v.Klinik).Include(v => v.Hizmetler).OrderBy(v => v.AdSoyad).ToListAsync();
        return View(veterinerler);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await KlinikListesiHazirla();
        return View(new Veteriner());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("AdSoyad,Uzmanlik,KlinikId")] Veteriner veteriner, List<int> hizmetIds)
    {
        await KlinikKontrolEt(veteriner.KlinikId);

        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla();
            ViewBag.SeciliHizmetler = hizmetIds;
            return View(veteriner);
        }

        veteriner.Hizmetler = await SeciliHizmetleriGetir(hizmetIds, veteriner.KlinikId);
        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        await KlinikListesiHazirla();
        ViewBag.SeciliHizmetler = veteriner.Hizmetler.Select(h => h.Id).ToList();
        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,AdSoyad,Uzmanlik,KlinikId")] Veteriner model, List<int> hizmetIds)
    {
        if (id != model.Id) return NotFound();

        var veteriner = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null) return NotFound();

        await KlinikKontrolEt(model.KlinikId);

        if (!ModelState.IsValid)
        {
            await KlinikListesiHazirla();
            ViewBag.SeciliHizmetler = hizmetIds;
            return View(model);
        }

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.Uzmanlik = model.Uzmanlik;
        veteriner.KlinikId = model.KlinikId;
        veteriner.Hizmetler.Clear();
        veteriner.Hizmetler.AddRange(await SeciliHizmetleriGetir(hizmetIds, model.KlinikId));
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _db.Veterinerler.FindAsync(id);
        if (veteriner == null) return NotFound();

        try
        {
            _db.Veterinerler.Remove(veteriner);
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Bu veterinere bağlı randevu varsa silinemez
            TempData["Hata"] = "Bu veterinerin randevuları olduğu için silinemez.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikKontrolEt(int klinikId)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == klinikId))
        {
            ModelState.AddModelError(nameof(Veteriner.KlinikId), "Geçerli bir klinik seçin.");
        }
    }

    // Yalnızca veterinerin kliniğine ait hizmetler seçilebilir
    private Task<List<Hizmet>> SeciliHizmetleriGetir(List<int> hizmetIds, int klinikId) =>
        _db.Hizmetler.Where(h => hizmetIds.Contains(h.Id) && h.KlinikId == klinikId).ToListAsync();

    private async Task KlinikListesiHazirla()
    {
        ViewBag.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(await _db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
    }
}
