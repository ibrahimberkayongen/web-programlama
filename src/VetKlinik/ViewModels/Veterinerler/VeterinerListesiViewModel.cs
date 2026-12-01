using VetKlinik.Models;

namespace VetKlinik.ViewModels.Veterinerler;

public class VeterinerListesiViewModel
{
    public List<Veteriner> Veterinerler { get; init; } = [];
    public List<UzmanlikAlani> Uzmanliklar { get; init; } = [];
    public List<Hizmet> Hizmetler { get; init; } = [];
    public int? UzmanlikId { get; init; }
    public int? HizmetId { get; init; }
}
