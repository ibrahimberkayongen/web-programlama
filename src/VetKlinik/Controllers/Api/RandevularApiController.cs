using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Controllers.Api;

[ApiController, Route("api/randevular"), Authorize]
public class RandevularApiController(RandevuService randevular, KullaniciBaglamiSaglayici baglamlar) : ControllerBase
{
    // Rol bazlı: Admin tümü, Veteriner kendisininkiler, Üye kendi hayvanlarınınkiler.
    [HttpGet]
    public async Task<List<RandevuDto>> Listele(RandevuDurumu? durum, DateOnly? baslangic, DateOnly? bitis) =>
        (await randevular.ListeleAsync(await Baglam(), durum, baslangic, bitis)).Select(RandevuDto.Olustur).ToList();

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await randevular.GetirAsync(await Baglam(), id);
        if (r is null) return Problem(detail: "Randevu bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        return RandevuDto.Olustur(r);
    }

    // 201 + Location: /api/randevular/{id}. Hatalar: 400 / 404 / 409 (öneri mesajda), Veteriner → 403.
    [HttpPost, Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuGirdisi girdi)
    {
        var baglam = await Baglam();
        var sonuc = await randevular.OlusturAsync(baglam, girdi);
        if (this.HataSonucu(sonuc) is { } hata) return hata;

        var r = await randevular.GetirAsync(baglam, sonuc.Deger);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Deger }, RandevuDto.Olustur(r!));
    }

    [HttpPost("{id:int}/onayla"), Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public Task<ActionResult<RandevuDto>> Onayla(int id) => IslemAsync(id, b => randevular.OnaylaAsync(b, id));

    [HttpPost("{id:int}/reddet"), Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public Task<ActionResult<RandevuDto>> Reddet(int id, RedIstegi istek) =>
        IslemAsync(id, b => randevular.ReddetAsync(b, id, istek.RedNedeni));

    [HttpPost("{id:int}/iptal"), Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public Task<ActionResult<RandevuDto>> Iptal(int id) => IslemAsync(id, b => randevular.IptalAsync(b, id));

    // Durum geçişi: kurallar serviste; başarılıysa randevunun güncel hâli döner.
    private async Task<ActionResult<RandevuDto>> IslemAsync(int id, Func<KullaniciBaglami, Task<Sonuc>> islem)
    {
        var baglam = await Baglam();
        if (this.HataSonucu(await islem(baglam)) is { } hata) return hata;
        return RandevuDto.Olustur((await randevular.GetirAsync(baglam, id))!);
    }

    private Task<KullaniciBaglami> Baglam() => baglamlar.OlusturAsync(User);
}
