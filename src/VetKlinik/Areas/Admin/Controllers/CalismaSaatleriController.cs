using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Controllers;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class CalismaSaatleriController(CalismaSaatiService saatler, KullaniciBaglamiSaglayici baglamlar) : Controller
{
    public async Task<IActionResult> Index() => View(await saatler.ListeleAsync());

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var saat = await saatler.GetirAsync(id);
        if (saat is null) return NotFound();

        ViewData["Id"] = id;
        ViewData["Gun"] = saat.Gun.TurkceAd();
        return View(CalismaSaatiGirdisi.Kopyala(saat));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, CalismaSaatiGirdisi girdi)
    {
        var saat = await saatler.GetirAsync(id);
        if (saat is null) return NotFound();

        ViewData["Id"] = id;
        ViewData["Gun"] = saat.Gun.TurkceAd();
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await saatler.GuncelleAsync(await baglamlar.OlusturAsync(User), id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = $"{saat.Gun.TurkceAd()} çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
