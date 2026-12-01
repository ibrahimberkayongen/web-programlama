using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;
using VetKlinik.ViewModels.Musaitlik;

namespace VetKlinik.Controllers;

// Admin ?veterinerId= ile istediği hekimin, Veteriner yalnızca kendi haftalık takvimini yönetir.
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
public class MusaitlikController(
    MusaitlikService musaitlik,
    VeterinerService veterinerler,
    CalismaSaatiService saatler,
    KullaniciBaglamiSaglayici baglamlar) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? veterinerId)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var hedef = baglam.AdminMi ? veterinerId : baglam.VeterinerId;
        if (hedef is null)
            return baglam.AdminMi ? RedirectToAction("Index", "Veterinerler", new { area = "Admin" }) : NotFound();

        return await SayfayiGosterAsync(hedef.Value, new MusaitlikGirdisi());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int veterinerId, [Bind(Prefix = "Yeni")] MusaitlikGirdisi girdi)
    {
        if (!ModelState.IsValid) return await SayfayiGosterAsync(veterinerId, girdi);

        var sonuc = await musaitlik.EkleAsync(await baglamlar.OlusturAsync(User), veterinerId, girdi);
        if (!sonuc.BasariliMi)
            return await this.HatayiGosterAsync(sonuc, () => SayfayiGosterAsync(veterinerId, girdi));

        TempData["Bilgi"] = "Müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var aralik = await musaitlik.GetirAsync(id);
        var baglam = await baglamlar.OlusturAsync(User);
        if (aralik is null || (!baglam.AdminMi && aralik.VeterinerId != baglam.VeterinerId)) return NotFound();

        ViewData["Id"] = id;
        ViewData["VeterinerId"] = aralik.VeterinerId;
        return View(MusaitlikGirdisi.Kopyala(aralik));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, MusaitlikGirdisi girdi)
    {
        var aralik = await musaitlik.GetirAsync(id);
        if (aralik is null) return NotFound();

        ViewData["Id"] = id;
        ViewData["VeterinerId"] = aralik.VeterinerId;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await musaitlik.GuncelleAsync(await baglamlar.OlusturAsync(User), id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Müsaitlik aralığı güncellendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = aralik.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var aralik = await musaitlik.GetirAsync(id);
        if (aralik is null) return NotFound();

        var sonuc = await musaitlik.SilAsync(await baglamlar.OlusturAsync(User), id);
        if (sonuc.Hata == HataTuru.Bulunamadi) return NotFound();
        if (sonuc.Hata == HataTuru.Yetkisiz) return Forbid();

        TempData["Bilgi"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId = aralik.VeterinerId });
    }

    private async Task<IActionResult> SayfayiGosterAsync(int veterinerId, MusaitlikGirdisi yeni)
    {
        var veteriner = await veterinerler.GetirAsync(veterinerId);
        if (veteriner is null) return NotFound();

        return View("Index", new MusaitlikSayfasiViewModel
        {
            Veteriner = veteriner,
            Araliklar = await musaitlik.ListeleAsync(veterinerId),
            KlinikSaatleri = await saatler.ListeleAsync(),
            Yeni = yeni
        });
    }
}
