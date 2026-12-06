using VetKlinik.Models;

namespace VetKlinik.Dtos;

public sealed record IdAd(int Id, string Ad);

// E-posta ve telefon bilinçli olarak yok: uç herkese açık.
public sealed record VeterinerDto(int Id, string AdSoyad, string Unvan, string? Biyografi,
    List<IdAd> Uzmanliklar, List<IdAd> Hizmetler)
{
    public static VeterinerDto Olustur(Veteriner v) => new(
        v.Id, v.Kullanici.AdSoyad, v.Unvan, v.Biyografi,
        v.Uzmanliklar.Select(u => new IdAd(u.Id, u.Ad)).ToList(),
        v.Hizmetler.Where(h => h.AktifMi).Select(h => new IdAd(h.Id, h.Ad)).ToList());
}
