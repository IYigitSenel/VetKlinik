using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

// Admin hepsini, Veteriner kendi randevularını, Üye kendi hayvanlarının randevularını görür.
// Randevuyu yalnızca Admin ve Üye oluşturur.
[Authorize(Roles = "Admin,Veteriner,Uye")]
public class RandevuController : Controller
{
    private readonly KlinikDbContext _db;
    private readonly IRandevuServisi _servis;

    public RandevuController(KlinikDbContext db, IRandevuServisi servis)
    {
        _db = db;
        _servis = servis;
    }

    public async Task<IActionResult> Index()
    {
        var randevular = await _db.Randevular
            .GorebilecegiRandevular(User)
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
        return View(randevular);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _db.Randevular
            .GorebilecegiRandevular(User)
            .Include(r => r.Hayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null) return NotFound();

        return View(randevu);
    }

    // Veteriner yalnızca kendi randevusunu, Admin herhangi bir randevuyu onaylar/reddeder
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public Task<IActionResult> Onayla(int id) => DurumDegistir(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public Task<IActionResult> Reddet(int id) => DurumDegistir(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.");

    // Muayene notunu yalnızca randevunun kendi veterineri yazar
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> MuayeneNotu(int id, string? not)
    {
        if (!await _db.Randevular.GorebilecegiRandevular(User).AnyAsync(r => r.Id == id))
        {
            return NotFound();
        }

        var sonuc = await _servis.MuayeneNotuKaydetAsync(id, not ?? "");
        if (sonuc.Basarili)
        {
            TempData["Bilgi"] = "Muayene notu kaydedildi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
            TempData["NotTaslak"] = not;
        }
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu durum, string basariMesaji)
    {
        // Veteriner için sorgu yalnızca kendi randevularını döndürür; başkasınınki 404 olur
        if (!await _db.Randevular.GorebilecegiRandevular(User).AnyAsync(r => r.Id == id))
        {
            return NotFound();
        }

        var sonuc = await _servis.DurumDegistirAsync(id, durum);
        if (sonuc.Basarili)
        {
            TempData["Bilgi"] = basariMesaji;
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Create()
    {
        await ListeleriHazirla();
        return View(new RandevuOlusturViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        // Üye yalnızca kendi hayvanına randevu alabilir (başkasının id'si gelirse 404)
        if (model.HayvanId > 0 && !await _db.Hayvanlar.GorebilecegiHayvanlar(User).AnyAsync(h => h.Id == model.HayvanId))
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _servis.OlusturAsync(model.HayvanId, model.VeterinerId, model.HizmetId, model.Baslangic!.Value);
            if (sonuc.Basarili)
            {
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await ListeleriHazirla();
        return View(model);
    }

    [HttpGet]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await GorunurRandevu(id);
        if (randevu == null) return NotFound();

        if (!RandevuKurallari.Duzenlenebilir(randevu, User.IsInRole(IdentitySeed.AdminRolu)))
        {
            TempData["Hata"] = "Bu randevu artık değiştirilemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        await ListeleriHazirla();
        ViewBag.RandevuId = id;
        return View(new RandevuOlusturViewModel
        {
            HayvanId = randevu.HayvanId,
            VeterinerId = randevu.VeterinerId,
            HizmetId = randevu.HizmetId,
            Baslangic = randevu.Baslangic
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Edit(int id, RandevuOlusturViewModel model)
    {
        // Üye başkasının randevusunu ya da hayvanını kullanamaz
        if (await GorunurRandevu(id) == null) return NotFound();
        if (model.HayvanId > 0 && !await _db.Hayvanlar.GorebilecegiHayvanlar(User).AnyAsync(h => h.Id == model.HayvanId))
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _servis.GuncelleAsync(id, model.HayvanId, model.VeterinerId, model.HizmetId,
                model.Baslangic!.Value, User.IsInRole(IdentitySeed.AdminRolu));
            if (sonuc.Basarili)
            {
                TempData["Bilgi"] = "Randevu güncellendi, yeniden onay bekliyor.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await ListeleriHazirla();
        ViewBag.RandevuId = id;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await GorunurRandevu(id) == null) return NotFound();

        var sonuc = await _servis.SilAsync(id, User.IsInRole(IdentitySeed.AdminRolu));
        if (sonuc.Basarili)
        {
            TempData["Bilgi"] = "Randevu silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }
        return RedirectToAction(nameof(Index));
    }

    private Task<Randevu?> GorunurRandevu(int id) =>
        _db.Randevular
            .AsNoTracking()
            .GorebilecegiRandevular(User)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == id);

    // Formdaki "müsait saatler" butonu için: seçilen veteriner, hizmet ve gündeki boş saatler
    [HttpGet]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> MusaitSaatler(int veterinerId, int hizmetId, DateTime tarih, int? haricId = null)
    {
        // Düzenlenen randevunun kendi saati boş sayılır (yalnızca görebildiği bir randevuysa)
        if (haricId != null && await GorunurRandevu(haricId.Value) == null) haricId = null;

        var saatler = await _servis.MusaitSaatleriGetirAsync(veterinerId, hizmetId, tarih, haricId);
        return Json(saatler.Select(s => new { deger = s.ToString("yyyy-MM-ddTHH:mm"), metin = s.ToString("HH:mm") }));
    }

    private async Task ListeleriHazirla()
    {
        var hayvanlar = await _db.Hayvanlar.GorebilecegiHayvanlar(User).OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");
        ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(), "Id", "AdSoyad");
        ViewBag.Hizmetler = new SelectList(
            (await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync())
                .Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk, {h.Fiyat:0.##} TL)" }),
            "Id", "Metin");
    }
}
