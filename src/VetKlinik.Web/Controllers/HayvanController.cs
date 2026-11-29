using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Controllers;

// Admin ve Veteriner tüm hayvanları görür, Üye yalnızca kendi hayvanlarını görür.
// Ekleme, düzenleme ve silme yalnızca Admin ve Üye içindir (Veteriner salt okunur).
[Authorize(Roles = "Admin,Veteriner,Uye")]
public class HayvanController : Controller
{
    private readonly KlinikDbContext _db;

    public HayvanController(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var hayvanlar = await _db.Hayvanlar
            .GorebilecegiHayvanlar(User)
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(hayvanlar);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Create()
    {
        await SahipListesiHazirla();
        return View(new Hayvan { DogumTarihi = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] Hayvan hayvan)
    {
        var sahipId = await SahipIdBelirle(hayvan.SahipId);
        if (sahipId == null)
        {
            ModelState.AddModelError(nameof(Hayvan.SahipId), "Geçerli bir sahip seçin.");
        }

        GelecekTarihKontrolu(hayvan.DogumTarihi);

        if (!ModelState.IsValid)
        {
            await SahipListesiHazirla();
            return View(hayvan);
        }

        hayvan.SahipId = sahipId;
        _db.Hayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Edit(int id)
    {
        // Üye başkasının hayvanının id'sini yazarsa kayıt bulunamaz (404)
        var hayvan = await _db.Hayvanlar.GorebilecegiHayvanlar(User).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        await SahipListesiHazirla();
        return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo,SahipId")] Hayvan model)
    {
        if (id != model.Id) return NotFound();

        var hayvan = await _db.Hayvanlar.GorebilecegiHayvanlar(User).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        // Sahibi yalnızca Admin değiştirebilir, Üye formdaki SahipId'yi değiştirse bile yok sayılır
        int? yeniSahipId = hayvan.SahipId;
        if (User.IsInRole(IdentitySeed.AdminRolu))
        {
            yeniSahipId = await SahipIdBelirle(model.SahipId);
            if (yeniSahipId == null)
            {
                ModelState.AddModelError(nameof(Hayvan.SahipId), "Geçerli bir sahip seçin.");
            }
        }

        GelecekTarihKontrolu(model.DogumTarihi);

        if (!ModelState.IsValid)
        {
            await SahipListesiHazirla();
            return View(model);
        }

        hayvan.Ad = model.Ad;
        hayvan.Tur = model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;
        hayvan.SahipId = yeniSahipId;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _db.Hayvanlar.GorebilecegiHayvanlar(User).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan == null) return NotFound();

        _db.Hayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // Admin sahibi listeden seçer. Üye için sahip, giriş yapan kullanıcının kendi kaydıdır
    // ve formdan gelen değer güvenilmez olduğu için kullanılmaz.
    private async Task<int?> SahipIdBelirle(int? formdanGelenSahipId)
    {
        if (User.IsInRole(IdentitySeed.AdminRolu))
        {
            if (formdanGelenSahipId != null && await _db.Sahipler.AnyAsync(s => s.Id == formdanGelenSahipId))
            {
                return formdanGelenSahipId;
            }
            return null;
        }

        var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _db.Sahipler
            .Where(s => s.KullaniciId == kullaniciId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync();
    }

    private void GelecekTarihKontrolu(DateTime dogumTarihi)
    {
        if (dogumTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(Hayvan.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
        }
    }

    private async Task SahipListesiHazirla()
    {
        if (User.IsInRole(IdentitySeed.AdminRolu))
        {
            ViewBag.Sahipler = new SelectList(await _db.Sahipler.OrderBy(s => s.AdSoyad).ToListAsync(), "Id", "AdSoyad");
        }
    }
}
