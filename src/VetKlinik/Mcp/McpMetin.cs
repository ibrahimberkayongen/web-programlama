using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Araç çıktıları düz Türkçe metindir; tarih biçimleri ve hayvan özeti tek yerde.
public static class McpMetin
{
    public static DateOnly Bugun(TimeProvider zaman) => DateOnly.FromDateTime(zaman.GetLocalNow().DateTime);
    public static string Tarih(DateOnly t) => t.ToString("dd.MM.yyyy");
    public static string Zaman(DateTime t) => t.ToString("dd.MM.yyyy HH:mm");
    public static string Hata(Sonuc s) => s.Mesaj ?? "İşlem tamamlanamadı.";

    public static string Yas(DateOnly dogum, DateOnly bugun)
    {
        var ay = (bugun.Year - dogum.Year) * 12 + bugun.Month - dogum.Month - (bugun.Day < dogum.Day ? 1 : 0);
        return ay >= 12 ? $"{ay / 12} yaşında" : $"{Math.Max(ay, 0)} aylık";
    }

    public static string Hayvan(EvcilHayvan h, DateOnly bugun) =>
        $"{h.Ad}: {h.Tur}{(string.IsNullOrWhiteSpace(h.Irk) ? "" : ", " + h.Irk)}, {Yas(h.DogumTarihi, bugun)}";
}
