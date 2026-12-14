using System.Globalization;

namespace VetKlinik.Gorunum;

// Evcil hayvan sayfalarında gösterilen küçük metinler.
public static class HayvanGorunumu
{
    // Doğum tarihinden okunur yaş: 1 yaş ve üstü "3 yaşında", altı "8 aylık".
    public static string YasMetni(DateOnly dogum, DateOnly bugun)
    {
        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month;
        if (bugun.Day < dogum.Day) ay--;   // bu ayın doğum günü henüz gelmedi

        if (ay >= 12) return $"{ay / 12} yaşında";
        return ay >= 1 ? $"{ay} aylık" : "1 aylıktan küçük";
    }

    // Tür serbest metin (formda "Kedi", "Köpek" önerilir); ikon adı wwwroot/img/ikonlar.svg'deki symbol id'sidir.
    public static string TurIkonu(string tur)
    {
        var kucuk = tur.Trim().ToLower(new CultureInfo("tr-TR"));
        return kucuk switch
        {
            "kedi" => "kedi",
            "köpek" => "kopek",
            _ => "pati"
        };
    }
}
