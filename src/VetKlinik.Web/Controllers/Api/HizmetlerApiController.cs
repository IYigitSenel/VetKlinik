using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Controllers.Api;

// Hizmet listesi herkese açıktır (giriş gerekmez)
[ApiController]
[Route("api/hizmetler")]
[AllowAnonymous]
public class HizmetlerApiController : ControllerBase
{
    private readonly KlinikDbContext _db;

    public HizmetlerApiController(KlinikDbContext db)
    {
        _db = db;
    }

    // GET api/hizmetler?arama=asi
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(string? arama)
    {
        var sorgu = _db.Hizmetler.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            sorgu = sorgu.Where(h => h.Ad.Contains(arama));
        }

        return await sorgu
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.SureDakika, h.Fiyat))
            .ToListAsync();
    }

    // GET api/hizmetler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HizmetDto>> Getir(int id)
    {
        var hizmet = await _db.Hizmetler
            .Where(h => h.Id == id)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.SureDakika, h.Fiyat))
            .FirstOrDefaultAsync();

        if (hizmet == null) return NotFound(new HataDto("Hizmet bulunamadı."));
        return hizmet;
    }
}
