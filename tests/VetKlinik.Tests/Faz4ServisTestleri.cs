using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

// Faz 4: API ve MCP'nin ihtiyaç duyduğu yeni servis davranışları.
[Collection("Veritabani")]
public class Faz4ServisTestleri(TestVeritabani vt) : IDisposable
{
    private readonly AppDbContext kurulumDb = vt.YeniBaglam();
    private readonly AppDbContext db = vt.YeniBaglam();
    private VeriKurucu Kur => new(kurulumDb);

    public void Dispose()
    {
        kurulumDb.Dispose();
        db.Dispose();
    }

    // Üç pazartesi: 14, 21 ve 28 Aralık 10:00. Liste üyenin bağlamıyla alınır; diğer testlerin verisi karışmaz.
    private async Task<Kullanici> UcRandevuluUyeAsync()
    {
        var hizmet = await Kur.HizmetAsync();
        var vet = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));
        var uye = await Kur.KullaniciAsync();
        var hayvan = await Kur.HayvanAsync(uye);
        foreach (var gun in new[] { 14, 21, 28 })
            await Kur.RandevuAsync(hayvan, vet, hizmet, new DateTime(2026, 12, gun, 10, 0, 0));
        return uye;
    }

    [Fact]
    public async Task Randevu_listesi_tek_gunluk_aralikta_o_gunu_dondurur()
    {
        var uye = await UcRandevuluUyeAsync();
        var gun = new DateOnly(2026, 12, 21);

        var liste = await new RandevuService(db, SabitZaman.Varsayilan).ListeleAsync(Baglamlar.Uye(uye), null, gun, gun);

        Assert.Equal([new DateTime(2026, 12, 21, 10, 0, 0)], liste.Select(r => r.Baslangic));
    }

    [Fact]
    public async Task Randevu_listesi_yalniz_baslangic_verilince_sonrasini_dondurur()
    {
        var uye = await UcRandevuluUyeAsync();

        var liste = await new RandevuService(db, SabitZaman.Varsayilan)
            .ListeleAsync(Baglamlar.Uye(uye), baslangic: new DateOnly(2026, 12, 21));

        Assert.Equal([28, 21], liste.Select(r => r.Baslangic.Day)); // yeni → eski
    }

    // Varsayılan "bugün" 7 Aralık 2026.
    private async Task<(Kullanici uye, EvcilHayvan hayvan)> AsiliHayvanAsync()
    {
        var uye = await Kur.KullaniciAsync();
        var hayvan = await Kur.HayvanAsync(uye);
        kurulumDb.AsiKayitlari.AddRange(
            new AsiKaydi { EvcilHayvanId = hayvan.Id, AsiAdi = "Kuduz", YapilmaTarihi = new(2026, 1, 10), SonrakiDozTarihi = new(2026, 12, 7) },
            new AsiKaydi { EvcilHayvanId = hayvan.Id, AsiAdi = "Karma", YapilmaTarihi = new(2025, 6, 1), SonrakiDozTarihi = new(2026, 6, 1) },
            new AsiKaydi { EvcilHayvanId = hayvan.Id, AsiAdi = "Lösemi", YapilmaTarihi = new(2026, 11, 1), SonrakiDozTarihi = new(2027, 11, 1) });
        await kurulumDb.SaveChangesAsync();
        return (uye, hayvan);
    }

    private EvcilHayvanService HayvanServisi => new(db, null!, SabitZaman.Varsayilan);

    [Fact]
    public async Task Asi_takvimi_gecmisi_ve_bugun_dahil_yaklasanlari_ayirir()
    {
        var (uye, hayvan) = await AsiliHayvanAsync();

        var takvim = await HayvanServisi.AsiTakvimiGetirAsync(Baglamlar.Uye(uye), hayvan.Id);

        Assert.NotNull(takvim);
        Assert.Equal(["Lösemi", "Kuduz", "Karma"], takvim.Gecmis.Select(a => a.AsiAdi));
        Assert.Equal(["Kuduz", "Lösemi"], takvim.Yaklasan.Select(a => a.AsiAdi)); // vadesi geçmiş Karma yok
    }

    [Fact]
    public async Task Asi_takvimi_baska_uyenin_hayvani_icin_null()
    {
        var (_, hayvan) = await AsiliHayvanAsync();
        var baskasi = await Kur.KullaniciAsync("Başka Üye");

        Assert.Null(await HayvanServisi.AsiTakvimiGetirAsync(Baglamlar.Uye(baskasi), hayvan.Id));
    }

    [Fact]
    public async Task Asi_takvimi_admin_her_hayvani_gorur()
    {
        var (_, hayvan) = await AsiliHayvanAsync();

        var takvim = await HayvanServisi.AsiTakvimiGetirAsync(Baglamlar.Admin, hayvan.Id);

        Assert.Equal(3, takvim!.Gecmis.Count);
    }

    [Fact]
    public async Task Hayvan_adi_turkce_buyuk_kucuk_harf_duyarsiz_ve_yalnizca_kendi_hayvanlarinda_aranir()
    {
        var uye = await Kur.KullaniciAsync();
        var baska = await Kur.KullaniciAsync();
        var karabas = await Kur.HayvanAsync(uye, "Karabaş");
        var minnos = await Kur.HayvanAsync(uye, "Minnoş");
        var pamuk1 = await Kur.HayvanAsync(uye, "Pamuk");
        var pamuk2 = await Kur.HayvanAsync(uye, "pamuk");
        await Kur.HayvanAsync(baska, "Karabaş");
        var baglam = Baglamlar.Uye(uye);

        Assert.Equal([karabas.Id], (await HayvanServisi.AdaGoreBulAsync(baglam, "  KARABAŞ ")).Select(h => h.Id));
        Assert.Equal([minnos.Id], (await HayvanServisi.AdaGoreBulAsync(baglam, "MİNNOŞ")).Select(h => h.Id));
        Assert.Equal([pamuk1.Id, pamuk2.Id], (await HayvanServisi.AdaGoreBulAsync(baglam, "Pamuk")).Select(h => h.Id));
        Assert.Empty(await HayvanServisi.AdaGoreBulAsync(baglam, "Tekir"));
    }
}
