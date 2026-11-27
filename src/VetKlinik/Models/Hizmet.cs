using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

public class Hizmet
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Ad { get; set; } = "";

    [MaxLength(500)]
    public string? Aciklama { get; set; }

    public int SureDakika { get; set; }

    [Precision(10, 2)]
    public decimal Ucret { get; set; }

    public bool AktifMi { get; set; } = true;

    public List<Veteriner> Veterinerler { get; set; } = [];
}
