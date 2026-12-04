using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

[Collection("Veritabani")]
public class RandevuOlusturmaTestleri(TestVeritabani vt) : IDisposable
{
    // Kurulum ve servis ayrı DbContext kullanır: servis, kurucunun izlediği nesnelere yaslanamaz.
    private readonly AppDbContext kurulumDb = vt.YeniBaglam();
    private readonly AppDbContext db = vt.YeniBaglam();
    private VeriKurucu Kur => new(kurulumDb);
    private RandevuService Servis => new(db, SabitZaman.Varsayilan);

    public void Dispose()
    {
        kurulumDb.Dispose();
        db.Dispose();
    }

    // Pazartesi 09–12 ve 13–18 müsait, 30 dakikalık hizmet veren bir hekim ve bir üyenin hayvanı.
    private async Task<(Kullanici uye, EvcilHayvan hayvan, Hizmet hizmet, Veteriner vet)> TemelAsync()
    {
        var hizmet = await Kur.HizmetAsync(sureDakika: 30, ucret: 750m);
        var vet = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12), (DayOfWeek.Monday, 13, 18));
        var uye = await Kur.KullaniciAsync();
        var hayvan = await Kur.HayvanAsync(uye);
        return (uye, hayvan, hizmet, vet);
    }

    private static RandevuGirdisi Girdi(EvcilHayvan h, Hizmet hz, Veteriner v, DateTime bas) =>
        new() { EvcilHayvanId = h.Id, HizmetId = hz.Id, VeterinerId = v.Id, Baslangic = bas };

    [Fact]
    public async Task Gecerli_istek_Bekliyor_kaydi_olusturur_bitis_ve_ucret_hizmetten_kopyalanir()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(10)));

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
        var r = await db.Randevular.AsNoTracking().SingleAsync(x => x.Id == sonuc.Deger);
        Assert.Equal(RandevuDurumu.Bekliyor, r.Durum);
        Assert.Equal(Tarih.Pzt(10, 30), r.Bitis);
        Assert.Equal(750m, r.Ucret);
        Assert.Equal(SabitZaman.Varsayilan.GetLocalNow().DateTime, r.OlusturmaTarihi);
    }

    [Fact]
    public async Task Baskasinin_hayvani_icin_Bulunamadi()
    {
        var (_, hayvan, hizmet, vet) = await TemelAsync();
        var baskasi = await Kur.KullaniciAsync();

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(baskasi), Girdi(hayvan, hizmet, vet, Tarih.Pzt(10)));

        Assert.Equal(HataTuru.Bulunamadi, sonuc.Hata);
    }

    [Fact]
    public async Task Admin_her_hayvan_icin_olusturabilir()
    {
        var (_, hayvan, hizmet, vet) = await TemelAsync();

        var sonuc = await Servis.OlusturAsync(Baglamlar.Admin, Girdi(hayvan, hizmet, vet, Tarih.Pzt(10)));

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
    }

    [Fact]
    public async Task Veteriner_randevu_olusturamaz_Yetkisiz()
    {
        var (_, hayvan, hizmet, vet) = await TemelAsync();

        var sonuc = await Servis.OlusturAsync(Baglamlar.Hekim(vet), Girdi(hayvan, hizmet, vet, Tarih.Pzt(10)));

        Assert.Equal(HataTuru.Yetkisiz, sonuc.Hata);
    }

    [Fact]
    public async Task Pasif_hizmet_Gecersiz()
    {
        var (uye, hayvan, _, _) = await TemelAsync();
        var pasif = await Kur.HizmetAsync(aktif: false);
        var vet = await Kur.VeterinerAsync(pasif, (DayOfWeek.Monday, 9, 12));

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, pasif, vet, Tarih.Pzt(10)));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
    }

    [Fact]
    public async Task Hekim_hizmeti_vermiyorsa_Gecersiz()
    {
        var (uye, hayvan, hizmet, _) = await TemelAsync();
        var baskaHekim = await Kur.VeterinerAsync(null, (DayOfWeek.Monday, 9, 12));

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, baskaHekim, Tarih.Pzt(10)));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
        Assert.Contains("bu hizmeti vermiyor", sonuc.Mesaj);
    }

    [Fact]
    public async Task Gecmis_saat_Gecersiz()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();
        var gecmis = new DateTime(2026, 11, 30, 10, 0, 0); // önceki Pazartesi

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, gecmis));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
        Assert.Contains("gelecekte", sonuc.Mesaj);
    }

    [Fact]
    public async Task Klinigin_kapali_oldugu_gun_Gecersiz()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();
        var pazar = Tarih.Pazar.ToDateTime(new TimeOnly(10, 0));

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, pazar));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
        Assert.Contains("kapalı", sonuc.Mesaj);
    }

    [Fact]
    public async Task Klinik_saatini_asan_randevu_Gecersiz()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();

        // 17:45 + 30 dk = 18:15 > klinik kapanışı 18:00
        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(17, 45)));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
        Assert.Contains("klinik", sonuc.Mesaj, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Hekim_musaitligini_asan_randevu_Gecersiz()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();

        // 11:45 + 30 dk = 12:15; hekim 12:00'de bitiriyor (klinik açık).
        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(11, 45)));

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
        Assert.Contains("müsaitlik", sonuc.Mesaj);
    }

    [Fact]
    public async Task Ortusen_saat_Cakisma_ve_en_yakin_bos_saati_onerir()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();
        var digerHayvan = await Kur.HayvanAsync(await Kur.KullaniciAsync(), "Karabaş");
        await Kur.RandevuAsync(digerHayvan, vet, hizmet, Tarih.Pzt(10)); // 10:00–10:30 dolu

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(10, 15)));

        Assert.Equal(HataTuru.Cakisma, sonuc.Hata);
        // 10:15'e en yakın boş başlangıç 10:30 (09:30 ise 45 dakika uzakta).
        Assert.Contains("10:30", sonuc.Mesaj);
    }

    [Fact]
    public async Task Bitisik_randevular_cakismaz()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();
        var digerHayvan = await Kur.HayvanAsync(await Kur.KullaniciAsync(), "Karabaş");
        await Kur.RandevuAsync(digerHayvan, vet, hizmet, Tarih.Pzt(14)); // 14:00–14:30

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(14, 30)));

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
    }

    [Theory]
    [InlineData(RandevuDurumu.Reddedildi)]
    [InlineData(RandevuDurumu.IptalEdildi)]
    public async Task Reddedilen_ve_iptal_edilen_randevular_cakismaya_girmez(RandevuDurumu durum)
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();
        var digerHayvan = await Kur.HayvanAsync(await Kur.KullaniciAsync(), "Karabaş");
        await Kur.RandevuAsync(digerHayvan, vet, hizmet, Tarih.Pzt(10), durum);

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(10)));

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
    }

    [Fact]
    public async Task Ayni_hayvanin_baska_hekimle_cakisan_randevusu_Cakisma()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();
        var vet2 = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));
        await Kur.RandevuAsync(hayvan, vet2, hizmet, Tarih.Pzt(10));

        var sonuc = await Servis.OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(10, 15)));

        Assert.Equal(HataTuru.Cakisma, sonuc.Hata);
        Assert.Contains("evcil hayvan", sonuc.Mesaj);
    }

    [Fact]
    public async Task Ayni_saate_eszamanli_iki_istekten_yalnizca_biri_basarili_olur()
    {
        var (uye, hayvan, hizmet, vet) = await TemelAsync();
        var uye2 = await Kur.KullaniciAsync();
        var hayvan2 = await Kur.HayvanAsync(uye2, "Karabaş");

        await using var db1 = vt.YeniBaglam();
        await using var db2 = vt.YeniBaglam();
        var sonuclar = await Task.WhenAll(
            new RandevuService(db1, SabitZaman.Varsayilan).OlusturAsync(Baglamlar.Uye(uye), Girdi(hayvan, hizmet, vet, Tarih.Pzt(15))),
            new RandevuService(db2, SabitZaman.Varsayilan).OlusturAsync(Baglamlar.Uye(uye2), Girdi(hayvan2, hizmet, vet, Tarih.Pzt(15))));

        Assert.Single(sonuclar, s => s.BasariliMi);
        Assert.Single(sonuclar, s => s.Hata == HataTuru.Cakisma);
        Assert.Equal(1, await db.Randevular.CountAsync(r => r.VeterinerId == vet.Id));
    }
}
