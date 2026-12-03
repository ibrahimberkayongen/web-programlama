using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using VetKlinik.Models;

namespace VetKlinik.Services.Girdiler;

public class EvcilHayvanGirdisi
{
    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(30, ErrorMessage = "Tür en fazla 30 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = "";

    [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum tarihi")]
    public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(typeof(decimal), "0", "500", ErrorMessage = "Kilo 0-500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [Display(Name = "Fotoğraf (jpg, png, webp; en fazla 2 MB)")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    public static EvcilHayvanGirdisi Kopyala(EvcilHayvan h) => new()
    {
        Ad = h.Ad,
        Tur = h.Tur,
        Irk = h.Irk,
        DogumTarihi = h.DogumTarihi,
        Kilo = h.Kilo
    };
}
