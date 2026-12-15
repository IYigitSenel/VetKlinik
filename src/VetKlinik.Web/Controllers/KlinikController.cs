using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

// Uygulama tek klinik üzerinde çalışır (ödev buna izin veriyor): Admin bilgileri ve çalışma saatlerini düzenler.
[Authorize(Roles = IdentitySeed.AdminRolu)]
public class KlinikController : Controller
{
    private readonly KlinikDbContext _db;

    public KlinikController(KlinikDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Edit()
    {
        var klinik = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync();
        if (klinik == null) return NotFound();
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([Bind("Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik model)
    {
        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
        if (klinik == null) return NotFound();

        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılıştan sonra olmalıdır.");
        if (!ModelState.IsValid) return View(model);

        klinik.Ad = model.Ad;
        klinik.Adres = model.Adres;
        klinik.Telefon = model.Telefon;
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;
        await _db.SaveChangesAsync();
        TempData["Bilgi"] = "Klinik bilgileri kaydedildi.";
        return RedirectToAction(nameof(Edit));
    }
}
