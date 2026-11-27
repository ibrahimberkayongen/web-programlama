using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VetKlinik.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    public string SahipId { get; set; } = "";
    public Kullanici Sahip { get; set; } = null!;

    [MaxLength(50)]
    public string Ad { get; set; } = "";

    [MaxLength(30)]
    public string Tur { get; set; } = "";

    [MaxLength(50)]
    public string? Irk { get; set; }

    public DateOnly DogumTarihi { get; set; }

    [Precision(6, 2)]
    public decimal Kilo { get; set; }

    [MaxLength(200)]
    public string? FotografYolu { get; set; }

    public List<AsiKaydi> AsiKayitlari { get; set; } = [];
    public List<Randevu> Randevular { get; set; } = [];
}
