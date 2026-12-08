using VetKlinik.Services;

namespace VetKlinik.Dtos;

public sealed record HizmetCiroDto(
    int HizmetId, string HizmetAdi, int RandevuSayisi, int OnaylananSayisi, int TamamlananSayisi, decimal Ciro)
{
    public static HizmetCiroDto Olustur(HizmetCiroSatiri s) =>
        new(s.HizmetId, s.HizmetAdi, s.RandevuSayisi, s.OnaylananSayisi, s.TamamlananSayisi, s.Ciro);
}
