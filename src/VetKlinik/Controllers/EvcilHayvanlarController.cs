using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Controllers;

[Authorize]
public class EvcilHayvanlarController(EvcilHayvanService hayvanlar, KullaniciBaglamiSaglayici baglamlar) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await hayvanlar.ListeleAsync(await baglamlar.OlusturAsync(User)));

    public async Task<IActionResult> Detay(int id)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var hayvan = await hayvanlar.GetirAsync(baglam, id);
        if (hayvan is null) return NotFound();

        ViewData["Duzenleyebilir"] = baglam.AdminMi || hayvan.SahipId == baglam.KullaniciId;
        // Veteriner bu sayfayı görebiliyorsa hayvan onun hastasıdır (görünürlük filtresi); aşı ekleyebilir.
        ViewData["AsiYazabilir"] = baglam.AdminMi || baglam.VeterinerMi;
        ViewData["AsiSilebilir"] = baglam.AdminMi;
        return View(hayvan);
    }

    [HttpGet, Authorize(Roles = Roller.Uye)]
    public IActionResult Olustur() => View(new EvcilHayvanGirdisi());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Olustur(EvcilHayvanGirdisi girdi)
    {
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await hayvanlar.OlusturAsync(await baglamlar.OlusturAsync(User), girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = $"{girdi.Ad.Trim()} kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = sonuc.Deger });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var hayvan = await hayvanlar.GetirAsync(baglam, id);
        if (hayvan is null || !(baglam.AdminMi || hayvan.SahipId == baglam.KullaniciId)) return NotFound();

        ViewData["Id"] = id;
        ViewData["FotografYolu"] = hayvan.FotografYolu;
        return View(EvcilHayvanGirdisi.Kopyala(hayvan));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanGirdisi girdi)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var hayvan = await hayvanlar.GetirAsync(baglam, id);
        if (hayvan is null) return NotFound();

        ViewData["Id"] = id;
        ViewData["FotografYolu"] = hayvan.FotografYolu;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await hayvanlar.GuncelleAsync(baglam, id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Bilgiler güncellendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var hayvan = await hayvanlar.GetirAsync(baglam, id);
        if (hayvan is null || !(baglam.AdminMi || hayvan.SahipId == baglam.KullaniciId)) return NotFound();
        return View(hayvan);
    }

    [HttpPost, ValidateAntiForgeryToken, ActionName("Sil")]
    public async Task<IActionResult> SilOnay(int id)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var hayvan = await hayvanlar.GetirAsync(baglam, id);
        if (hayvan is null) return NotFound();

        var sonuc = await hayvanlar.SilAsync(baglam, id);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(hayvan));

        TempData["Bilgi"] = $"{hayvan.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}
