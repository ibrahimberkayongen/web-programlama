using VetKlinik.Gorunum;

namespace VetKlinik.Tests;

// Evcil hayvan sayfasındaki yaş metni ve tür ikonu (veritabanı gerektirmez).
public class HayvanGorunumuTestleri
{
    private static readonly DateOnly Bugun = new(2026, 12, 14);

    [Theory]
    [InlineData("2023-12-14", "3 yaşında")]      // tam doğum günü
    [InlineData("2023-12-15", "2 yaşında")]      // doğum günü yarın: henüz 3 değil
    [InlineData("2025-12-14", "1 yaşında")]
    [InlineData("2026-03-20", "8 aylık")]        // 1 yaşından küçük → ay
    [InlineData("2026-12-01", "1 aylıktan küçük")]
    public void YasMetni_TamYasiYaDaAyiVerir(string dogum, string beklenen)
    {
        Assert.Equal(beklenen, HayvanGorunumu.YasMetni(DateOnly.Parse(dogum), Bugun));
    }

    [Theory]
    [InlineData("Kedi", "kedi")]
    [InlineData("kedi", "kedi")]
    [InlineData("Köpek", "kopek")]
    [InlineData("KÖPEK", "kopek")]
    [InlineData("Muhabbet kuşu", "pati")]
    public void TurIkonu_TureGoreIkonSecer(string tur, string beklenen)
    {
        Assert.Equal(beklenen, HayvanGorunumu.TurIkonu(tur));
    }
}
