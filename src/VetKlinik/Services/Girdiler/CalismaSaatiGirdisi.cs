using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Services.Girdiler;

public class CalismaSaatiGirdisi
{
    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış")]
    public TimeOnly Acilis { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış")]
    public TimeOnly Kapanis { get; set; }

    [Display(Name = "Bu gün klinik kapalı")]
    public bool KapaliMi { get; set; }

    public static CalismaSaatiGirdisi Kopyala(KlinikCalismaSaati s) => new()
    {
        Acilis = s.Acilis,
        Kapanis = s.Kapanis,
        KapaliMi = s.KapaliMi
    };
}
