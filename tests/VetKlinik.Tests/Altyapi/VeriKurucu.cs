using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Tests.Altyapi;

// Her test kendi verisini kurar. Benzersiz alanlara (hizmet adı, e-posta) Guid eklenir;
// böylece testler aynı veritabanında birbirini etkilemez.
public sealed class VeriKurucu(AppDbContext db)
{
    public async Task<Kullanici> KullaniciAsync(string adSoyad = "Test Kullanıcı")
    {
        var eposta = $"{Guid.NewGuid():N}@test.local";
        var k = new Kullanici
        {
            UserName = eposta, NormalizedUserName = eposta.ToUpperInvariant(),
            Email = eposta, NormalizedEmail = eposta.ToUpperInvariant(), AdSoyad = adSoyad
        };
        db.Users.Add(k);
        await db.SaveChangesAsync();
        return k;
    }

    public async Task<Hizmet> HizmetAsync(int sureDakika = 30, decimal ucret = 500m, bool aktif = true)
    {
        var h = new Hizmet { Ad = $"Hizmet {Guid.NewGuid():N}", SureDakika = sureDakika, Ucret = ucret, AktifMi = aktif };
        db.Hizmetler.Add(h);
        await db.SaveChangesAsync();
        return h;
    }

    // araliklar: (gün, başlangıç saati, bitiş saati) — tam saatler.
    public async Task<Veteriner> VeterinerAsync(Hizmet? hizmet, params (DayOfWeek Gun, int Bas, int Bit)[] araliklar)
    {
        var k = await KullaniciAsync("Vet. Test");
        var v = new Veteriner { KullaniciId = k.Id };
        if (hizmet is not null) v.Hizmetler.Add(db.Hizmetler.Find(hizmet.Id)!);
        foreach (var (gun, bas, bit) in araliklar)
            v.MusaitlikAraliklari.Add(new MusaitlikAraligi { Gun = gun, Baslangic = new(bas, 0), Bitis = new(bit, 0) });
        db.Veterinerler.Add(v);
        await db.SaveChangesAsync();
        return v;
    }

    public async Task<EvcilHayvan> HayvanAsync(Kullanici sahip, string ad = "Pamuk")
    {
        var h = new EvcilHayvan { SahipId = sahip.Id, Ad = ad, Tur = "Kedi", DogumTarihi = new(2022, 3, 15), Kilo = 4.2m };
        db.EvcilHayvanlar.Add(h);
        await db.SaveChangesAsync();
        return h;
    }

    // Servisi atlayarak doğrudan kayıt: geçmiş tarihli ya da belirli durumdaki randevular için.
    public async Task<Randevu> RandevuAsync(EvcilHayvan hayvan, Veteriner vet, Hizmet hizmet, DateTime baslangic,
        RandevuDurumu durum = RandevuDurumu.Bekliyor)
    {
        var r = new Randevu
        {
            EvcilHayvanId = hayvan.Id, VeterinerId = vet.Id, HizmetId = hizmet.Id,
            Baslangic = baslangic, Bitis = baslangic.AddMinutes(hizmet.SureDakika),
            Ucret = hizmet.Ucret, Durum = durum, OlusturmaTarihi = new DateTime(2026, 12, 1, 12, 0, 0)
        };
        db.Randevular.Add(r);
        await db.SaveChangesAsync();
        return r;
    }
}
