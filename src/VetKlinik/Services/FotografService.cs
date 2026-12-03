namespace VetKlinik.Services;

// Hayvan fotoğraflarını wwwroot/uploads altına GUID adla kaydeder (spec §3).
// Uzantı ve boyuta ek olarak dosyanın ilk baytları (imza) kontrol edilir:
// adı .jpg yapılmış bir metin/çalıştırılabilir dosya kabul edilmez.
public class FotografService(IWebHostEnvironment ortam)
{
    public const long EnBuyukBoyut = 2 * 1024 * 1024;
    private const string Klasor = "uploads";

    private static readonly byte[] PngImzasi = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static string? Dogrula(IFormFile dosya)
    {
        if (dosya.Length == 0) return "Seçilen dosya boş.";
        if (dosya.Length > EnBuyukBoyut) return "Fotoğraf en fazla 2 MB olabilir.";

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (uzanti is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return "Yalnızca jpg, png veya webp dosyası yükleyebilirsiniz.";

        Span<byte> bas = stackalloc byte[12];
        using var akis = dosya.OpenReadStream();
        var okunan = akis.ReadAtLeast(bas, bas.Length, throwOnEndOfStream: false);

        return IcerikUyuyorMu(uzanti, bas[..okunan]) ? null : "Dosya içeriği seçilen resim türüyle uyuşmuyor.";
    }

    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        var klasor = Path.Combine(ortam.WebRootPath, Klasor);
        Directory.CreateDirectory(klasor);

        var ad = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";
        await using var hedef = File.Create(Path.Combine(klasor, ad));
        await dosya.CopyToAsync(hedef);
        return $"/{Klasor}/{ad}";
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol)) return;

        // Yalnızca uploads klasöründeki dosyalar silinir; "../" ile dışarı çıkılamaz.
        var klasor = Path.GetFullPath(Path.Combine(ortam.WebRootPath, Klasor)) + Path.DirectorySeparatorChar;
        var tamYol = Path.GetFullPath(Path.Combine(ortam.WebRootPath, yol.TrimStart('/')));
        if (tamYol.StartsWith(klasor, StringComparison.OrdinalIgnoreCase) && File.Exists(tamYol))
            File.Delete(tamYol);
    }

    private static bool IcerikUyuyorMu(string uzanti, ReadOnlySpan<byte> b) => uzanti switch
    {
        ".jpg" or ".jpeg" => b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,
        ".png" => b.Length >= 8 && b[..8].SequenceEqual(PngImzasi),
        ".webp" => b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8),
        _ => false
    };
}
