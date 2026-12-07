using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Auth;

// /api'ye oturum çereziyle gelen yazma istekleri (POST/PUT/PATCH/DELETE) antiforgery başlığı ister.
// Bearer (MCP anahtarı) ile gelenler istemez: tarayıcı başka bir siteden Authorization başlığını
// kendiliğinden eklemez, bu yüzden CSRF riski yoktur. Gövdesiz onayla/iptal uçları da böylece korunur.
public static class ApiAntiforgery
{
    public static async Task Denetle(HttpContext c, RequestDelegate sonraki)
    {
        if (CookieIleYazmaMi(c) && !await c.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(c))
        {
            await Results.Problem(
                    title: "Geçersiz istek",
                    statusCode: StatusCodes.Status400BadRequest,
                    detail: "Oturum çereziyle yapılan API isteklerinde RequestVerificationToken başlığı zorunludur. " +
                            "Alternatif: Authorization: Bearer <MCP anahtarı>.")
                .ExecuteAsync(c);
            return;
        }
        await sonraki(c);
    }

    private static bool CookieIleYazmaMi(HttpContext c) =>
        c.Request.Path.StartsWithSegments("/api")
        && !(HttpMethods.IsGet(c.Request.Method) || HttpMethods.IsHead(c.Request.Method)
             || HttpMethods.IsOptions(c.Request.Method) || HttpMethods.IsTrace(c.Request.Method))
        && c.User.Identity?.AuthenticationType == IdentityConstants.ApplicationScheme;
}
