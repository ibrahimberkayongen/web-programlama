using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Services.Girdiler;

public class UzmanlikGirdisi
{
    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Uzmanlık adı 2-100 karakter olmalıdır.")]
    [Display(Name = "Uzmanlık adı")]
    public string Ad { get; set; } = "";

    public static UzmanlikGirdisi Kopyala(UzmanlikAlani u) => new() { Ad = u.Ad };
}
