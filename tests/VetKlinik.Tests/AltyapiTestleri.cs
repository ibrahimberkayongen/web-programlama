using Microsoft.EntityFrameworkCore;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

[Collection("Veritabani")]
public class AltyapiTestleri(TestVeritabani vt)
{
    [Fact]
    public async Task Test_veritabani_kurulur_ve_klinik_saatleri_eklenir()
    {
        await using var db = vt.YeniBaglam();
        Assert.Equal("vetklinik_test", db.Database.GetDbConnection().Database);
        Assert.Equal(7, await db.KlinikCalismaSaatleri.CountAsync());
    }
}
