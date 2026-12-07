using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.Tests.Altyapi;

namespace VetKlinik.Tests;

// Spec §5: MCP anahtarı. Ham anahtar bir kez gösterilir, veritabanında yalnızca SHA-256 hash'i durur.
[Collection("Veritabani")]
public class McpAnahtariTestleri(TestVeritabani vt) : IDisposable
{
    private readonly AppDbContext kurulumDb = vt.YeniBaglam();
    private readonly AppDbContext db = vt.YeniBaglam();
    private VeriKurucu Kur => new(kurulumDb);

    private McpAnahtariService Servis(TimeProvider? zaman = null) => new(db, zaman ?? SabitZaman.Varsayilan);

    public void Dispose()
    {
        kurulumDb.Dispose();
        db.Dispose();
    }

    private Task<McpAnahtari> KayitAsync(string kullaniciId) =>
        kurulumDb.McpAnahtarlari.AsNoTracking().OrderBy(a => a.Id).LastAsync(a => a.KullaniciId == kullaniciId);

    [Fact]
    public async Task Olusturulan_anahtar_bir_kez_doner_ve_veritabaninda_yalnizca_hashi_tutulur()
    {
        var uye = await Kur.KullaniciAsync();

        var sonuc = await Servis().OlusturAsync(Baglamlar.Uye(uye));

        Assert.True(sonuc.BasariliMi);
        var ham = sonuc.Deger!;
        Assert.StartsWith("vk_", ham);
        Assert.Equal(46, ham.Length); // "vk_" + 32 bayt Base64Url (43 karakter)
        var kayit = await KayitAsync(uye.Id);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(ham))), kayit.AnahtarHash);
        Assert.Equal(ham[..8], kayit.Onek);
        Assert.Equal(SabitZaman.Varsayilan.GetLocalNow().DateTime, kayit.OlusturmaTarihi);
        Assert.False(kayit.IptalMi);
        Assert.Null(kayit.SonKullanim);
    }

    [Fact]
    public async Task Gecerli_anahtar_kullaniciyi_dondurur_ve_son_kullanimi_gunceller()
    {
        var uye = await Kur.KullaniciAsync();
        var ham = (await Servis().OlusturAsync(Baglamlar.Uye(uye))).Deger!;
        var simdi = new DateTime(2026, 12, 9, 15, 30, 0);

        var kullanici = await Servis(new SabitZaman(simdi)).DogrulaAsync(ham);

        Assert.Equal(uye.Id, kullanici?.Id);
        Assert.Equal(simdi, (await KayitAsync(uye.Id)).SonKullanim);
    }

    [Fact]
    public async Task Iptal_edilmis_ya_da_bilinmeyen_anahtar_dogrulanmaz()
    {
        var uye = await Kur.KullaniciAsync();
        var ham = (await Servis().OlusturAsync(Baglamlar.Uye(uye))).Deger!;
        var id = (await KayitAsync(uye.Id)).Id;

        Assert.True((await Servis().IptalAsync(Baglamlar.Uye(uye), id)).BasariliMi);

        Assert.Null(await Servis().DogrulaAsync(ham));
        Assert.Null(await Servis().DogrulaAsync("vk_boyle-bir-anahtar-yok"));
        Assert.Null(await Servis().DogrulaAsync(""));
        Assert.Equal(HataTuru.Gecersiz, (await Servis().IptalAsync(Baglamlar.Uye(uye), id)).Hata);
    }

    [Fact]
    public async Task Baskasinin_anahtari_iptal_edilemez_ve_listede_gorunmez()
    {
        var sahip = await Kur.KullaniciAsync();
        var diger = await Kur.KullaniciAsync();
        var ham = (await Servis().OlusturAsync(Baglamlar.Uye(sahip))).Deger!;
        var id = (await KayitAsync(sahip.Id)).Id;

        Assert.Equal(HataTuru.Bulunamadi, (await Servis().IptalAsync(Baglamlar.Uye(diger), id)).Hata);

        Assert.NotNull(await Servis().DogrulaAsync(ham));
        Assert.Empty(await Servis().ListeleAsync(Baglamlar.Uye(diger)));
        Assert.Equal([id], (await Servis().ListeleAsync(Baglamlar.Uye(sahip))).Select(a => a.Id));
    }

    [Fact]
    public async Task Bir_kullanicinin_en_fazla_bes_etkin_anahtari_olabilir()
    {
        var uye = await Kur.KullaniciAsync();
        var baglam = Baglamlar.Uye(uye);
        for (var i = 0; i < McpAnahtariService.EtkinAnahtarSiniri; i++)
            Assert.True((await Servis().OlusturAsync(baglam)).BasariliMi);

        Assert.Equal(HataTuru.Gecersiz, (await Servis().OlusturAsync(baglam)).Hata);

        await Servis().IptalAsync(baglam, (await KayitAsync(uye.Id)).Id);
        Assert.True((await Servis().OlusturAsync(baglam)).BasariliMi);
    }
}
