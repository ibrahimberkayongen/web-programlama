using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class MuayeneNotu
{
    public int Id { get; set; }
    public int RandevuId { get; set; }
    public Randevu Randevu { get; set; } = null!;

    [MaxLength(500)]
    public string Teshis { get; set; } = "";

    [MaxLength(1000)]
    public string? Tedavi { get; set; }

    [MaxLength(2000)]
    public string? Notlar { get; set; }

    public DateTime OlusturmaTarihi { get; set; }
}
