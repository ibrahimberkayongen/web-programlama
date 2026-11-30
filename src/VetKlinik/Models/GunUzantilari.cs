using System.Globalization;

namespace VetKlinik.Models;

public static class GunUzantilari
{
    private static readonly CultureInfo Tr = new("tr-TR");

    // Ekranlarda hafta Pazartesi'den başlar (DayOfWeek'te Pazar = 0).
    public static readonly DayOfWeek[] HaftaGunleri =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public static string TurkceAd(this DayOfWeek gun) => Tr.DateTimeFormat.GetDayName(gun);

    // Pazartesi = 0 ... Pazar = 6; listeleri sıralamak için.
    public static int HaftaSirasi(this DayOfWeek gun) => ((int)gun + 6) % 7;
}
