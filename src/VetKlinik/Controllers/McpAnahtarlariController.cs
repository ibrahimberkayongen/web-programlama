using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// "MCP Anahtarlarım": her rol kendi anahtarlarını yönetir. Ham anahtar yalnızca oluşturulduğu
// istekten sonraki sayfada, TempData ile bir kez gösterilir.
[Authorize]
public class McpAnahtarlariController(McpAnahtariService anahtarlar, KullaniciBaglamiSaglayici baglamlar) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await anahtarlar.ListeleAsync(await baglamlar.OlusturAsync(User)));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var sonuc = await anahtarlar.OlusturAsync(await baglamlar.OlusturAsync(User));
        if (sonuc.BasariliMi) TempData["YeniAnahtar"] = sonuc.Deger;
        else TempData["Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var sonuc = await anahtarlar.IptalAsync(await baglamlar.OlusturAsync(User), id);
        if (sonuc.Hata == HataTuru.Bulunamadi) return NotFound();

        if (sonuc.BasariliMi) TempData["Bilgi"] = "Anahtar iptal edildi; bu anahtarla yapılan istekler artık reddedilir.";
        else TempData["Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }
}
