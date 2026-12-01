using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Veteriner)]
public class ProfilController(VeterinerService veterinerler, KullaniciBaglamiSaglayici baglamlar) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Duzenle()
    {
        var baglam = await baglamlar.OlusturAsync(User);
        if (baglam.VeterinerId is not int id) return NotFound();

        var veteriner = await veterinerler.GetirAsync(id);
        return veteriner is null ? NotFound() : View(VeterinerProfilGirdisi.ProfilKopyala(veteriner));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(VeterinerProfilGirdisi girdi)
    {
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await veterinerler.ProfilGuncelleAsync(await baglamlar.OlusturAsync(User), girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Profiliniz güncellendi.";
        return RedirectToAction(nameof(Duzenle));
    }
}
