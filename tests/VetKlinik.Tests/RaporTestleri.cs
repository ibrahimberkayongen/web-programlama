using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

// Faz 5: hizmet-ciro raporu ve admin paneli özeti.
// Veritabanı test sınıfları arasında paylaşıldığı için rapor testleri yalnızca kendi
// hizmetlerinin satırına bakar (hizmet adı GUID'li); panel testi önce/sonra farkını ölçer.
[Collection("Veritabani")]
public class RaporTestleri(TestVeritabani vt) : IDisposable
{
    private readonly AppDbContext kurulumDb = vt.YeniBaglam();
    private readonly AppDbContext db = vt.YeniBaglam();
    private VeriKurucu Kur => new(kurulumDb);
    private RaporService Servis => new(db, SabitZaman.Varsayilan);

    public void Dispose()
    {
        kurulumDb.Dispose();
        db.Dispose();
    }

    private sealed record Kurulum(Hizmet Hizmet, Veteriner Vet, EvcilHayvan Hayvan);

    private async Task<Kurulum> KurAsync()
    {
        var hizmet = await Kur.HizmetAsync(ucret: 500m);
        var vet = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 17));
        var hayvan = await Kur.HayvanAsync(await Kur.KullaniciAsync());
        return new(hizmet, vet, hayvan);
    }

    private Task<Randevu> RandevuAsync(Kurulum k, DateTime baslangic, RandevuDurumu durum) =>
        Kur.RandevuAsync(k.Hayvan, k.Vet, k.Hizmet, baslangic, durum);

    private async Task<HizmetCiroSatiri?> SatirAsync(Kurulum k, DateOnly? baslangic = null, DateOnly? bitis = null)
    {
        var sonuc = await Servis.HizmetCiroAsync(Baglamlar.Admin, baslangic, bitis);
        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
        return sonuc.Deger!.SingleOrDefault(s => s.HizmetId == k.Hizmet.Id);
    }

    [Fact]
    public async Task Sayima_yalniz_onaylanan_ve_tamamlanan_randevular_girer()
    {
        var k = await KurAsync();
        var durumlar = new[]
        {
            RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Reddedildi,
            RandevuDurumu.Tamamlandi, RandevuDurumu.IptalEdildi, RandevuDurumu.Tamamlandi
        };
        for (var i = 0; i < durumlar.Length; i++)
            await RandevuAsync(k, Tarih.Pzt(9 + i), durumlar[i]);

        var satir = await SatirAsync(k);

        Assert.NotNull(satir);
        Assert.Equal(k.Hizmet.Ad, satir.HizmetAdi);
        Assert.Equal((3, 1, 2), (satir.RandevuSayisi, satir.OnaylananSayisi, satir.TamamlananSayisi));
    }

    [Fact]
    public async Task Ciro_yalniz_tamamlananlarin_randevu_ucretidir()
    {
        var k = await KurAsync();
        await RandevuAsync(k, Tarih.Pzt(9), RandevuDurumu.Onaylandi);
        await RandevuAsync(k, Tarih.Pzt(10), RandevuDurumu.Tamamlandi);
        var zamli = await RandevuAsync(k, Tarih.Pzt(11), RandevuDurumu.Tamamlandi);
        zamli.Ucret = 650m; // randevu anındaki ücret hizmetinkinden farklı olabilir
        await kurulumDb.SaveChangesAsync();

        var satir = await SatirAsync(k);

        Assert.Equal(1150m, satir!.Ciro);
    }

    [Fact]
    public async Task Tarih_araliginin_iki_ucu_dahildir()
    {
        var k = await KurAsync();
        foreach (var gun in new[] { 14, 21, 28 })
            await RandevuAsync(k, new DateTime(2026, 12, gun, 16, 30, 0), RandevuDurumu.Tamamlandi);

        var satir = await SatirAsync(k, new DateOnly(2026, 12, 14), new DateOnly(2026, 12, 21));

        Assert.Equal(2, satir!.RandevuSayisi);
        Assert.Equal(1000m, satir.Ciro);
    }

    [Fact]
    public async Task Baslangic_bitisten_sonra_ise_gecersiz()
    {
        var sonuc = await Servis.HizmetCiroAsync(Baglamlar.Admin, new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 14));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
    }

    [Fact]
    public async Task Admin_olmayan_raporu_ve_paneli_goremez()
    {
        var uye = Baglamlar.Uye(await Kur.KullaniciAsync());

        Assert.Equal(HataTuru.Yetkisiz, (await Servis.HizmetCiroAsync(uye, null, null)).Hata);
        Assert.Equal(HataTuru.Yetkisiz, (await Servis.PanelOzetiAsync(uye)).Hata);
    }

    // SabitZaman.Varsayilan'a göre bugün 7 Aralık 2026 (Pazartesi).
    [Fact]
    public async Task Panel_ozeti_bugunku_bekleyen_ve_bu_ay_ciroyu_sayar()
    {
        var once = (await Servis.PanelOzetiAsync(Baglamlar.Admin)).Deger!;

        var k = await KurAsync();
        await RandevuAsync(k, new DateTime(2026, 12, 7, 10, 0, 0), RandevuDurumu.Bekliyor);
        await RandevuAsync(k, new DateTime(2026, 12, 7, 11, 0, 0), RandevuDurumu.Tamamlandi);
        await RandevuAsync(k, new DateTime(2026, 12, 7, 12, 0, 0), RandevuDurumu.IptalEdildi); // bugün listesine girmez
        await RandevuAsync(k, new DateTime(2026, 11, 30, 10, 0, 0), RandevuDurumu.Tamamlandi); // geçen ay

        var sonra = (await Servis.PanelOzetiAsync(Baglamlar.Admin)).Deger!;

        Assert.Equal(once.VeterinerSayisi + 1, sonra.VeterinerSayisi);
        Assert.Equal(once.HayvanSayisi + 1, sonra.HayvanSayisi);
        Assert.Equal(once.BekleyenRandevuSayisi + 1, sonra.BekleyenRandevuSayisi);
        Assert.Equal(once.BugunkuRandevular.Count + 2, sonra.BugunkuRandevular.Count);
        Assert.Equal(once.BuAyCiro + 500m, sonra.BuAyCiro);
        Assert.All(sonra.BugunkuRandevular, r => Assert.Equal(new DateOnly(2026, 12, 7), DateOnly.FromDateTime(r.Baslangic)));
    }
}
