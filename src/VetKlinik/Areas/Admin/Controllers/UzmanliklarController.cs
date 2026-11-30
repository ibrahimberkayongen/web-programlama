using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Controllers;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanliklarController(UzmanlikService uzmanliklar, KullaniciBaglamiSaglayici baglamlar) : Controller
{
    public async Task<IActionResult> Index() => View(await uzmanliklar.ListeleAsync());

    [HttpGet]
    public IActionResult Olustur() => View(new UzmanlikGirdisi());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(UzmanlikGirdisi girdi)
    {
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await uzmanliklar.OlusturAsync(await baglamlar.OlusturAsync(User), girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = $"\"{girdi.Ad.Trim()}\" uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var uzmanlik = await uzmanliklar.GetirAsync(id);
        if (uzmanlik is null) return NotFound();

        ViewData["Id"] = id;
        return View(UzmanlikGirdisi.Kopyala(uzmanlik));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, UzmanlikGirdisi girdi)
    {
        ViewData["Id"] = id;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await uzmanliklar.GuncelleAsync(await baglamlar.OlusturAsync(User), id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var uzmanlik = await uzmanliklar.GetirAsync(id);
        return uzmanlik is null ? NotFound() : View(uzmanlik);
    }

    [HttpPost, ValidateAntiForgeryToken, ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var uzmanlik = await uzmanliklar.GetirAsync(id);
        if (uzmanlik is null) return NotFound();

        var sonuc = await uzmanliklar.SilAsync(await baglamlar.OlusturAsync(User), id);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(uzmanlik));

        TempData["Bilgi"] = $"\"{uzmanlik.Ad}\" uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
