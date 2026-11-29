using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Models;
using VetKlinik.ViewModels.Hesap;

namespace VetKlinik.Controllers;

public class HesapController(
    UserManager<Kullanici> kullaniciYoneticisi,
    SignInManager<Kullanici> girisYoneticisi) : Controller
{
    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad,
            PhoneNumber = model.Telefon
        };

        var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            // UserName = Email olduğu için Identity aynı metinli iki hata (DuplicateUserName, DuplicateEmail) döner.
            foreach (var hata in sonuc.Errors.DistinctBy(e => e.Description))
                ModelState.AddModelError(string.Empty, hata.Description);
            return View(model);
        }

        // Kayıt sayfasından açılan her hesap Üye'dir; Veteriner hesabını yalnızca Admin açar.
        await kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Uye);
        await girisYoneticisi.SignInAsync(kullanici, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid) return View(model);

        var sonuc = await girisYoneticisi.PasswordSignInAsync(
            model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: true);

        if (sonuc.Succeeded)
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToAction("Index", "Home");

        ModelState.AddModelError(string.Empty, sonuc.IsLockedOut
            ? "Çok fazla hatalı deneme yapıldı. Lütfen birkaç dakika sonra tekrar deneyin."
            : "E-posta veya şifre hatalı.");
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ErisimEngellendi() => View();
}
