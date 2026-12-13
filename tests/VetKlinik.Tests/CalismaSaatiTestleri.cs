using VetKlinik.Data;
using VetKlinik.Services;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

// Ana sayfadaki "Bugün" satırı: verilen tarihin haftanın gününe göre klinik saati.
[Collection("Veritabani")]
public class CalismaSaatiTestleri(TestVeritabani vt) : IDisposable
{
    private readonly AppDbContext db = vt.YeniBaglam();

    public void Dispose() => db.Dispose();

    [Fact]
    public async Task Bugun_pazartesi_icin_acilis_ve_kapanisi_dondurur()
    {
        var saat = await new CalismaSaatiService(db).BugunAsync(Tarih.Pazartesi);

        Assert.NotNull(saat);
        Assert.False(saat.KapaliMi);
        Assert.Equal(new TimeOnly(9, 0), saat.Acilis);
        Assert.Equal(new TimeOnly(18, 0), saat.Kapanis);
    }

    [Fact]
    public async Task Bugun_pazar_icin_kapali_dondurur()
    {
        var saat = await new CalismaSaatiService(db).BugunAsync(Tarih.Pazar);

        Assert.NotNull(saat);
        Assert.True(saat.KapaliMi);
    }
}
