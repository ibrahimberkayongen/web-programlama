using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController, Route("api/uygun-saatler"), Authorize]
public class UygunSaatlerApiController(RandevuService randevular) : ControllerBase
{
    // Randevu formu ve (Gün 10) MCP uygun_saatler aynı servis metodunu kullanır.
    // Eksik parametre → [ApiController] otomatik 400 ValidationProblem.
    [HttpGet]
    public Task<List<HekimUygunSaatleri>> Getir(
        [FromQuery, Required(ErrorMessage = "hizmetId zorunludur.")] int? hizmetId,
        [FromQuery, Required(ErrorMessage = "tarih zorunludur (yyyy-MM-dd).")] DateOnly? tarih,
        [FromQuery] int? veterinerId) =>
        randevular.UygunSaatleriGetirAsync(hizmetId!.Value, tarih!.Value, veterinerId);
}
