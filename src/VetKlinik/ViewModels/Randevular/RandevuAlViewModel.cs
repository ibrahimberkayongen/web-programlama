using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Services;

namespace VetKlinik.ViewModels.Randevular;

// Randevu al sayfası: 1. adımda seçimler (GET), 2. adımda hekim bazında boş saatler.
public class RandevuAlViewModel
{
    public int? HayvanId { get; set; }
    public int? HizmetId { get; set; }
    public DateOnly? Tarih { get; set; }

    public List<SelectListItem> Hayvanlar { get; set; } = [];
    public List<SelectListItem> Hizmetler { get; set; } = [];

    // null: henüz arama yapılmadı.
    public List<HekimUygunSaatleri>? Saatler { get; set; }
}
