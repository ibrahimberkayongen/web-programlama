namespace VetKlinik.Models;

public static class RandevuDurumuUzantilari
{
    public static string TurkceAd(this RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "Onay bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal edildi",
        _ => d.ToString()
    };

    // Durum rozeti sınıfları (site.css → .vk-durum-*).
    public static string RozetSinifi(this RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "vk-durum vk-durum-bekliyor",
        RandevuDurumu.Onaylandi => "vk-durum vk-durum-onaylandi",
        RandevuDurumu.Tamamlandi => "vk-durum vk-durum-tamamlandi",
        RandevuDurumu.Reddedildi => "vk-durum vk-durum-reddedildi",
        _ => "vk-durum vk-durum-iptal"
    };
}
