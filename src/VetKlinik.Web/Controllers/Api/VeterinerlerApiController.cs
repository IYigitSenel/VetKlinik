using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

// Veteriner listesi ve müsait saatler herkese açıktır (randevu almadan önce bakılabilsin)
[ApiController]
[Route("api/veterinerler")]
[AllowAnonymous]
public class VeterinerlerApiController : ControllerBase
{
    private readonly KlinikDbContext _db;
    private readonly IRandevuServisi _servis;

    public VeterinerlerApiController(KlinikDbContext db, IRandevuServisi servis)
    {
        _db = db;
        _servis = servis;
    }

    // GET api/veterinerler
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele()
    {
        return await _db.Veterinerler
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .Select(VeterinerDto.Projeksiyon)
            .ToListAsync();
    }

    // GET api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
    // Seçilen hizmeti veren ve o gün boş saati olan hekimler
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> Uygun(int hizmetId, DateTime tarih)
    {
        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
            return BadRequest(new HataDto("Geçerli bir hizmetId girin."));

        var uygunlar = await _servis.UygunVeterinerleriGetirAsync(hizmetId, tarih);
        return uygunlar
            .Select(u => new UygunVeterinerDto(u.VeterinerId, u.VeterinerAdi,
                u.Saatler.Select(s => new MusaitSaatDto(s, s.AddMinutes(hizmet.SureDakika))).ToList()))
            .ToList();
    }

    // GET api/veterinerler/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Id == id)
            .Select(VeterinerDto.Projeksiyon)
            .FirstOrDefaultAsync();

        if (veteriner == null) return NotFound(new HataDto("Veteriner bulunamadı."));
        return veteriner;
    }

    // GET api/veterinerler/1/musait-saatler?hizmetId=1&tarih=2026-12-14
    [HttpGet("{id:int}/musait-saatler")]
    public async Task<ActionResult<List<MusaitSaatDto>>> MusaitSaatler(int id, int hizmetId, DateTime tarih)
    {
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == id))
            return NotFound(new HataDto("Veteriner bulunamadı."));

        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet == null)
            return BadRequest(new HataDto("Geçerli bir hizmetId girin."));

        var saatler = await _servis.MusaitSaatleriGetirAsync(id, hizmetId, tarih);
        return saatler
            .Select(s => new MusaitSaatDto(s, s.AddMinutes(hizmet.SureDakika)))
            .ToList();
    }
}
