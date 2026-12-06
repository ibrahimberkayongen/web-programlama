using VetKlinik.Models;

namespace VetKlinik.Dtos;

public sealed record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret)
{
    public static HizmetDto Olustur(Hizmet h) => new(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);
}
