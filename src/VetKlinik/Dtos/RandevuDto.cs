using VetKlinik.Models;

namespace VetKlinik.Dtos;

public sealed record MuayeneNotuDto(string Teshis, string? Tedavi, string? Notlar);

// MuayeneNotu yalnızca tekil getirmede dolar (liste sorgusu notu yüklemez).
public sealed record RandevuDto(int Id, int EvcilHayvanId, string EvcilHayvan, int VeterinerId, string Veteriner,
    int HizmetId, string Hizmet, DateTime Baslangic, DateTime Bitis, decimal Ucret, RandevuDurumu Durum,
    string? RedNedeni, MuayeneNotuDto? MuayeneNotu)
{
    public static RandevuDto Olustur(Randevu r) => new(
        r.Id, r.EvcilHayvanId, r.EvcilHayvan.Ad, r.VeterinerId, r.Veteriner.Kullanici.AdSoyad,
        r.HizmetId, r.Hizmet.Ad, r.Baslangic, r.Bitis, r.Ucret, r.Durum, r.RedNedeni,
        r.MuayeneNotu is { } n ? new MuayeneNotuDto(n.Teshis, n.Tedavi, n.Notlar) : null);
}

public sealed record RedIstegi(string? RedNedeni);
