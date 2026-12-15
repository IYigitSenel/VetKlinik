using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

// Web sayfalarıyla aynı kurallar: herkes yalnızca görebileceği randevulara erişir,
// iş kuralları IRandevuServisi'nde (servis katmanı) çalışır.
[ApiController]
[Route("api/randevular")]
[Authorize(Roles = "Admin,Veteriner,Uye")]
public class RandevularApiController : ControllerBase
{
    private readonly KlinikDbContext _db;
    private readonly IRandevuServisi _servis;

    public RandevularApiController(KlinikDbContext db, IRandevuServisi servis)
    {
        _db = db;
        _servis = servis;
    }

    // GET api/randevular?durum=Bekliyor&baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, DateTime? baslangic, DateTime? bitis)
    {
        if (baslangic != null && bitis != null && bitis < baslangic)
            return BadRequest(new HataDto("Bitiş tarihi başlangıçtan önce olamaz."));

        var sorgu = _db.Randevular.AsNoTracking().GorebilecegiRandevular(User);

        if (durum != null) sorgu = sorgu.Where(r => r.Durum == durum);
        if (baslangic != null) sorgu = sorgu.Where(r => r.Baslangic >= baslangic.Value.Date);
        if (bitis != null) sorgu = sorgu.Where(r => r.Baslangic < bitis.Value.Date.AddDays(1));

        return await sorgu
            .OrderBy(r => r.Baslangic)
            .Select(RandevuDto.Projeksiyon)
            .ToListAsync();
    }

    // GET api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await RandevuDtoGetir(id);
        if (randevu == null) return NotFound(new HataDto("Randevu bulunamadı."));
        return randevu;
    }

    // POST api/randevular   { "hayvanId": 1, "veterinerId": 1, "hizmetId": 1, "baslangic": "2026-12-14T10:00" }
    [HttpPost]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto istek)
    {
        // Üye yalnızca kendi hayvanına randevu alabilir
        if (!await _db.Hayvanlar.GorebilecegiHayvanlar(User).AnyAsync(h => h.Id == istek.HayvanId))
            return NotFound(new HataDto("Hayvan bulunamadı."));

        var sonuc = await _servis.OlusturAsync(istek.HayvanId, istek.VeterinerId, istek.HizmetId, istek.Baslangic!.Value);
        if (!sonuc.Basarili) return HataSonucu(sonuc);

        var dto = await RandevuDtoGetir(sonuc.Randevu!.Id);
        // 201 Created + Location başlığı: api/randevular/{id}
        return CreatedAtAction(nameof(Getir), new { id = dto!.Id }, dto);
    }

    // PATCH api/randevular/5/durum   { "durum": "Onaylandi" }
    [HttpPatch("{id:int}/durum")]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<ActionResult<RandevuDto>> DurumDegistir(int id, RandevuDurumDto istek)
    {
        if (!await _db.Randevular.GorebilecegiRandevular(User).AnyAsync(r => r.Id == id))
            return NotFound(new HataDto("Randevu bulunamadı."));

        var sonuc = await _servis.DurumDegistirAsync(id, istek.Durum!.Value);
        if (!sonuc.Basarili) return HataSonucu(sonuc);

        return (await RandevuDtoGetir(id))!;
    }

    // PUT api/randevular/5   gövde POST ile aynı; değişen randevu yeniden onay bekler
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<ActionResult<RandevuDto>> Guncelle(int id, RandevuOlusturDto istek)
    {
        if (!await _db.Randevular.GorebilecegiRandevular(User).AnyAsync(r => r.Id == id))
            return NotFound(new HataDto("Randevu bulunamadı."));
        if (!await _db.Hayvanlar.GorebilecegiHayvanlar(User).AnyAsync(h => h.Id == istek.HayvanId))
            return NotFound(new HataDto("Hayvan bulunamadı."));

        var sonuc = await _servis.GuncelleAsync(id, istek.HayvanId, istek.VeterinerId, istek.HizmetId,
            istek.Baslangic!.Value, User.IsInRole(IdentitySeed.AdminRolu));
        if (!sonuc.Basarili) return HataSonucu(sonuc);

        return (await RandevuDtoGetir(id))!;
    }

    // DELETE api/randevular/5  -> 204 No Content
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<IActionResult> Sil(int id)
    {
        if (!await _db.Randevular.GorebilecegiRandevular(User).AnyAsync(r => r.Id == id))
            return NotFound(new HataDto("Randevu bulunamadı."));

        var sonuc = await _servis.SilAsync(id, User.IsInRole(IdentitySeed.AdminRolu));
        if (!sonuc.Basarili) return HataSonucu(sonuc);

        return NoContent();
    }

    private Task<RandevuDto?> RandevuDtoGetir(int id) =>
        _db.Randevular
            .AsNoTracking()
            .GorebilecegiRandevular(User)
            .Where(r => r.Id == id)
            .Select(RandevuDto.Projeksiyon)
            .FirstOrDefaultAsync();

    // Servisin hata türünü HTTP durum koduna çevirir
    private ActionResult HataSonucu(RandevuSonucu sonuc) => sonuc.HataTuru switch
    {
        RandevuHataTuru.Bulunamadi => NotFound(new HataDto(sonuc.Hata!)),
        RandevuHataTuru.Cakisma => Conflict(new HataDto(sonuc.Hata!)),
        _ => BadRequest(new HataDto(sonuc.Hata!))
    };
}
