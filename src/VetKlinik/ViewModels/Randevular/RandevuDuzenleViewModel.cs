using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.ViewModels.Randevular;

// Tarih değiştirme sayfası: mevcut randevu özeti, seçilen yeni gün ve o günün boş saatleri.
public class RandevuDuzenleViewModel
{
    public required Randevu Randevu { get; init; }
    public DateOnly? Tarih { get; init; }

    // null: henüz gün seçilmedi.
    public List<HekimUygunSaatleri>? Saatler { get; set; }
}
