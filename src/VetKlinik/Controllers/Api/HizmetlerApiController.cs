using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController, Route("api/hizmetler"), AllowAnonymous]
public class HizmetlerApiController(HizmetService hizmetler) : ControllerBase
{
    // Yalnızca aktif hizmetler (spec §6).
    [HttpGet]
    public async Task<List<HizmetDto>> Listele() =>
        (await hizmetler.ListeleAsync(yalnizcaAktifler: true)).Select(HizmetDto.Olustur).ToList();
}
