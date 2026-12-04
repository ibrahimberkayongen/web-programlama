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

    // Bootstrap rozet rengi.
    public static string RozetSinifi(this RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "text-bg-warning",
        RandevuDurumu.Onaylandi => "text-bg-primary",
        RandevuDurumu.Tamamlandi => "text-bg-success",
        _ => "text-bg-secondary"
    };
}
