using VetKlinik.Models;

namespace VetKlinik.ViewModels.Veterinerler;

public class VeterinerDetayViewModel
{
    public Veteriner Veteriner { get; init; } = null!;
    public List<MusaitlikAraligi> Araliklar { get; init; } = [];
}
