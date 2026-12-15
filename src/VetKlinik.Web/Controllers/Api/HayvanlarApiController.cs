using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers.Api;

[ApiController]
[Route("api/hayvanlar")]
[Authorize(Roles = "Admin,Veteriner,Uye")]
public class HayvanlarApiController : ControllerBase
{
    private readonly IAsiServisi _asiServisi;

    public HayvanlarApiController(IAsiServisi asiServisi)
    {
        _asiServisi = asiServisi;
    }

    // GET api/hayvanlar/5/asilar  -> aşı geçmişi ve sonraki dozlar (üye yalnızca kendi hayvanı)
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var takvim = (await _asiServisi.TakvimGetirAsync(User, hayvanId: id)).FirstOrDefault();
        if (takvim == null) return NotFound(new HataDto("Hayvan bulunamadı."));
        return takvim;
    }
}
