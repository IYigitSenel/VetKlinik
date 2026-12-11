using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

public class HomeController : Controller
{
    private readonly KlinikDbContext _db;

    public HomeController(KlinikDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Klinik = await _db.Klinikler.AsNoTracking().OrderBy(k => k.Id).FirstOrDefaultAsync(),
            Hizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync(),
            Veterinerler = await _db.Veterinerler.AsNoTracking()
                .Include(v => v.MusaitlikSaatleri)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync()
        };

        if (User.Identity?.IsAuthenticated == true)
        {
            await OzetSayilariDoldur(model);
        }

        return View(model);
    }

    // Özet sayılar, listelerdeki görünürlük kurallarıyla aynı sorguları kullanır:
    // herkes yalnızca görebildiği kayıtları sayar.
    private async Task OzetSayilariDoldur(AnaSayfaViewModel model)
    {
        var simdi = DateTime.Now;
        var bugun = simdi.Date;
        var randevular = _db.Randevular.AsNoTracking().GorebilecegiRandevular(User);

        model.BekleyenRandevu = await randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        model.BugunkuRandevu = await randevular.CountAsync(r =>
            r.Durum != RandevuDurumu.Reddedildi && r.Baslangic >= bugun && r.Baslangic < bugun.AddDays(1));

        if (User.IsInRole(IdentitySeed.VeterinerRolu)) return;

        // Admin ve Üye: hayvan sayısı ve yaklaşan aşılar
        var hayvanlar = _db.Hayvanlar.AsNoTracking().GorebilecegiHayvanlar(User);
        model.HayvanSayisi = await hayvanlar.CountAsync();

        var sinir = bugun.AddDays(31);
        model.YaklasanAsi = await hayvanlar
            .SelectMany(h => h.Asilar)
            .CountAsync(a => a.SonrakiTarih != null && a.SonrakiTarih >= bugun && a.SonrakiTarih < sinir);

        if (User.IsInRole(IdentitySeed.UyeRolu))
        {
            model.SonrakiRandevu = await randevular
                .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Baslangic >= simdi)
                .OrderBy(r => r.Baslangic)
                .Select(r => (DateTime?)r.Baslangic)
                .FirstOrDefaultAsync();
        }
    }

    // Beklenmeyen bir hata olduğunda (Program.cs'deki UseExceptionHandler) gösterilir
    [AllowAnonymous]
    public IActionResult Hata() => HataSayfasi(500);

    // 404 gibi gövdesiz durum kodlarında (UseStatusCodePagesWithReExecute) gösterilir
    [AllowAnonymous]
    public IActionResult Durum(int id) => HataSayfasi(id);

    private IActionResult HataSayfasi(int kod)
    {
        (ViewBag.Baslik, ViewBag.Mesaj) = kod switch
        {
            404 => ("Sayfa bulunamadı", "Aradığınız sayfa ya da kayıt yok, silinmiş veya size ait değil."),
            400 => ("Geçersiz istek", "İsteğiniz işlenemedi. Sayfayı yenileyip tekrar deneyin."),
            403 => ("Erişim reddedildi", "Bu sayfayı görme yetkiniz yok."),
            500 => ("Bir şeyler ters gitti", "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin."),
            _ => ("Hata", "İşlem tamamlanamadı.")
        };
        ViewBag.Kod = kod;
        return View("Hata");
    }
}
