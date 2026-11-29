using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

// Aşı kayıtlarını Admin ve Veteriner girer. Üye yalnızca kendi hayvanlarının aşılarını görür.
[Authorize(Roles = "Admin,Veteriner,Uye")]
public class AsiController : Controller
{
    private readonly KlinikDbContext _db;

    public AsiController(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int hayvanId)
    {
        var hayvan = await _db.Hayvanlar
            .GorebilecegiHayvanlar(User)
            .Include(h => h.Asilar)
            .FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan == null) return NotFound();

        return View(hayvan);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await _db.Hayvanlar.FindAsync(hayvanId);
        if (hayvan == null) return NotFound();

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new Asi { HayvanId = hayvanId, UygulamaTarihi = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Create([Bind("Ad,UygulamaTarihi,SonrakiTarih,HayvanId")] Asi asi)
    {
        var hayvan = await _db.Hayvanlar.FindAsync(asi.HayvanId);
        if (hayvan == null) return NotFound();

        TarihKontrolu(asi);

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = hayvan.Ad;
            return View(asi);
        }

        _db.Asilar.Add(asi);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { hayvanId = asi.HayvanId });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await _db.Asilar.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        ViewBag.HayvanAdi = asi.Hayvan?.Ad;
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,UygulamaTarihi,SonrakiTarih")] Asi model)
    {
        if (id != model.Id) return NotFound();

        var asi = await _db.Asilar.Include(a => a.Hayvan).FirstOrDefaultAsync(a => a.Id == id);
        if (asi == null) return NotFound();

        TarihKontrolu(model);

        if (!ModelState.IsValid)
        {
            model.HayvanId = asi.HayvanId;
            ViewBag.HayvanAdi = asi.Hayvan?.Ad;
            return View(model);
        }

        asi.Ad = model.Ad;
        asi.UygulamaTarihi = model.UygulamaTarihi;
        asi.SonrakiTarih = model.SonrakiTarih;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { hayvanId = asi.HayvanId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await _db.Asilar.FindAsync(id);
        if (asi == null) return NotFound();

        var hayvanId = asi.HayvanId;
        _db.Asilar.Remove(asi);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { hayvanId });
    }

    private void TarihKontrolu(Asi asi)
    {
        if (asi.SonrakiTarih != null && asi.SonrakiTarih.Value.Date < asi.UygulamaTarihi.Date)
        {
            ModelState.AddModelError(nameof(Asi.SonrakiTarih), "Sonraki aşı tarihi uygulama tarihinden önce olamaz.");
        }
    }
}
