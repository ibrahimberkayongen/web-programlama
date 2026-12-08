using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController, Route("api/raporlar"), Authorize(Roles = Roller.Admin)]
public class RaporlarApiController(RaporService raporlar, KullaniciBaglamiSaglayici baglamlar) : ControllerBase
{
    // Hizmet başına randevu sayısı ve ciro (spec §6). Ters aralık → 400 ProblemDetails.
    // Admin rapor sayfası bu ucu jQuery ile çağırır; GET olduğu için antiforgery başlığı istenmez.
    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<List<HizmetCiroDto>>> HizmetCiro(DateOnly? baslangic, DateOnly? bitis)
    {
        var sonuc = await raporlar.HizmetCiroAsync(await baglamlar.OlusturAsync(User), baslangic, bitis);
        if (this.HataSonucu(sonuc) is { } hata) return hata;
        return sonuc.Deger!.Select(HizmetCiroDto.Olustur).ToList();
    }
}
