using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Sunumda panelin ve hizmet-ciro raporunun dolu görünmesi için örnek veri.
// Program.cs bunu yalnızca Development ortamında çağırır. "@demo.local" uzantılı bir kullanıcı
// varsa hiçbir şey yapmaz (idempotent). Hepsi tek transaction'da eklenir: yarıda kalan bir
// çalıştırma iz bırakmaz. Test veritabanı (vetklinik_test) bu sınıfı çalıştırmaz.
//
// Randevular servis kurallarına uyar: hafta içi, hekimin müsaitliği (09–17) içinde, hekim başına
// çakışmasız; Bitis = Baslangic + süre, Ucret hizmetten kopyalanır. Geçmiş tarihli randevular
// RandevuService üzerinden alınamayacağı için doğrudan DbContext'e yazılır.
public static class DemoVerisi
{
    public const string Alan = "@demo.local";
    public const string Sifre = "demo123";

    private sealed record HekimTanimi(string AdSoyad, string Eposta, string Uzmanlik, string[] Hizmetler, bool Cumartesi);
    private sealed record HayvanTanimi(string Ad, string Tur, string Irk, int YasAy, decimal Kilo);
    private sealed record UyeTanimi(string AdSoyad, string Eposta, HayvanTanimi[] Hayvanlar);

    private static readonly (string Ad, string Aciklama, int Sure, decimal Ucret)[] HizmetTanimlari =
    [
        ("Genel Muayene", "Genel sağlık kontrolü ve fiziksel muayene", 30, 450m),
        ("Aşılama", "Karma ve kuduz aşıları", 20, 350m),
        ("Diş Temizliği", "Diş taşı temizliği ve ağız bakımı", 60, 1200m),
        ("Kısırlaştırma", "Kısırlaştırma operasyonu", 90, 3500m),
        ("Röntgen", "Dijital röntgen çekimi ve değerlendirme", 30, 900m)
    ];

    private static readonly HekimTanimi[] Hekimler =
    [
        new("Elif Kaya", "elif" + Alan, "Dahiliye", ["Genel Muayene", "Aşılama", "Diş Temizliği"], true),
        new("Murat Demir", "murat" + Alan, "Cerrahi", ["Genel Muayene", "Kısırlaştırma", "Röntgen"], false),
        new("Zeynep Aydın", "zeynep" + Alan, "Dermatoloji", ["Genel Muayene", "Aşılama", "Röntgen"], false)
    ];

    private static readonly UyeTanimi[] Uyeler =
    [
        new("Ayşe Yılmaz", "ayse" + Alan,
            [new("Boncuk", "Kedi", "Tekir", 26, 4.2m), new("Duman", "Kedi", "British Shorthair", 50, 5.6m)]),
        new("Mehmet Şahin", "mehmet" + Alan,
            [new("Karamel", "Köpek", "Golden Retriever", 38, 31.5m), new("Fındık", "Köpek", "Beagle", 14, 11.3m)]),
        new("Can Öztürk", "can" + Alan,
            [new("Zeytin", "Köpek", "Kangal", 62, 48.0m), new("Limon", "Kedi", "Van Kedisi", 9, 3.1m)])
    ];

    private static readonly TimeOnly[] Saatler = [new(10, 0), new(11, 0), new(14, 0), new(15, 0)];
    private static readonly TimeOnly MesaiBitis = new(17, 0);

    private static readonly (string Teshis, string Tedavi)[] Notlar =
    [
        ("Genel durumu iyi, rutin kontrol.", "Tedavi gerekmedi. Altı ay sonra kontrol önerildi."),
        ("Hafif dış kulak iltihabı.", "Kulak damlası, 7 gün günde iki kez."),
        ("Diş taşı birikimi.", "Diş temizliği yapıldı, diş macunu önerildi."),
        ("Deride kuruluk ve kaşıntı.", "Omega-3 takviyesi ve nemlendirici şampuan.")
    ];

    public static async Task CalistirAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();

        if (await db.Users.AnyAsync(u => u.Email!.EndsWith(Alan)))
            return;

        var kullanicilar = sp.GetRequiredService<UserManager<Kullanici>>();
        var bugun = DateOnly.FromDateTime(sp.GetRequiredService<TimeProvider>().GetLocalNow().DateTime);

        // UserManager aynı scope'taki AppDbContext'i kullanır; bu yüzden onun kayıtları da bu transaction'dadır.
        await using var tx = await db.Database.BeginTransactionAsync();

        var hizmetler = new Dictionary<string, Hizmet>();
        foreach (var t in HizmetTanimlari)
        {
            var hizmet = await db.Hizmetler.FirstOrDefaultAsync(h => h.Ad == t.Ad);
            if (hizmet is null)
            {
                hizmet = new Hizmet { Ad = t.Ad, Aciklama = t.Aciklama, SureDakika = t.Sure, Ucret = t.Ucret };
                db.Hizmetler.Add(hizmet);
            }
            hizmetler[t.Ad] = hizmet;
        }

        var hekimler = new List<Veteriner>();
        foreach (var t in Hekimler)
        {
            var uzmanlik = await db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Ad == t.Uzmanlik)
                ?? db.UzmanlikAlanlari.Add(new UzmanlikAlani { Ad = t.Uzmanlik }).Entity;
            var kullanici = await KullaniciOlusturAsync(kullanicilar, t.AdSoyad, t.Eposta, Roller.Veteriner);

            var hekim = new Veteriner
            {
                KullaniciId = kullanici.Id,
                Biyografi = $"{t.Uzmanlik} alanında çalışan veteriner hekim.",
                Uzmanliklar = [uzmanlik],
                Hizmetler = t.Hizmetler.Select(a => hizmetler[a]).ToList()
            };
            for (var gun = DayOfWeek.Monday; gun <= DayOfWeek.Friday; gun++)
                hekim.MusaitlikAraliklari.Add(new MusaitlikAraligi { Gun = gun, Baslangic = new(9, 0), Bitis = MesaiBitis });
            if (t.Cumartesi)
                hekim.MusaitlikAraliklari.Add(new MusaitlikAraligi { Gun = DayOfWeek.Saturday, Baslangic = new(10, 0), Bitis = new(14, 0) });

            db.Veterinerler.Add(hekim);
            hekimler.Add(hekim);
        }

        var hayvanlar = new List<EvcilHayvan>();
        foreach (var t in Uyeler)
        {
            var sahip = await KullaniciOlusturAsync(kullanicilar, t.AdSoyad, t.Eposta, Roller.Uye);
            foreach (var h in t.Hayvanlar)
            {
                var hayvan = new EvcilHayvan
                {
                    SahipId = sahip.Id,
                    Ad = h.Ad,
                    Tur = h.Tur,
                    Irk = h.Irk,
                    DogumTarihi = bugun.AddMonths(-h.YasAy),
                    Kilo = h.Kilo
                };
                db.EvcilHayvanlar.Add(hayvan);
                hayvanlar.Add(hayvan);
            }
        }

        // Aşılar: karma aşının sonraki dozu 15–45 gün içinde ("yaklaşan" listesinde görünür).
        for (var k = 0; k < hayvanlar.Count; k++)
        {
            var hayvan = hayvanlar[k];
            var karma = bugun.AddDays(-350 + 6 * k);
            var kuduz = bugun.AddDays(-120 - 10 * k);
            hayvan.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = hayvan.Tur == "Kedi" ? "Karma (FVRCP)" : "Karma (DHPPi+L)",
                YapilmaTarihi = karma,
                SonrakiDozTarihi = karma.AddYears(1),
                Veteriner = hekimler[k % hekimler.Count]
            });
            hayvan.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = "Kuduz",
                YapilmaTarihi = kuduz,
                SonrakiDozTarihi = kuduz.AddYears(1),
                Veteriner = hekimler[(k + 1) % hekimler.Count]
            });
        }

        // Randevular: bugünden 35 gün öncesi ile 21 gün sonrası arası, hafta içi. Günde bir randevu;
        // bugün her hekime bir randevu (panelde "bugünün randevuları" dolu görünsün diye).
        // Aynı gündeki randevular farklı hekim ve hayvanlarda olduğu için çakışma olmaz.
        var simdi = bugun.ToDateTime(new TimeOnly(8, 0));
        var i = 0;
        for (var g = -35; g <= 21; g++)
        {
            var gun = bugun.AddDays(g);
            if (gun.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;

            var adet = g == 0 ? hekimler.Count : 1;
            for (var j = 0; j < adet; j++, i++)
            {
                var hekim = hekimler[i % hekimler.Count];
                var hizmet = hekim.Hizmetler[i / hekimler.Count % hekim.Hizmetler.Count];
                var saat = Saatler[i % Saatler.Length];
                if (saat.AddMinutes(hizmet.SureDakika) > MesaiBitis)
                    saat = new TimeOnly(9, 0);

                var baslangic = gun.ToDateTime(saat);
                var durum = g < 0
                    ? (i % 10) switch { 0 => RandevuDurumu.IptalEdildi, 1 => RandevuDurumu.Reddedildi, _ => RandevuDurumu.Tamamlandi }
                    : g == 0
                        ? (j == 0 ? RandevuDurumu.Bekliyor : RandevuDurumu.Onaylandi)
                        : (i % 3 == 0 ? RandevuDurumu.Bekliyor : RandevuDurumu.Onaylandi);

                var randevu = new Randevu
                {
                    EvcilHayvan = hayvanlar[i % hayvanlar.Count],
                    Veteriner = hekim,
                    Hizmet = hizmet,
                    Baslangic = baslangic,
                    Bitis = baslangic.AddMinutes(hizmet.SureDakika),
                    Ucret = hizmet.Ucret,
                    Durum = durum,
                    RedNedeni = durum == RandevuDurumu.Reddedildi ? "Hekim o gün kongrede; lütfen başka bir gün seçin." : null,
                    OlusturmaTarihi = g < 0 ? baslangic.AddDays(-7) : simdi.AddDays(-1)
                };
                if (durum == RandevuDurumu.Tamamlandi)
                {
                    var not = Notlar[i % Notlar.Length];
                    randevu.MuayeneNotu = new MuayeneNotu { Teshis = not.Teshis, Tedavi = not.Tedavi, OlusturmaTarihi = randevu.Bitis };
                }
                db.Randevular.Add(randevu);
            }
        }

        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private static async Task<Kullanici> KullaniciOlusturAsync(
        UserManager<Kullanici> kullanicilar, string adSoyad, string eposta, string rol)
    {
        var kullanici = new Kullanici { UserName = eposta, Email = eposta, EmailConfirmed = true, AdSoyad = adSoyad };
        var sonuc = await kullanicilar.CreateAsync(kullanici, Sifre);
        if (sonuc.Succeeded)
            sonuc = await kullanicilar.AddToRoleAsync(kullanici, rol);
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(
                $"Demo kullanıcısı ({eposta}) oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
        return kullanici;
    }
}
