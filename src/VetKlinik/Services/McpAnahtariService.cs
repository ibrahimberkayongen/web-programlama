using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Spec §5: MCP/REST istemcileri için kişisel anahtar. Ham anahtar yalnızca oluşturulduğunda döner;
// veritabanında SHA-256 hash'i ve listede tanımak için ilk 8 karakteri (önek) saklanır.
public class McpAnahtariService(AppDbContext db, TimeProvider zaman)
{
    public const int EtkinAnahtarSiniri = 5;
    private const string AnahtarOneki = "vk_";

    private DateTime Simdi => zaman.GetLocalNow().DateTime;

    public Task<List<McpAnahtari>> ListeleAsync(KullaniciBaglami baglam) =>
        db.McpAnahtarlari.AsNoTracking()
            .Where(a => a.KullaniciId == baglam.KullaniciId)
            .OrderByDescending(a => a.OlusturmaTarihi).ThenByDescending(a => a.Id)
            .ToListAsync();

    public async Task<Sonuc<string>> OlusturAsync(KullaniciBaglami baglam)
    {
        var etkin = await db.McpAnahtarlari.CountAsync(a => a.KullaniciId == baglam.KullaniciId && !a.IptalMi);
        if (etkin >= EtkinAnahtarSiniri)
            return Sonuc<string>.Basarisiz(HataTuru.Gecersiz,
                $"En fazla {EtkinAnahtarSiniri} etkin anahtarınız olabilir. Yeni anahtar için önce birini iptal edin.");

        // 32 bayt = 256 bit rastgelelik; tahmin edilemez, bu yüzden tuz (salt) gerekmez.
        var ham = AnahtarOneki + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        db.McpAnahtarlari.Add(new McpAnahtari
        {
            KullaniciId = baglam.KullaniciId,
            AnahtarHash = Hashle(ham),
            Onek = ham[..8],
            OlusturmaTarihi = Simdi
        });
        await db.SaveChangesAsync();
        return Sonuc<string>.Basarili(ham);
    }

    // Bearer şeması her istekte çağırır. Hash benzersiz indeksli olduğundan arama tek satıra iner.
    public async Task<Kullanici?> DogrulaAsync(string hamAnahtar)
    {
        if (string.IsNullOrWhiteSpace(hamAnahtar)) return null;

        var hash = Hashle(hamAnahtar);
        var kayit = await db.McpAnahtarlari
            .Include(a => a.Kullanici)
            .FirstOrDefaultAsync(a => a.AnahtarHash == hash && !a.IptalMi);
        if (kayit is null) return null;

        kayit.SonKullanim = Simdi;
        await db.SaveChangesAsync();
        return kayit.Kullanici;
    }

    // Yalnızca sahibi iptal eder; başkasının anahtarı "yok" sayılır (spec §4: Bulunamadi).
    public async Task<Sonuc> IptalAsync(KullaniciBaglami baglam, int id)
    {
        var kayit = await db.McpAnahtarlari.FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == baglam.KullaniciId);
        if (kayit is null) return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Anahtar bulunamadı.");
        if (kayit.IptalMi) return Sonuc.Basarisiz(HataTuru.Gecersiz, "Anahtar zaten iptal edilmiş.");

        kayit.IptalMi = true;
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public static string Hashle(string ham) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(ham)));
}
