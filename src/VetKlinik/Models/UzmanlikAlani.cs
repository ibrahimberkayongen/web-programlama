using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class UzmanlikAlani
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Ad { get; set; } = "";

    public List<Veteriner> Veterinerler { get; set; } = [];
}
