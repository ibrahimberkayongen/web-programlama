using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Auth;

// Spec §5: MVC → Identity cookie; /api → cookie ya da MCP anahtarı; /mcp → yalnızca MCP anahtarı.
public static class McpAnahtarSemasi
{
    public const string Ad = "McpAnahtari";
    public const string CookieVeyaAnahtar = "CookieVeyaMcpAnahtari";
    public const string Politika = "YalnizcaMcpAnahtari";

    // "Authorization: Bearer vk_..." başlığındaki ham anahtar; başlık yoksa ya da Bearer değilse null.
    public static string? BearerAnahtari(HttpRequest istek)
    {
        string? baslik = istek.Headers.Authorization;
        return baslik is not null && baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? baslik["Bearer ".Length..].Trim()
            : null;
    }

    // Policy scheme seçicisi: /api'de Bearer başlığı varsa anahtar şeması, diğer her durumda cookie.
    public static string Sec(HttpContext c) =>
        c.Request.Path.StartsWithSegments("/api") && BearerAnahtari(c.Request) is not null
            ? Ad
            : IdentityConstants.ApplicationScheme;
}
