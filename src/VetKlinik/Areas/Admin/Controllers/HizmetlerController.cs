using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Controllers;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController(HizmetService hizmetler, KullaniciBaglamiSaglayici baglamlar) : Controller
{
    public async Task<IActionResult> Index() => View(await hizmetler.ListeleAsync());

    [HttpGet]
    public IActionResult Olustur() => View(new HizmetGirdisi());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(HizmetGirdisi girdi)
    {
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await hizmetler.OlusturAsync(await baglamlar.OlusturAsync(User), girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = $"\"{girdi.Ad.Trim()}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await hizmetler.GetirAsync(id);
        if (hizmet is null) return NotFound();

        ViewData["Id"] = id;
        return View(HizmetGirdisi.Kopyala(hizmet));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetGirdisi girdi)
    {
        ViewData["Id"] = id;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await hizmetler.GuncelleAsync(await baglamlar.OlusturAsync(User), id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await hizmetler.GetirAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken, ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hizmet = await hizmetler.GetirAsync(id);
        if (hizmet is null) return NotFound();

        var sonuc = await hizmetler.SilAsync(await baglamlar.OlusturAsync(User), id);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(hizmet));

        TempData["Bilgi"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }
}
