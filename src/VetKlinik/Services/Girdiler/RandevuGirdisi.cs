using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Services.Girdiler;

// Randevu alma formunda saat düğmesinin gönderdiği alanlar; Faz 4'te API ve MCP de kullanır.
public class RandevuGirdisi
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Randevu saati seçiniz.")]
    [Display(Name = "Randevu saati")]
    public DateTime Baslangic { get; set; }
}
