using VetKlinik.Auth;

namespace VetKlinik.Mcp;

// MCP aracını çağıran kullanıcı. /mcp yalnızca MCP anahtarıyla açıldığı için HttpContext.User
// anahtarın sahibidir. Araçlar bu bağlamla servisi çağırır; yetki kuralları serviste kalır.
public class McpKullanici(IHttpContextAccessor erisim, KullaniciBaglamiSaglayici baglamlar)
{
    public Task<KullaniciBaglami> BaglamAsync() =>
        baglamlar.OlusturAsync(erisim.HttpContext?.User
            ?? throw new InvalidOperationException("MCP isteği HTTP bağlamı dışında çalıştı."));
}
