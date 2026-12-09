using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels.Home;

namespace VetKlinik.Controllers;

public class HomeController(
    HizmetService hizmetler,
    VeterinerService veterinerler,
    IConfiguration ayarlar) : Controller
{
    private const int OneCikanHizmetSayisi = 6;
    private const int OneCikanHekimSayisi = 3;

    public async Task<IActionResult> Index()
    {
        var aktifHizmetler = await hizmetler.ListeleAsync(yalnizcaAktifler: true);
        var hekimler = await veterinerler.ListeleAsync();

        return View(new AnaSayfaViewModel
        {
            Ad = ayarlar["Klinik:Ad"] ?? "",
            Adres = ayarlar["Klinik:Adres"] ?? "",
            Telefon = ayarlar["Klinik:Telefon"] ?? "",
            OneCikanHizmetler = aktifHizmetler.Take(OneCikanHizmetSayisi).ToList(),
            HizmetSayisi = aktifHizmetler.Count,
            Hekimler = hekimler.Take(OneCikanHekimSayisi).ToList(),
            HekimSayisi = hekimler.Count
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // UseStatusCodePagesWithReExecute buraya yönlendirir; orijinal durum kodu korunur.
    public IActionResult Durum(int kod) => View(kod);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
