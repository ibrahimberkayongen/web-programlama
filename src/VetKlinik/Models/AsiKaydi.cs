using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class AsiKaydi
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [MaxLength(100)]
    public string AsiAdi { get; set; } = "";

    public DateOnly YapilmaTarihi { get; set; }
    public DateOnly? SonrakiDozTarihi { get; set; }
    

    public int? VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }
}
