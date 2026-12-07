using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Auth;

// "Authorization: Bearer vk_..." başlığını okur, anahtarı McpAnahtariService ile doğrular.
// Başlık yoksa NoResult (başka şema denenebilir); geçersiz/iptal edilmiş anahtar → Fail → 401.
public class McpAnahtarHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> secenekler,
    ILoggerFactory gunluk,
    UrlEncoder kodlayici,
    McpAnahtariService anahtarlar,
    IUserClaimsPrincipalFactory<Kullanici> kimlikFabrikasi)
    : AuthenticationHandler<AuthenticationSchemeOptions>(secenekler, gunluk, kodlayici)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var ham = McpAnahtarSemasi.BearerAnahtari(Request);
        if (string.IsNullOrEmpty(ham)) return AuthenticateResult.NoResult();

        var kullanici = await anahtarlar.DogrulaAsync(ham);
        if (kullanici is null) return AuthenticateResult.Fail("Geçersiz ya da iptal edilmiş MCP anahtarı.");

        // Roller, cookie girişindeki gibi Identity'nin fabrikasıyla claim'e çevrilir. Kimlik türü şema adıdır;
        // ApiAntiforgery cookie ile gelen isteği Bearer ile gelenden bu alana bakarak ayırır.
        var asil = await kimlikFabrikasi.CreateAsync(kullanici);
        var kimlik = new ClaimsIdentity(asil.Claims, Scheme.Name, ClaimTypes.Name, ClaimTypes.Role);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), Scheme.Name));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer";
        return Task.CompletedTask;
    }
}
