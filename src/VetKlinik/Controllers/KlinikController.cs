using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;
using VetKlinik.ViewModels.Klinik;

namespace VetKlinik.Controllers;

// Spec yetki matrisi: hizmet, uzmanlık ve çalışma saatlerini Veteriner ve Üye "okur";
// ziyaretçiler de görebilir.
public class KlinikController(
    HizmetService hizmetler,
    UzmanlikService uzmanliklar,
    CalismaSaatiService saatler,
    IConfiguration ayarlar) : Controller
{
    public async Task<IActionResult> Index() => View(new KlinikViewModel
    {
        Ad = ayarlar["Klinik:Ad"] ?? "",
        Adres = ayarlar["Klinik:Adres"] ?? "",
        Telefon = ayarlar["Klinik:Telefon"] ?? "",
        Hizmetler = await hizmetler.ListeleAsync(yalnizcaAktifler: true),
        Uzmanliklar = await uzmanliklar.ListeleAsync(),
        CalismaSaatleri = await saatler.ListeleAsync()
    });
}
