using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Controllers;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController(
    VeterinerService veterinerler,
    UzmanlikService uzmanliklar,
    HizmetService hizmetler,
    KullaniciBaglamiSaglayici baglamlar) : Controller
{
    public async Task<IActionResult> Index() => View(await veterinerler.ListeleAsync());

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        await SecenekleriYukleAsync();
        return View(new VeterinerOlusturGirdisi());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(VeterinerOlusturGirdisi girdi)
    {
        await SecenekleriYukleAsync();
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await veterinerler.OlusturAsync(await baglamlar.OlusturAsync(User), girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = $"{girdi.AdSoyad.Trim()} için veteriner hesabı açıldı. Giriş e-postası: {girdi.Email}";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await veterinerler.GetirAsync(id);
        if (veteriner is null) return NotFound();

        await SecenekleriYukleAsync();
        ViewData["Id"] = id;
        ViewData["Email"] = veteriner.Kullanici.Email;
        return View(VeterinerGirdisi.Kopyala(veteriner));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerGirdisi girdi)
    {
        var veteriner = await veterinerler.GetirAsync(id);
        if (veteriner is null) return NotFound();

        await SecenekleriYukleAsync();
        ViewData["Id"] = id;
        ViewData["Email"] = veteriner.Kullanici.Email;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await veterinerler.GuncelleAsync(await baglamlar.OlusturAsync(User), id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await veterinerler.GetirAsync(id);
        return veteriner is null ? NotFound() : View(veteriner);
    }

    [HttpPost, ValidateAntiForgeryToken, ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var veteriner = await veterinerler.GetirAsync(id);
        if (veteriner is null) return NotFound();

        var sonuc = await veterinerler.SilAsync(await baglamlar.OlusturAsync(User), id);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(veteriner));

        TempData["Bilgi"] = $"{veteriner.Kullanici.AdSoyad} ve giriş hesabı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki onay kutuları için tüm uzmanlık ve hizmetler (pasif hizmetler de, "(pasif)" etiketiyle).
    private async Task SecenekleriYukleAsync()
    {
        ViewData["Uzmanliklar"] = await uzmanliklar.ListeleAsync();
        ViewData["Hizmetler"] = await hizmetler.ListeleAsync();
    }
}
