using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly SignInManager<IdentityUser> _girisYoneticisi;
    private readonly KlinikDbContext _db;

    public AccountController(
        UserManager<IdentityUser> kullaniciYoneticisi,
        SignInManager<IdentityUser> girisYoneticisi,
        KlinikDbContext db)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
        _db = db;
    }

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        // Sunucu tarafı doğrulama: tarayıcı kontrolünü atlatan istekleri de yakalar
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = new IdentityUser
        {
            UserName = model.Eposta,
            Email = model.Eposta,
            PhoneNumber = model.Telefon,
            EmailConfirmed = true
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("", hata.Description);
            }
            return View(model);
        }

        // Kayıt olan herkes "Uye" (hayvan sahibi) olur
        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, IdentitySeed.UyeRolu);

        // Üyeye bağlı hayvan sahibi kaydı
        _db.Sahipler.Add(new Sahip
        {
            AdSoyad = model.AdSoyad,
            Telefon = model.Telefon,
            Eposta = model.Eposta,
            KullaniciId = kullanici.Id
        });
        await _db.SaveChangesAsync();

        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            model.Eposta, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            // Hangi alanın yanlış olduğunu söylemiyoruz (güvenlik)
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Sadece sitenin kendi adreslerine yönlendir (open redirect koruması)
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();
}
