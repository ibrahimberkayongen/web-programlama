using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

[Collection("Veritabani")]
public class RandevuDurumTestleri(TestVeritabani vt) : IDisposable
{
    private readonly AppDbContext kurulumDb = vt.YeniBaglam();
    private readonly AppDbContext db = vt.YeniBaglam();
    private VeriKurucu Kur => new(kurulumDb);
    private RandevuService Servis => new(db, SabitZaman.Varsayilan);

    // Varsayılan "şimdi" 7 Aralık 08:00; bundan önceki bir saat "geçmiş" sayılır.
    private static readonly DateTime Gecmis = new(2026, 12, 4, 10, 0, 0);

    public void Dispose()
    {
        kurulumDb.Dispose();
        db.Dispose();
    }

    private async Task<(Kullanici uye, Veteriner vet, Randevu randevu)> RandevuAsync(
        RandevuDurumu durum = RandevuDurumu.Bekliyor, DateTime? baslangic = null)
    {
        var hizmet = await Kur.HizmetAsync();
        var vet = await Kur.VeterinerAsync(hizmet, (DayOfWeek.Monday, 9, 12));
        var uye = await Kur.KullaniciAsync();
        var hayvan = await Kur.HayvanAsync(uye);
        var r = await Kur.RandevuAsync(hayvan, vet, hizmet, baslangic ?? Tarih.Pzt(10), durum);
        return (uye, vet, r);
    }

    private Task<Randevu> OkuAsync(int id) =>
        db.Randevular.AsNoTracking().Include(r => r.MuayeneNotu).SingleAsync(r => r.Id == id);

    private static MuayeneNotuGirdisi Not => new() { Teshis = "Otit", Tedavi = "Kulak damlası", Notlar = "10 gün sonra kontrol" };

    [Fact]
    public async Task Veteriner_kendi_bekleyen_randevusunu_onaylar()
    {
        var (_, vet, r) = await RandevuAsync();

        var sonuc = await Servis.OnaylaAsync(Baglamlar.Hekim(vet), r.Id);

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
        Assert.Equal(RandevuDurumu.Onaylandi, (await OkuAsync(r.Id)).Durum);
    }

    [Fact]
    public async Task Veteriner_baskasinin_randevusunu_onaylayamaz_Bulunamadi()
    {
        var (_, _, r) = await RandevuAsync();
        var baskaHekim = await Kur.VeterinerAsync(null);

        var sonuc = await Servis.OnaylaAsync(Baglamlar.Hekim(baskaHekim), r.Id);

        Assert.Equal(HataTuru.Bulunamadi, sonuc.Hata);
    }

    [Fact]
    public async Task Uye_onaylayamaz_Yetkisiz()
    {
        var (uye, _, r) = await RandevuAsync();

        Assert.Equal(HataTuru.Yetkisiz, (await Servis.OnaylaAsync(Baglamlar.Uye(uye), r.Id)).Hata);
    }

    [Fact]
    public async Task Onaylanmis_randevu_yeniden_onaylanamaz_Gecersiz()
    {
        var (_, _, r) = await RandevuAsync(RandevuDurumu.Onaylandi);

        Assert.Equal(HataTuru.Gecersiz, (await Servis.OnaylaAsync(Baglamlar.Admin, r.Id)).Hata);
    }

    [Fact]
    public async Task Red_nedeni_bos_ise_Gecersiz()
    {
        var (_, vet, r) = await RandevuAsync();

        var sonuc = await Servis.ReddetAsync(Baglamlar.Hekim(vet), r.Id, "   ");

        Assert.Equal(HataTuru.Gecersiz, sonuc.Hata);
        Assert.Equal(RandevuDurumu.Bekliyor, (await OkuAsync(r.Id)).Durum);
    }

    [Fact]
    public async Task Reddedilen_randevu_nedeniyle_kaydedilir()
    {
        var (_, vet, r) = await RandevuAsync();

        var sonuc = await Servis.ReddetAsync(Baglamlar.Hekim(vet), r.Id, "  O gün ameliyattayım.  ");

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
        var kayit = await OkuAsync(r.Id);
        Assert.Equal(RandevuDurumu.Reddedildi, kayit.Durum);
        Assert.Equal("O gün ameliyattayım.", kayit.RedNedeni);
    }

    [Theory]
    [InlineData(RandevuDurumu.Bekliyor)]
    [InlineData(RandevuDurumu.Onaylandi)]
    public async Task Uye_kendi_gelecekteki_randevusunu_iptal_eder(RandevuDurumu durum)
    {
        var (uye, _, r) = await RandevuAsync(durum);

        var sonuc = await Servis.IptalAsync(Baglamlar.Uye(uye), r.Id);

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
        Assert.Equal(RandevuDurumu.IptalEdildi, (await OkuAsync(r.Id)).Durum);
    }

    [Fact]
    public async Task Uye_baskasinin_randevusunu_iptal_edemez_Bulunamadi()
    {
        var (_, _, r) = await RandevuAsync();
        var baskasi = await Kur.KullaniciAsync();

        Assert.Equal(HataTuru.Bulunamadi, (await Servis.IptalAsync(Baglamlar.Uye(baskasi), r.Id)).Hata);
    }

    [Fact]
    public async Task Veteriner_iptal_edemez_Yetkisiz()
    {
        var (_, vet, r) = await RandevuAsync();

        Assert.Equal(HataTuru.Yetkisiz, (await Servis.IptalAsync(Baglamlar.Hekim(vet), r.Id)).Hata);
    }

    [Fact]
    public async Task Tamamlanmis_randevu_iptal_edilemez_Gecersiz()
    {
        var (uye, _, r) = await RandevuAsync(RandevuDurumu.Tamamlandi, Gecmis);

        Assert.Equal(HataTuru.Gecersiz, (await Servis.IptalAsync(Baglamlar.Uye(uye), r.Id)).Hata);
    }

    [Fact]
    public async Task Saati_gecmis_randevu_iptal_edilemez_Gecersiz()
    {
        var (uye, _, r) = await RandevuAsync(RandevuDurumu.Onaylandi, Gecmis);

        Assert.Equal(HataTuru.Gecersiz, (await Servis.IptalAsync(Baglamlar.Uye(uye), r.Id)).Hata);
    }

    [Fact]
    public async Task Tamamlama_durumu_degistirir_ve_muayene_notunu_kaydeder()
    {
        var (_, vet, r) = await RandevuAsync(RandevuDurumu.Onaylandi, Gecmis);

        var sonuc = await Servis.TamamlaAsync(Baglamlar.Hekim(vet), r.Id, Not);

        Assert.True(sonuc.BasariliMi, sonuc.Mesaj);
        var kayit = await OkuAsync(r.Id);
        Assert.Equal(RandevuDurumu.Tamamlandi, kayit.Durum);
        Assert.Equal("Otit", kayit.MuayeneNotu?.Teshis);
        Assert.Equal(SabitZaman.Varsayilan.GetLocalNow().DateTime, kayit.MuayeneNotu?.OlusturmaTarihi);
    }

    [Fact]
    public async Task Saati_gelmemis_randevu_tamamlanamaz_Gecersiz()
    {
        var (_, vet, r) = await RandevuAsync(RandevuDurumu.Onaylandi);

        Assert.Equal(HataTuru.Gecersiz, (await Servis.TamamlaAsync(Baglamlar.Hekim(vet), r.Id, Not)).Hata);
    }

    [Fact]
    public async Task Bekleyen_randevu_tamamlanamaz_Gecersiz()
    {
        var (_, vet, r) = await RandevuAsync(RandevuDurumu.Bekliyor, Gecmis);

        Assert.Equal(HataTuru.Gecersiz, (await Servis.TamamlaAsync(Baglamlar.Hekim(vet), r.Id, Not)).Hata);
    }

    [Fact]
    public async Task Liste_ve_detay_rol_bazli_suzulur()
    {
        var (uye, vet, r) = await RandevuAsync();
        var (baskaUye, baskaVet, baskaR) = await RandevuAsync();

        var uyeninki = (await Servis.ListeleAsync(Baglamlar.Uye(uye))).Select(x => x.Id).ToList();
        var hekiminki = (await Servis.ListeleAsync(Baglamlar.Hekim(vet))).Select(x => x.Id).ToList();
        var adminin = (await Servis.ListeleAsync(Baglamlar.Admin)).Select(x => x.Id).ToList();

        Assert.Equal([r.Id], uyeninki);
        Assert.Equal([r.Id], hekiminki);
        Assert.Contains(r.Id, adminin);
        Assert.Contains(baskaR.Id, adminin);
        Assert.Null(await Servis.GetirAsync(Baglamlar.Uye(baskaUye), r.Id));
        Assert.Null(await Servis.GetirAsync(Baglamlar.Hekim(baskaVet), r.Id));
        Assert.NotNull(await Servis.GetirAsync(Baglamlar.Uye(uye), r.Id));
    }
}
