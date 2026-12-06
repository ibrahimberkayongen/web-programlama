using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

// Spec §4 tablosunun API sütunu: Sonuc hatası → ProblemDetails gövdeli durum kodu.
public static class ApiSonucUzantilari
{
    public static ActionResult? HataSonucu(this ControllerBase c, Sonuc sonuc) =>
        sonuc.Hata switch
        {
            null => null,
            HataTuru.Bulunamadi => c.Problem(detail: sonuc.Mesaj, statusCode: StatusCodes.Status404NotFound),
            HataTuru.Gecersiz => c.Problem(detail: sonuc.Mesaj, statusCode: StatusCodes.Status400BadRequest),
            HataTuru.Cakisma => c.Problem(detail: sonuc.Mesaj, statusCode: StatusCodes.Status409Conflict),
            HataTuru.Yetkisiz => c.Problem(detail: sonuc.Mesaj, statusCode: StatusCodes.Status403Forbidden),
            _ => c.Problem(detail: sonuc.Mesaj)
        };
}
