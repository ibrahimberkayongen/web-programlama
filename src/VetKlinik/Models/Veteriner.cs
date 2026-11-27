using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class Veteriner
{
    public int Id { get; set; }

    [MaxLength(50)]
    public string Unvan { get; set; } = "Vet. Hek.";

    [MaxLength(1000)]
    public string? Biyografi { get; set; }

    public string KullaniciId { get; set; } = "";
    public Kullanici Kullanici { get; set; } = null!;

    public List<UzmanlikAlani> Uzmanliklar { get; set; } = [];
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<MusaitlikAraligi> MusaitlikAraliklari { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
