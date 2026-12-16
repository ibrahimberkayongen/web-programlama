using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Auth;
using VetKlinik.Models;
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
    // İsteğe bağlı durum filtresi sorgu dizesinden gelir (?durum=Tamamlandi).
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        ViewData["Durum"] = durum;
        return View(await randevular.ListeleAsync(await baglamlar.OlusturAsync(User), durum));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var randevu = await randevular.GetirAsync(baglam, id);
        if (randevu is null) return NotFound();

        // Düğmeler yalnızca görünürlük içindir; asıl kontrol serviste yapılır.
        var hekimi = baglam.AdminMi || randevu.VeterinerId == baglam.VeterinerId;
        ViewData["HekimIslemi"] = hekimi && randevu.Durum == RandevuDurumu.Bekliyor;
        ViewData["Tamamlanabilir"] = hekimi && randevu.Durum == RandevuDurumu.Onaylandi && randevu.Baslangic <= DateTime.Now;
        ViewData["Iptal"] = !baglam.VeterinerMi
            && randevu.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi
            && randevu.Baslangic > DateTime.Now;
        ViewData["Duzenlenebilir"] = !baglam.VeterinerMi && randevu.Durum == RandevuDurumu.Bekliyor;
        return View(randevu);
    }

    // Tarih değiştirme, 1. adım: yeni gün seçilir (GET). Gün seçiliyse aynı hizmet için boş saatler listelenir.
    [HttpGet, Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id, DateOnly? tarih)
    {
        var randevu = await randevular.GetirAsync(await baglamlar.OlusturAsync(User), id);
        if (randevu is null) return NotFound();
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca onay bekleyen randevuların tarihi değiştirilebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        return View(await DuzenleModeliAsync(randevu, tarih));
    }

    // 2. adım: saat düğmesi. Kurallar serviste yeniden kontrol edilir.
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id, int veterinerId, DateTime baslangic)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var randevu = await randevular.GetirAsync(baglam, id);
        if (randevu is null) return NotFound();

        var tarih = DateOnly.FromDateTime(baslangic);
        if (!ModelState.IsValid) return View(await DuzenleModeliAsync(randevu, tarih));

        var sonuc = await randevular.GuncelleAsync(baglam, id, veterinerId, baslangic);
        if (!sonuc.BasariliMi)
            return await this.HatayiGosterAsync(sonuc, async () => View(await DuzenleModeliAsync(randevu, tarih)));

        TempData["Bilgi"] = $"Randevu {baslangic:dd.MM.yyyy HH:mm} saatine taşındı. Veteriner onayı bekleniyor.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<RandevuDuzenleViewModel> DuzenleModeliAsync(Randevu randevu, DateOnly? tarih) => new()
    {
        Randevu = randevu,
        Tarih = tarih,
        Saatler = tarih is null
            ? null
            : await randevular.UygunSaatleriGetirAsync(randevu.HizmetId, tarih.Value, haricRandevuId: randevu.Id)
    };

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Onayla(int id) =>
        await DurumSonucuAsync(id, b => randevular.OnaylaAsync(b, id), "Randevu onaylandı.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Reddet(int id, string? redNedeni) =>
        await DurumSonucuAsync(id, b => randevular.ReddetAsync(b, id, redNedeni), "Randevu reddedildi.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    public async Task<IActionResult> Iptal(int id) =>
        await DurumSonucuAsync(id, b => randevular.IptalAsync(b, id), "Randevu iptal edildi.");

    // Tamamlama formu: yalnızca hekim ya da Admin açar; görünürlük GetirAsync'te kontrol edilir.
    [HttpGet, Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Tamamla(int id)
    {
        var randevu = await randevular.GetirAsync(await baglamlar.OlusturAsync(User), id);
        if (randevu is null) return NotFound();
        ViewData["Randevu"] = randevu;
        return View(new MuayeneNotuGirdisi());
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Tamamla(int id, MuayeneNotuGirdisi girdi)
    {
        var baglam = await baglamlar.OlusturAsync(User);
        var randevu = await randevular.GetirAsync(baglam, id); // GET'teki görünürlük kontrolü POST'ta da
        if (randevu is null) return NotFound();

        ViewData["Randevu"] = randevu;
        if (!ModelState.IsValid) return View(girdi);

        var sonuc = await randevular.TamamlaAsync(baglam, id, girdi);
        if (!sonuc.BasariliMi) return this.HatayiGoster(sonuc, () => View(girdi));

        TempData["Bilgi"] = "Randevu tamamlandı, muayene notu kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // Formu olmayan işlemler (onay/red/iptal): Gecersiz hatası detay sayfasında TempData ile gösterilir.
    private async Task<IActionResult> DurumSonucuAsync(int id, Func<KullaniciBaglami, Task<Sonuc>> islem, string basariMesaji)
    {
        var sonuc = await islem(await baglamlar.OlusturAsync(User));
        switch (sonuc.Hata)
        {
            case HataTuru.Bulunamadi: return NotFound();
            case HataTuru.Yetkisiz: return Forbid();
            case null: TempData["Bilgi"] = basariMesaji; break;
            default: TempData["Hata"] = sonuc.Mesaj; break;
        }
        return RedirectToAction(nameof(Detay), new { id });
    }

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
                .Select(h => new SelectListItem($"{h.Ad} ({h.SureDakika} dk, {h.Ucret:C})", h.Id.ToString(), h.Id == hizmetId))
                .ToList()
        };
    }
}
