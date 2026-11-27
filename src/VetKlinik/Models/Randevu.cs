using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;

    public DateTime Baslangic { get; set; }
    // Oluşturma anında Baslangic + Hizmet.SureDakika olarak hesaplanır ve saklanır.
    public DateTime Bitis { get; set; }

    // Oluşturma anındaki hizmet ücreti; hizmetin fiyatı sonradan değişse de korunur.
    [Precision(10, 2)]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [MaxLength(300)]
    public string? RedNedeni { get; set; }

    public DateTime OlusturmaTarihi { get; set; }

    public MuayeneNotu? MuayeneNotu { get; set; }
}
