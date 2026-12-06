using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController, Route("api/evcil-hayvanlar"), Authorize]
public class EvcilHayvanlarApiController(EvcilHayvanService hayvanlar, KullaniciBaglamiSaglayici baglamlar) : ControllerBase
{
    // Sahip, ilgili Veteriner ve Admin görür; diğerleri için kayıt "yok" sayılır (404).
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var takvim = await hayvanlar.AsiTakvimiGetirAsync(await baglamlar.OlusturAsync(User), id);
        if (takvim is null) return Problem(detail: "Evcil hayvan bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        return AsiTakvimiDto.Olustur(takvim);
    }
}
