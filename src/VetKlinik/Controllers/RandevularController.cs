using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Auth;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;
using VetKlinik.ViewModels.Randevular;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevularController(
    RandevuService randevular,
    EvcilHayvanService hayvanlar,
    HizmetService hizmetler,
    KullaniciBaglamiSaglayici baglamlar) : Controller
{
    // Rol bazlı liste: Admin tümünü, Veteriner kendisininkileri, Üye kendi hayvanlarınınkileri görür.
    public async Task<IActionResult> Index() =>
        View(await randevular.ListeleAsync(await baglamlar.OlusturAsync(User)));

    // 1. adım: hayvan, hizmet ve tarih seçilir (GET, sorgu dizesiyle). Üçü de seçiliyse boş saatler listelenir.
    [HttpGet, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(int? hayvanId, int? hizmetId, DateOnly? tarih)
    {
        var model = await ModelOlusturAsync(hayvanId, hizmetId, tarih);
        if (hayvanId is not null && hizmetId is not null && tarih is not null)
            model.Saatler = await randevular.UygunSaatleriGetirAsync(hizmetId.Value, tarih.Value);
        return View(model);
    }

    // 2. adım: saat düğmesi. Tüm kurallar serviste yeniden kontrol edilir; formdan gelen değere güvenilmez.
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(RandevuGirdisi girdi)
    {
        var tarih = DateOnly.FromDateTime(girdi.Baslangic);
        if (!ModelState.IsValid)
            return await FormuYenidenGosterAsync(girdi, tarih);

        var sonuc = await randevular.OlusturAsync(await baglamlar.OlusturAsync(User), girdi);
        if (!sonuc.BasariliMi)
            return await this.HatayiGosterAsync(sonuc, () => FormuYenidenGosterAsync(girdi, tarih));

        TempData["Bilgi"] = $"Randevu talebiniz alındı ({girdi.Baslangic:dd.MM.yyyy HH:mm}). Veteriner onayı bekleniyor.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormuYenidenGosterAsync(RandevuGirdisi girdi, DateOnly tarih)
    {
        var model = await ModelOlusturAsync(girdi.EvcilHayvanId, girdi.HizmetId, tarih);
        model.Saatler = await randevular.UygunSaatleriGetirAsync(girdi.HizmetId, tarih);
        return View(nameof(Al), model);
    }

    private async Task<RandevuAlViewModel> ModelOlusturAsync(int? hayvanId, int? hizmetId, DateOnly? tarih)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        return new RandevuAlViewModel
        {
            HayvanId = hayvanId,
            HizmetId = hizmetId,
            Tarih = tarih,
            Hayvanlar = (await hayvanlar.ListeleAsync(baglam))
                .Select(h => new SelectListItem(h.Ad, h.Id.ToString(), h.Id == hayvanId)).ToList(),
            Hizmetler = (await hizmetler.ListeleAsync(yalnizcaAktifler: true))
                .Select(h => new SelectListItem($"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} ₺)", h.Id.ToString(), h.Id == hizmetId))
                .ToList()
        };
    }
}
