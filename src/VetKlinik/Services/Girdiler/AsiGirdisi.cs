using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Services.Girdiler;

public class AsiGirdisi
{
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = "";

    [Required(ErrorMessage = "Yapılma tarihi zorunludur.")]
    [Display(Name = "Yapılma tarihi")]
    public DateOnly YapilmaTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Sonraki doz tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public static AsiGirdisi Kopyala(AsiKaydi a) => new()
    {
        AsiAdi = a.AsiAdi,
        YapilmaTarihi = a.YapilmaTarihi,
        SonrakiDozTarihi = a.SonrakiDozTarihi
    };
}
