using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Dtos;

public sealed record AsiDto(int Id, string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi, string? Veteriner)
{
    public static AsiDto Olustur(AsiKaydi a) =>
        new(a.Id, a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi, a.Veteriner?.Kullanici.AdSoyad);
}

public sealed record AsiTakvimiDto(List<AsiDto> Gecmis, List<AsiDto> Yaklasan)
{
    public static AsiTakvimiDto Olustur(AsiTakvimi t) =>
        new(t.Gecmis.Select(AsiDto.Olustur).ToList(), t.Yaklasan.Select(AsiDto.Olustur).ToList());
}
