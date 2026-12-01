using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Services.Girdiler;

public class MusaitlikGirdisi
{
    [Required(ErrorMessage = "Gün seçin.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; } = new(12, 0);

    public static MusaitlikGirdisi Kopyala(MusaitlikAraligi a) => new()
    {
        Gun = a.Gun,
        Baslangic = a.Baslangic,
        Bitis = a.Bitis
    };
}
