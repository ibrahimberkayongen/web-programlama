using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.ViewModels.Musaitlik;

public class MusaitlikSayfasiViewModel
{
    public Veteriner Veteriner { get; init; } = null!;
    public List<MusaitlikAraligi> Araliklar { get; init; } = [];
    public List<KlinikCalismaSaati> KlinikSaatleri { get; init; } = [];
    public MusaitlikGirdisi Yeni { get; init; } = new();
}
