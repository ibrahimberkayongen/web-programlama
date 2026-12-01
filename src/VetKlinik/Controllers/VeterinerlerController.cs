using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;
using VetKlinik.ViewModels.Veterinerler;

namespace VetKlinik.Controllers;

// Spec yetki matrisi: hekim listesini herkes okur (Faz 4'teki GET /api/veterinerler ile aynı veri).
public class VeterinerlerController(
    VeterinerService veterinerler,
    MusaitlikService musaitlik,
    UzmanlikService uzmanliklar,
    HizmetService hizmetler) : Controller
{
    public async Task<IActionResult> Index(int? uzmanlikId, int? hizmetId) => View(new VeterinerListesiViewModel
    {
        Veterinerler = await veterinerler.ListeleAsync(uzmanlikId, hizmetId),
        Uzmanliklar = await uzmanliklar.ListeleAsync(),
        Hizmetler = await hizmetler.ListeleAsync(yalnizcaAktifler: true),
        UzmanlikId = uzmanlikId,
        HizmetId = hizmetId
    });

    public async Task<IActionResult> Detay(int id)
    {
        var veteriner = await veterinerler.GetirAsync(id);
        if (veteriner is null) return NotFound();

        return View(new VeterinerDetayViewModel
        {
            Veteriner = veteriner,
            Araliklar = await musaitlik.ListeleAsync(id)
        });
    }
}
