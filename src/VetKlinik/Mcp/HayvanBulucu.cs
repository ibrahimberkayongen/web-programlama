using VetKlinik.Auth;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Spec §7: hayvan adı çağıranın hayvanları içinde aranır. Tek eşleşme → hayvan; hiç yoksa "bulunamadı";
// birden fazlaysa adaylar hayvanId ile listelenir ve hangisinin kastedildiği sorulur.
public static class HayvanBulucu
{
    public static async Task<(EvcilHayvan? Hayvan, string? Mesaj)> BulAsync(
        EvcilHayvanService hayvanlar, KullaniciBaglami baglam, string hayvanAdi, int? hayvanId)
    {
        var adaylar = await hayvanlar.AdaGoreBulAsync(baglam, hayvanAdi ?? "");
        if (hayvanId is int id) adaylar = adaylar.Where(h => h.Id == id).ToList();

        return adaylar.Count switch
        {
            1 => (adaylar[0], null),
            0 => (null, $"\"{hayvanAdi}\" adında hayvanınız bulunamadı. Hayvanlarınızı evcil_hayvanlarim aracıyla görebilirsiniz."),
            _ => (null, $"\"{hayvanAdi}\" adında {adaylar.Count} hayvanınız var. Hangisini kastettiğinizi hayvanId ile belirtin:\n" +
                        string.Join("\n", adaylar.Select(h =>
                            $"- hayvanId={h.Id}: {h.Ad} ({h.Tur}{(string.IsNullOrWhiteSpace(h.Irk) ? "" : ", " + h.Irk)}, doğum {McpMetin.Tarih(h.DogumTarihi)})")))
        };
    }
}
