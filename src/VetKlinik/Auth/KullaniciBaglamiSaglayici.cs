using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;

namespace VetKlinik.Auth;

// Giriş yapmış kullanıcının ClaimsPrincipal'ından KullaniciBaglami üretir.
// Rol bilgisi cookie'deki claim'lerden, VeterinerId ise Veterinerler tablosundan gelir.
public class KullaniciBaglamiSaglayici(AppDbContext db)
{
    public async Task<KullaniciBaglami> OlusturAsync(ClaimsPrincipal kullanici)
    {
        var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Giriş yapmamış kullanıcı için bağlam oluşturulamaz.");

        var veterinerMi = kullanici.IsInRole(Roller.Veteriner);
        int? veterinerId = veterinerMi
            ? await db.Veterinerler
                .Where(v => v.KullaniciId == kullaniciId)
                .Select(v => (int?)v.Id)
                .FirstOrDefaultAsync()
            : null;

        return new KullaniciBaglami(kullaniciId, kullanici.IsInRole(Roller.Admin), veterinerMi, veterinerId);
    }
}
