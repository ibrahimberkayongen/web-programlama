using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

// Spec §4 tablosunun MVC sütunu:
// Bulunamadi → 404 sayfası, Yetkisiz → Forbid (erişim engellendi sayfası),
// Gecersiz / Cakisma → mesaj ModelState'e yazılır ve form yeniden gösterilir.
public static class SonucUzantilari
{
    public static IActionResult HatayiGoster(this Controller c, Sonuc sonuc, Func<IActionResult> formuGoster) =>
        HataSonucu(c, sonuc) ?? formuGoster();

    public static async Task<IActionResult> HatayiGosterAsync(
        this Controller c, Sonuc sonuc, Func<Task<IActionResult>> formuGoster) =>
        HataSonucu(c, sonuc) ?? await formuGoster();

    private static IActionResult? HataSonucu(Controller c, Sonuc sonuc)
    {
        switch (sonuc.Hata)
        {
            case HataTuru.Bulunamadi:
                return c.NotFound();
            case HataTuru.Yetkisiz:
                return c.Forbid();
            default:
                c.ModelState.AddModelError(string.Empty, sonuc.Mesaj ?? "İşlem tamamlanamadı.");
                return null;
        }
    }
}
