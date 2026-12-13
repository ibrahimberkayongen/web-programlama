using VetKlinik.Models;

namespace VetKlinik.ViewModels.Home;

public class AnaSayfaViewModel
{
    public string Ad { get; init; } = "";
    public string Adres { get; init; } = "";
    public string Telefon { get; init; } = "";
    public List<Hizmet> OneCikanHizmetler { get; init; } = [];
    public int HizmetSayisi { get; init; }
    public List<Veteriner> Hekimler { get; init; } = [];
    public int HekimSayisi { get; init; }
    public KlinikCalismaSaati? Bugun { get; init; }
}
