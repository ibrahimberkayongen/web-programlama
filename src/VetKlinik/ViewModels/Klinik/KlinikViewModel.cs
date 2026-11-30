using VetKlinik.Models;

namespace VetKlinik.ViewModels.Klinik;

public class KlinikViewModel
{
    public string Ad { get; init; } = "";
    public string Adres { get; init; } = "";
    public string Telefon { get; init; } = "";
    public List<Hizmet> Hizmetler { get; init; } = [];
    public List<UzmanlikAlani> Uzmanliklar { get; init; } = [];
    public List<KlinikCalismaSaati> CalismaSaatleri { get; init; } = [];
}
