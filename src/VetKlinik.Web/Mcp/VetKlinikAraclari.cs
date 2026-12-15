using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

public record HayvanOzetiDto(int Id, string Ad, string Tur, string? Irk, string? SahipAdi);

// MCP araçları. Bir yapay zekâ istemcisi (ör. Claude) bu araçları çağırarak klinikle konuşur.
// - Web sayfaları ve REST API ile AYNI servis katmanını (IRandevuServisi) ve AYNI görünürlük
//   kurallarını (GorebilecegiRandevular / GorebilecegiHayvanlar) kullanır.
// - İstemci "Authorization: Bearer <API anahtarı>" ile bağlanır; araçlar o kullanıcı adına,
//   onun rolüyle çalışır. [Authorize(Roles=...)] olan araçlar yetkisiz kullanıcıya hiç listelenmez.
[McpServerToolType]
[Authorize]
public class VetKlinikAraclari
{
    private readonly KlinikDbContext _db;
    private readonly IRandevuServisi _servis;
    private readonly IHttpContextAccessor _http;
    private readonly IAsiServisi _asiServisi;

    public VetKlinikAraclari(KlinikDbContext db, IRandevuServisi servis, IHttpContextAccessor http, IAsiServisi asiServisi)
    {
        _db = db;
        _servis = servis;
        _http = http;
        _asiServisi = asiServisi;
    }

    private ClaimsPrincipal Kullanici => _http.HttpContext?.User ?? new ClaimsPrincipal();

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikteki hizmetleri süre (dakika) ve fiyatlarıyla listeler.")]
    public async Task<List<HizmetDto>> HizmetleriListele()
    {
        return await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.SureDakika, h.Fiyat))
            .ToListAsync();
    }

    [McpServerTool(Name = "veterinerleri_listele", ReadOnly = true)]
    [Description("Veterinerleri uzmanlıkları ve haftalık çalışma saatleriyle listeler.")]
    public async Task<List<VeterinerDto>> VeterinerleriListele()
    {
        return await _db.Veterinerler
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .Select(VeterinerDto.Projeksiyon)
            .ToListAsync();
    }

    [McpServerTool(Name = "musait_saatleri_getir", ReadOnly = true)]
    [Description("Seçilen veterinerin, seçilen hizmet için verilen gündeki boş randevu saatlerini döndürür.")]
    public async Task<List<MusaitSaatDto>> MusaitSaatleriGetir(
        [Description("Veteriner id'si (veterinerleri_listele ile bulunur)")] int veterinerId,
        [Description("Hizmet id'si (hizmetleri_listele ile bulunur)")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde (ör. 2026-12-14)")] DateTime tarih)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId)
            ?? throw new McpException("Hizmet bulunamadı.");
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == veterinerId))
            throw new McpException("Veteriner bulunamadı.");

        var saatler = await _servis.MusaitSaatleriGetirAsync(veterinerId, hizmetId, tarih);
        return saatler.Select(s => new MusaitSaatDto(s, s.AddMinutes(hizmet.SureDakika))).ToList();
    }

    [McpServerTool(Name = "hayvanlari_listele", ReadOnly = true)]
    [Description("Kullanıcının görebileceği hayvanları listeler. Üye yalnızca kendi hayvanlarını görür.")]
    public async Task<List<HayvanOzetiDto>> HayvanlariListele()
    {
        return await _db.Hayvanlar
            .AsNoTracking()
            .GorebilecegiHayvanlar(Kullanici)
            .OrderBy(h => h.Ad)
            .Select(h => new HayvanOzetiDto(h.Id, h.Ad, h.Tur, h.Irk, h.Sahip != null ? h.Sahip.AdSoyad : null))
            .ToListAsync();
    }

    [McpServerTool(Name = "randevulari_listele", ReadOnly = true)]
    [Description("Kullanıcının görebileceği randevuları listeler. Admin hepsini, veteriner kendisine geleni, üye kendi hayvanlarınınkini görür.")]
    public async Task<List<RandevuDto>> RandevulariListele(
        [Description("İsteğe bağlı durum filtresi: Bekliyor, Onaylandi veya Reddedildi")] string? durum = null)
    {
        var sorgu = _db.Randevular.AsNoTracking().GorebilecegiRandevular(Kullanici);

        if (!string.IsNullOrWhiteSpace(durum))
        {
            if (!Enum.TryParse<RandevuDurumu>(durum, ignoreCase: true, out var d))
                throw new McpException("Durum Bekliyor, Onaylandi veya Reddedildi olmalıdır.");
            sorgu = sorgu.Where(r => r.Durum == d);
        }

        return await sorgu.OrderBy(r => r.Baslangic).Select(RandevuDto.Projeksiyon).ToListAsync();
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen hizmet için verilen gün boş olan hekimleri ve saatlerini listeler.")]
    public async Task<List<UygunVeterinerDto>> UygunSaatler(
        [Description("Hizmet id'si (hizmetleri_listele ile bulunur)")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde (ör. 2026-12-21)")] DateTime tarih)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId)
            ?? throw new McpException("Hizmet bulunamadı.");

        var uygunlar = await _servis.UygunVeterinerleriGetirAsync(hizmetId, tarih);
        return uygunlar
            .Select(u => new UygunVeterinerDto(u.VeterinerId, u.VeterinerAdi,
                u.Saatler.Select(s => new MusaitSaatDto(s, s.AddMinutes(hizmet.SureDakika))).ToList()))
            .ToList();
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Bir evcil hayvanın geçmiş aşılarını ve sonraki doz tarihlerini döndürür (ör. 'Pamuk'un bir sonraki aşısı ne zaman?'). Üye yalnızca kendi hayvanlarını sorabilir.")]
    public async Task<List<AsiTakvimiDto>> AsiTakvimi(
        [Description("Hayvanın adı (ör. Pamuk)")] string hayvanAdi)
    {
        var takvim = await _asiServisi.TakvimGetirAsync(Kullanici, hayvanAdi: hayvanAdi);
        if (takvim.Count == 0) throw new McpException("Bu adda bir hayvan bulunamadı.");
        return takvim;
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Yeni randevu oluşturur (durumu Bekliyor olur). Veterinerin çalışma saatleri ve çakışmalar kontrol edilir. Yalnızca Admin ve Üye kullanabilir.")]
    [Authorize(Roles = "Admin,Uye")]
    public async Task<RandevuDto> RandevuOlustur(
        [Description("Hayvan id'si (hayvanlari_listele ile bulunur)")] int hayvanId,
        [Description("Veteriner id'si")] int veterinerId,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Başlangıç zamanı, yyyy-MM-ddTHH:mm biçiminde (ör. 2026-12-14T10:00)")] DateTime baslangic)
    {
        // Üye yalnızca kendi hayvanına randevu alabilir
        if (!await _db.Hayvanlar.GorebilecegiHayvanlar(Kullanici).AnyAsync(h => h.Id == hayvanId))
            throw new McpException("Hayvan bulunamadı.");

        var sonuc = await _servis.OlusturAsync(hayvanId, veterinerId, hizmetId, baslangic);
        if (!sonuc.Basarili) throw new McpException(sonuc.Hata!);

        return await RandevuGetir(sonuc.Randevu!.Id);
    }

    [McpServerTool(Name = "randevu_durumunu_guncelle", Destructive = true)]
    [Description("Bekleyen bir randevuyu onaylar ya da reddeder. Veteriner yalnızca kendi randevularını, Admin tüm randevuları yönetebilir.")]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<RandevuDto> RandevuDurumunuGuncelle(
        [Description("Randevu id'si")] int randevuId,
        [Description("true: onayla, false: reddet")] bool onayla)
    {
        if (!await _db.Randevular.GorebilecegiRandevular(Kullanici).AnyAsync(r => r.Id == randevuId))
            throw new McpException("Randevu bulunamadı.");

        var sonuc = await _servis.DurumDegistirAsync(randevuId, onayla ? RandevuDurumu.Onaylandi : RandevuDurumu.Reddedildi);
        if (!sonuc.Basarili) throw new McpException(sonuc.Hata!);

        return await RandevuGetir(randevuId);
    }

    private async Task<RandevuDto> RandevuGetir(int id) =>
        await _db.Randevular
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(RandevuDto.Projeksiyon)
            .FirstAsync();
}
