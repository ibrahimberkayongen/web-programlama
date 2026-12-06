using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

// Faz 2'den devreden açıklar: randevu verisi gerektiren silme engelleri ve veterinerin aşı yetkisi.
[Collection("Veritabani")]
public class Faz2AcikTestleri(TestVeritabani vt) : IDisposable
{
    private readonly AppDbContext kurulumDb = vt.YeniBaglam();
    private readonly AppDbContext db = vt.YeniBaglam();
    private VeriKurucu Kur => new(kurulumDb);

    public void Dispose()
    {
        kurulumDb.Dispose();
        db.Dispose();
    }

    private async Task<(EvcilHayvan hayvan, Hizmet hizmet, Veteriner vet)> RandevuluAsync(
        RandevuDurumu durum = RandevuDurumu.Bekliyor)
    {
        var hizmet = await Kur.HizmetAsync();
        var vet = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));
        var hayvan = await Kur.HayvanAsync(await Kur.KullaniciAsync());
        await Kur.RandevuAsync(hayvan, vet, hizmet, Tarih.Pzt(10), durum);
        return (hayvan, hizmet, vet);
    }

    private static AsiGirdisi Asi => new() { AsiAdi = "Kuduz", YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today) };

    [Fact]
    public async Task Randevusu_olan_hizmet_silinemez()
    {
        var (_, hizmet, _) = await RandevuluAsync();

        var sonuc = await new HizmetService(db).SilAsync(Baglamlar.Admin, hizmet.Id);

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
    }

    [Fact]
    public async Task Randevusu_olan_veteriner_silinemez()
    {
        var (_, _, vet) = await RandevuluAsync();

        // UserManager'a randevu kontrolünden sonra ihtiyaç duyulur; bu yol ona hiç ulaşmaz.
        var sonuc = await new VeterinerService(db, null!).SilAsync(Baglamlar.Admin, vet.Id);

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
    }

    [Fact]
    public async Task Randevusu_olan_evcil_hayvan_silinemez()
    {
        var (hayvan, _, _) = await RandevuluAsync();

        // FotografService yalnızca silme başarılı olursa kullanılır; bu yol ona hiç ulaşmaz.
        var sonuc = await new EvcilHayvanService(db, null!, SabitZaman.Varsayilan).SilAsync(Baglamlar.Admin, hayvan.Id);

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
    }

    [Fact]
    public async Task Veteriner_randevulu_hastasina_asi_yazar()
    {
        var (hayvan, _, vet) = await RandevuluAsync();

        var sonuc = await new AsiService(db).EkleAsync(Baglamlar.Hekim(vet), hayvan.Id, Asi);

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
        Assert.Single(db.AsiKayitlari.Where(a => a.EvcilHayvanId == hayvan.Id && a.VeterinerId == vet.Id));
    }

    [Fact]
    public async Task Veteriner_randevusu_olmayan_hayvana_asi_yazamaz()
    {
        var (hayvan, _, _) = await RandevuluAsync();
        var baskaHekim = await Kur.VeterinerAsync(null);

        var sonuc = await new AsiService(db).EkleAsync(Baglamlar.Hekim(baskaHekim), hayvan.Id, Asi);

        Assert.Equal(HataTuru.Bulunamadi, sonuc.Hata);
    }

    [Theory]
    [InlineData(RandevuDurumu.Reddedildi)]
    [InlineData(RandevuDurumu.IptalEdildi)]
    public async Task Reddedilen_ya_da_iptal_edilen_randevu_hasta_yapmaz(RandevuDurumu durum)
    {
        var (hayvan, _, vet) = await RandevuluAsync(durum);

        Assert.Equal(HataTuru.Bulunamadi, (await new AsiService(db).EkleAsync(Baglamlar.Hekim(vet), hayvan.Id, Asi)).Hata);
        Assert.Null(await new EvcilHayvanService(db, null!, SabitZaman.Varsayilan).GetirAsync(Baglamlar.Hekim(vet), hayvan.Id));
    }
}
