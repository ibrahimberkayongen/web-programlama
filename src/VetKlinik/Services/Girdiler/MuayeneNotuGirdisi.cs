using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Services.Girdiler;

public class MuayeneNotuGirdisi
{
    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(500, ErrorMessage = "Teşhis en fazla 500 karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string Teshis { get; set; } = "";

    [StringLength(1000, ErrorMessage = "Tedavi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(2000, ErrorMessage = "Notlar en fazla 2000 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }
}
