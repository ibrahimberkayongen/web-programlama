using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Services.Girdiler;

public class HizmetGirdisi
{
    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Hizmet adı 2-100 karakter olmalıdır.")]
    [Display(Name = "Hizmet adı")]
    public string Ad { get; set; } = "";

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5-480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; } = 30;

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(typeof(decimal), "0", "100000", ErrorMessage = "Ücret 0-100000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif (randevu alınabilir)")]
    public bool AktifMi { get; set; } = true;

    public static HizmetGirdisi Kopyala(Hizmet h) => new()
    {
        Ad = h.Ad,
        Aciklama = h.Aciklama,
        SureDakika = h.SureDakika,
        Ucret = h.Ucret,
        AktifMi = h.AktifMi
    };
}
