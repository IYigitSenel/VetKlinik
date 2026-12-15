using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

// Veterinerlerin haftalık çalışma saatleri. Randevular yalnızca bu aralıklara alınabilir.
[Authorize(Roles = IdentitySeed.AdminRolu)]
public class MusaitlikController : Controller
{
    private readonly KlinikDbContext _db;

    public MusaitlikController(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(int veterinerId)
    {
        var veteriner = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.MusaitlikSaatleri)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (veteriner == null) return NotFound();

        return View(veteriner);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int veterinerId)
    {
        if (!await VeterinerHazirla(veterinerId)) return NotFound();
        return View("Form", new MusaitlikSaati
        {
            VeterinerId = veterinerId,
            Gun = DayOfWeek.Monday,
            Baslangic = new TimeSpan(9, 0, 0),
            Bitis = new TimeSpan(17, 0, 0)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("VeterinerId,Gun,Baslangic,Bitis")] MusaitlikSaati model)
    {
        if (!await VeterinerHazirla(model.VeterinerId)) return NotFound();

        await Dogrula(model);
        if (!ModelState.IsValid) return View("Form", model);

        _db.MusaitlikSaatleri.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { veterinerId = model.VeterinerId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var saat = await _db.MusaitlikSaatleri.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (saat == null || !await VeterinerHazirla(saat.VeterinerId)) return NotFound();

        return View("Form", saat);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Gun,Baslangic,Bitis")] MusaitlikSaati model)
    {
        var saat = await _db.MusaitlikSaatleri.FindAsync(id);
        if (saat == null || id != model.Id || !await VeterinerHazirla(saat.VeterinerId)) return NotFound();

        // Veteriner formdan değiştirilemez
        model.VeterinerId = saat.VeterinerId;
        await Dogrula(model);
        if (!ModelState.IsValid) return View("Form", model);

        saat.Gun = model.Gun;
        saat.Baslangic = model.Baslangic;
        saat.Bitis = model.Bitis;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { veterinerId = saat.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var saat = await _db.MusaitlikSaatleri.FindAsync(id);
        if (saat == null) return NotFound();

        _db.MusaitlikSaatleri.Remove(saat);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { veterinerId = saat.VeterinerId });
    }

    private async Task<bool> VeterinerHazirla(int veterinerId)
    {
        var veteriner = await _db.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        ViewBag.Veteriner = veteriner;
        return veteriner != null;
    }

    private async Task Dogrula(MusaitlikSaati model)
    {
        var klinik = ((Veteriner)ViewBag.Veteriner).Klinik!;

        if (!Enum.IsDefined(model.Gun))
            ModelState.AddModelError(nameof(model.Gun), "Geçerli bir gün seçin.");

        if (model.Bitis <= model.Baslangic)
            ModelState.AddModelError(nameof(model.Bitis), "Bitiş saati başlangıçtan sonra olmalıdır.");
        else if (model.Baslangic < klinik.AcilisSaati || model.Bitis > klinik.KapanisSaati)
            ModelState.AddModelError(string.Empty,
                $"Saatler klinik çalışma saatleri ({klinik.AcilisSaati:hh\\:mm}-{klinik.KapanisSaati:hh\\:mm}) içinde olmalıdır.");

        // Aynı gün için üst üste binen aralık girilemez (TimeSpan SQLite'ta karşılaştırılamadığı için bellekte)
        var ayniGun = (await _db.MusaitlikSaatleri.AsNoTracking()
                .Where(m => m.VeterinerId == model.VeterinerId && m.Id != model.Id)
                .ToListAsync())
            .Where(m => m.Gun == model.Gun);
        if (ayniGun.Any(m => m.Baslangic < model.Bitis && m.Bitis > model.Baslangic))
            ModelState.AddModelError(string.Empty, "Bu aralık aynı günkü başka bir çalışma saatiyle çakışıyor.");
    }
}
