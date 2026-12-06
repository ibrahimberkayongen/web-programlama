using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace VetKlinik.Auth;

// Spec §5: /api isteklerinde giriş sayfasına yönlendirme yok; 401 (giriş yok) ya da 403 (rol yetmiyor).
// Gövde, /api için açılan UseStatusCodePages tarafından ProblemDetails JSON olarak yazılır.
public static class ApiCookieOlaylari
{
    public static void Uygula(CookieAuthenticationEvents olaylar)
    {
        olaylar.OnRedirectToLogin = ctx => Yanitla(ctx, StatusCodes.Status401Unauthorized);
        olaylar.OnRedirectToAccessDenied = ctx => Yanitla(ctx, StatusCodes.Status403Forbidden);
    }

    private static Task Yanitla(RedirectContext<CookieAuthenticationOptions> ctx, int kod)
    {
        if (ctx.Request.Path.StartsWithSegments("/api"))
            ctx.Response.StatusCode = kod;
        else
            ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    }
}
