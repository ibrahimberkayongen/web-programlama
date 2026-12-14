using Microsoft.AspNetCore.Html;

namespace VetKlinik.Gorunum;

// Görünümlerde ikon çizmek için: @Ikon.Svg("takvim").
// İkonların hepsi wwwroot/img/ikonlar.svg dosyasındaki <symbol>'lerdir; <use> ile o dosyaya bağlanır.
// aria-hidden: ikon yalnız süs, yanındaki yazı okunur.
public static class Ikon
{
    public const string SpriteYolu = "/img/ikonlar.svg";

    public static IHtmlContent Svg(string ad, string? ekSinif = null) =>
        new HtmlString(
            $"<svg class=\"vk-ikon {ekSinif}\" aria-hidden=\"true\" focusable=\"false\">" +
            $"<use href=\"{SpriteYolu}#{ad}\"></use></svg>");
}
