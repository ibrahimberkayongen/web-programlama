using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Controllers;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
public class AsilarController(
    AsiService asilar,
    EvcilHayvanService hayvanlar,
    KullaniciBaglamiSaglayici baglamlar) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId)
    {
        var hayvan = await hayvanlar.GetirAsync(await baglamlar.OlusturAsync(User), hayvanId);
        if (hayvan is null) return NotFound();

        ViewData["HayvanId"] = hayvanId;
        ViewData["HayvanAdi"] = hayvan.Ad;
        return View(new AsiGirdisi());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(int hayvanId, AsiGirdisi girdi)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var hayvan = await hayvanlar.GetirAsync(baglam, hayvanId);
        if (hayvan is null) return NotFound();

        ViewData["HayvanId"] = hayvanId;
        ViewData["HayvanAdi"] = hayvan.Ad;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await asilar.EkleAsync(baglam, hayvanId, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Aşı kaydı eklendi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = hayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await asilar.GetirAsync(id);
        if (kayit is null) return NotFound();
        // Görünürlük kontrolü: veteriner yalnızca hastasının kaydını açabilir.
        if (await hayvanlar.GetirAsync(await baglamlar.OlusturAsync(User), kayit.EvcilHayvanId) is null) return NotFound();

        ViewData["Id"] = id;
        ViewData["HayvanId"] = kayit.EvcilHayvanId;
        ViewData["HayvanAdi"] = kayit.EvcilHayvan.Ad;
        return View(AsiGirdisi.Kopyala(kayit));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiGirdisi girdi)
    {
        var kayit = await asilar.GetirAsync(id);
        if (kayit is null) return NotFound();
        // GET ile aynı görünürlük kontrolü: geçersiz formda bile başkasının hastasının adı gösterilmez.
        var baglam = await baglamlar.OlusturAsync(User);
        if (await hayvanlar.GetirAsync(baglam, kayit.EvcilHayvanId) is null) return NotFound();

        ViewData["Id"] = id;
        ViewData["HayvanId"] = kayit.EvcilHayvanId;
        ViewData["HayvanAdi"] = kayit.EvcilHayvan.Ad;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await asilar.GuncelleAsync(baglam, id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = kayit.EvcilHayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await asilar.GetirAsync(id);
        if (kayit is null) return NotFound();

        var sonuc = await asilar.SilAsync(await baglamlar.OlusturAsync(User), id);
        if (!sonuc.BasariliMi) TempData["Hata"] = sonuc.Mesaj;
        else TempData["Bilgi"] = "Aşı kaydı silindi.";

        return RedirectToAction("Detay", "EvcilHayvanlar", new { id = kayit.EvcilHayvanId });
    }
}
