using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Services;

namespace VetKlinik.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController(RaporService raporlar, KullaniciBaglamiSaglayici baglamlar) : Controller
{
    // Dashboard: sayı kartları, bugünün randevuları ve yönetim bağlantıları.
    public async Task<IActionResult> Index()
    {
        var sonuc = await raporlar.PanelOzetiAsync(await baglamlar.OlusturAsync(User));
        if (!sonuc.BasariliMi) return Forbid();
        return View(sonuc.Deger);
    }
}
