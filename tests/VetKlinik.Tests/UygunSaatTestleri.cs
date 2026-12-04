using VetKlinik.Data;
using VetKlinik.Services;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

// Her test kendi hizmetini oluşturur; sonuçlar hizmete göre süzüldüğü için başka testlerin hekimleri karışmaz.
[Collection("Veritabani")]
public class UygunSaatTestleri(TestVeritabani vt) : IDisposable
{
    private readonly AppDbContext kurulumDb = vt.YeniBaglam();
    private readonly AppDbContext db = vt.YeniBaglam();
    private VeriKurucu Kur => new(kurulumDb);

    public void Dispose()
    {
        kurulumDb.Dispose();
        db.Dispose();
    }

    [Fact]
    public async Task On_bes_dakikalik_adimlarla_dolu_saatleri_disarida_birakir()
    {
        var hizmet = await Kur.HizmetAsync(sureDakika: 30);
        var vet = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 11));
        var hayvan = await Kur.HayvanAsync(await Kur.KullaniciAsync());
        await Kur.RandevuAsync(hayvan, vet, hizmet, Tarih.Pzt(10)); // 10:00–10:30

        var sonuc = await new RandevuService(db, SabitZaman.Varsayilan).UygunSaatleriGetirAsync(hizmet.Id, Tarih.Pazartesi);

        var hekim = Assert.Single(sonuc);
        Assert.Equal(vet.Id, hekim.VeterinerId);
        Assert.Equal([Tarih.Pzt(9), Tarih.Pzt(9, 15), Tarih.Pzt(9, 30), Tarih.Pzt(10, 30)], hekim.Saatler);
    }

    [Fact]
    public async Task Gecmis_saatleri_dondurmez()
    {
        var hizmet = await Kur.HizmetAsync(sureDakika: 30);
        await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));
        var simdi = new SabitZaman(Tarih.Pzt(10, 5));

        var sonuc = await new RandevuService(db, simdi).UygunSaatleriGetirAsync(hizmet.Id, Tarih.Pazartesi);

        Assert.Equal(Tarih.Pzt(10, 15), Assert.Single(sonuc).Saatler.First());
    }

    [Fact]
    public async Task Klinigin_kapali_oldugu_gun_bos_liste()
    {
        var hizmet = await Kur.HizmetAsync();
        await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));

        var sonuc = await new RandevuService(db, SabitZaman.Varsayilan).UygunSaatleriGetirAsync(hizmet.Id, Tarih.Pazar);

        Assert.Empty(sonuc);
    }

    [Fact]
    public async Task Pasif_hizmet_icin_bos_liste()
    {
        var hizmet = await Kur.HizmetAsync(aktif: false);
        await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));

        var sonuc = await new RandevuService(db, SabitZaman.Varsayilan).UygunSaatleriGetirAsync(hizmet.Id, Tarih.Pazartesi);

        Assert.Empty(sonuc);
    }

    [Fact]
    public async Task Veteriner_filtresi_yalnizca_o_hekimi_dondurur()
    {
        var hizmet = await Kur.HizmetAsync();
        var vet1 = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));
        await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));
        var servis = new RandevuService(db, SabitZaman.Varsayilan);

        Assert.Equal(2, (await servis.UygunSaatleriGetirAsync(hizmet.Id, Tarih.Pazartesi)).Count);
        Assert.Equal(vet1.Id, Assert.Single(await servis.UygunSaatleriGetirAsync(hizmet.Id, Tarih.Pazartesi, vet1.Id)).VeterinerId);
    }
}
