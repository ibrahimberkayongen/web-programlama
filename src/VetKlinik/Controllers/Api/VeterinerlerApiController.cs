using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController, Route("api/veterinerler"), AllowAnonymous]
public class VeterinerlerApiController(VeterinerService veterinerler) : ControllerBase
{
    // GET /api/veterinerler?uzmanlikId=&hizmetId=
    [HttpGet]
    public async Task<List<VeterinerDto>> Listele(int? uzmanlikId, int? hizmetId) =>
        (await veterinerler.ListeleAsync(uzmanlikId, hizmetId)).Select(VeterinerDto.Olustur).ToList();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var v = await veterinerler.GetirAsync(id);
        if (v is null) return Problem(detail: "Veteriner bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        return VeterinerDto.Olustur(v);
    }
}
