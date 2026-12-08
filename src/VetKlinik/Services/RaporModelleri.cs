using VetKlinik.Models;

namespace VetKlinik.Services;

// Spec §6 rapor tanımı: sayıma Onaylandı + Tamamlandı girer, ciro yalnızca Tamamlandı randevuların ücretidir.
public sealed record HizmetCiroSatiri(
    int HizmetId, string HizmetAdi, int RandevuSayisi, int OnaylananSayisi, int TamamlananSayisi, decimal Ciro);

// Admin paneli üst kısmı. BuAyCiro, HizmetCiroAsync'in bu ayın aralığıyla toplamıdır (rapor sayfasıyla tutarlı).
public sealed record PanelOzeti(
    int UyeSayisi, int VeterinerSayisi, int HayvanSayisi, int BekleyenRandevuSayisi,
    decimal BuAyCiro, List<Randevu> BugunkuRandevular);
