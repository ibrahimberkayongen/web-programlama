using System.Data;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class RandevuService(AppDbContext db, TimeProvider zaman)
{
    public const int AdimDakika = 15;

    // Çakışma hesabına giren durumlar (spec §4 kural 7). Reddedilen ve iptal edilen saat yeniden açılır.
    private static readonly RandevuDurumu[] DoluDurumlar =
        [RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi];

    // Kliniğin yerel saati. GetLocalNow().DateTime'ın Kind'ı Unspecified'dır;
    // Npgsql "timestamp without time zone" kolonuna yalnızca böyle bir değeri yazar.
    private DateTime Simdi => zaman.GetLocalNow().DateTime;

    // Spec §5: Admin tümünü, Veteriner kendi randevularını, sahip kendi hayvanlarının randevularını görür.
    private static Expression<Func<Randevu, bool>> Gorunur(KullaniciBaglami b) =>
        r => b.AdminMi
             || (b.VeterinerId != null && r.VeterinerId == b.VeterinerId)
             || r.EvcilHayvan.SahipId == b.KullaniciId;

    // baslangic/bitis: iki ucu dahil, randevunun başlangıç gününe göre (API: ?baslangic=&bitis=).
    public Task<List<Randevu>> ListeleAsync(KullaniciBaglami baglam, RandevuDurumu? durum = null,
        DateOnly? baslangic = null, DateOnly? bitis = null)
    {
        DateTime? alt = baslangic?.ToDateTime(TimeOnly.MinValue);
        DateTime? ust = bitis?.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner).ThenInclude(v => v.Kullanici)
            .Where(Gorunur(baglam))
            .Where(r => durum == null || r.Durum == durum)
            .Where(r => alt == null || r.Baslangic >= alt)
            .Where(r => ust == null || r.Baslangic < ust)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();
    }

    public Task<Randevu?> GetirAsync(KullaniciBaglami baglam, int id) =>
        db.Randevular.AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner).ThenInclude(v => v.Kullanici)
            .Include(r => r.MuayeneNotu)
            .Where(Gorunur(baglam))
            .FirstOrDefaultAsync(r => r.Id == id);

    // Spec §4 durum geçişleri tablosu.
    public Task<Sonuc> OnaylaAsync(KullaniciBaglami baglam, int id) =>
        DegistirAsync(baglam, id, hekimIslemi: true, r =>
        {
            if (r.Durum != RandevuDurumu.Bekliyor) return "Yalnızca bekleyen randevular onaylanabilir.";
            r.Durum = RandevuDurumu.Onaylandi;
            return null;
        });

    public Task<Sonuc> ReddetAsync(KullaniciBaglami baglam, int id, string? redNedeni) =>
        DegistirAsync(baglam, id, hekimIslemi: true, r =>
        {
            if (r.Durum != RandevuDurumu.Bekliyor) return "Yalnızca bekleyen randevular reddedilebilir.";
            var neden = redNedeni?.Trim();
            if (string.IsNullOrEmpty(neden)) return "Red nedeni zorunludur.";
            if (neden.Length > 300) return "Red nedeni en fazla 300 karakter olabilir.";
            r.Durum = RandevuDurumu.Reddedildi;
            r.RedNedeni = neden;
            return null;
        });

    public Task<Sonuc> IptalAsync(KullaniciBaglami baglam, int id) =>
        DegistirAsync(baglam, id, hekimIslemi: false, r =>
        {
            if (r.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
                return "Yalnızca bekleyen ya da onaylanmış randevular iptal edilebilir.";
            if (r.Baslangic <= Simdi) return "Saati gelmiş randevu iptal edilemez.";
            r.Durum = RandevuDurumu.IptalEdildi;
            return null;
        });

    // Durum ve muayene notu tek SaveChanges ile birlikte yazılır.
    public Task<Sonuc> TamamlaAsync(KullaniciBaglami baglam, int id, MuayeneNotuGirdisi girdi) =>
        DegistirAsync(baglam, id, hekimIslemi: true, r =>
        {
            if (r.Durum != RandevuDurumu.Onaylandi) return "Yalnızca onaylanmış randevular tamamlanabilir.";
            if (r.Baslangic > Simdi) return "Randevu saati gelmeden tamamlanamaz.";
            if (string.IsNullOrWhiteSpace(girdi.Teshis)) return "Teşhis zorunludur.";
            r.Durum = RandevuDurumu.Tamamlandi;
            r.MuayeneNotu = new MuayeneNotu
            {
                Teshis = girdi.Teshis.Trim(),
                Tedavi = string.IsNullOrWhiteSpace(girdi.Tedavi) ? null : girdi.Tedavi.Trim(),
                Notlar = string.IsNullOrWhiteSpace(girdi.Notlar) ? null : girdi.Notlar.Trim(),
                OlusturmaTarihi = Simdi
            };
            return null;
        });

    // hekimIslemi: onay/red/tamamlama → Admin ya da randevunun hekimi.
    // Değilse (iptal) → Admin ya da hayvanın sahibi; Veteriner iptal edemez.
    // Rolü uygun ama randevu kendisinin değilse Bulunamadi (spec §4).
    private async Task<Sonuc> DegistirAsync(KullaniciBaglami b, int id, bool hekimIslemi, Func<Randevu, string?> uygula)
    {
        var rolUygun = b.AdminMi || (hekimIslemi ? b.VeterinerMi : !b.VeterinerMi);
        if (!rolUygun) return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var randevu = await db.Randevular.FirstOrDefaultAsync(r => r.Id == id &&
            (b.AdminMi || (hekimIslemi
                ? b.VeterinerId != null && r.VeterinerId == b.VeterinerId
                : r.EvcilHayvan.SahipId == b.KullaniciId)));
        if (randevu is null) return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Randevu bulunamadı.");

        if (uygula(randevu) is string hata) return Sonuc.Basarisiz(HataTuru.Gecersiz, hata);

        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public async Task<Sonuc<int>> OlusturAsync(KullaniciBaglami baglam, RandevuGirdisi girdi)
    {
        if (baglam.VeterinerMi && !baglam.AdminMi)
            return Sonuc<int>.Basarisiz(HataTuru.Yetkisiz, "Randevuyu hayvan sahibi ya da yönetici oluşturur.");

        // Spec §4: kontroller ve kayıt tek Serializable transaction'da. Aynı anda aynı saate gelen iki istekten
        // biri PostgreSQL tarafından 40001 (serialization failure) ile geri çevrilir.
        try
        {
            await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var kontrol = await KontrolEtAsync(baglam, girdi);
            if (kontrol.Hata is not null) return kontrol.Hata;

            var randevu = new Randevu
            {
                EvcilHayvanId = girdi.EvcilHayvanId,
                VeterinerId = girdi.VeterinerId,
                HizmetId = girdi.HizmetId,
                Baslangic = girdi.Baslangic,
                Bitis = kontrol.Bitis,
                Ucret = kontrol.Ucret, // hizmetin bugünkü fiyatı; sonradan değişse de randevuda korunur
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = Simdi
            };
            db.Randevular.Add(randevu);
            await db.SaveChangesAsync();
            await islem.CommitAsync();
            return Sonuc<int>.Basarili(randevu.Id);
        }
        catch (Exception ex) when (SerilestirmeHatasiMi(ex))
        {
            return Sonuc<int>.Basarisiz(HataTuru.Cakisma, "Bu saat az önce doldu. Lütfen başka bir saat seçin.");
        }
    }

    // Bekleyen randevunun gününü, saatini ve (aynı hizmeti veren) hekimini değiştirir.
    // Hayvan ve hizmet değişmez; oluşturmadaki 8 kontrol aynen uygulanır, yalnızca randevunun kendisi
    // çakışma hesabından çıkarılır. Yetki iptal ile aynı: Admin ya da hayvanın sahibi.
    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int id, int veterinerId, DateTime baslangic)
    {
        if (baglam.VeterinerMi && !baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        try
        {
            await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var randevu = await db.Randevular.FirstOrDefaultAsync(r => r.Id == id &&
                (baglam.AdminMi || r.EvcilHayvan.SahipId == baglam.KullaniciId));
            if (randevu is null) return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Randevu bulunamadı.");
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return Sonuc.Basarisiz(HataTuru.Gecersiz, "Yalnızca onay bekleyen randevuların tarihi değiştirilebilir.");

            var girdi = new RandevuGirdisi
            {
                EvcilHayvanId = randevu.EvcilHayvanId,
                HizmetId = randevu.HizmetId,
                VeterinerId = veterinerId,
                Baslangic = baslangic
            };
            var kontrol = await KontrolEtAsync(baglam, girdi, haricRandevuId: randevu.Id);
            if (kontrol.Hata is not null) return kontrol.Hata;

            // Ücret değişmez: randevu alındığı günkü fiyat korunur.
            randevu.VeterinerId = veterinerId;
            randevu.Baslangic = baslangic;
            randevu.Bitis = kontrol.Bitis;
            await db.SaveChangesAsync();
            await islem.CommitAsync();
            return Sonuc.Basarili();
        }
        catch (Exception ex) when (SerilestirmeHatasiMi(ex))
        {
            return Sonuc.Basarisiz(HataTuru.Cakisma, "Bu saat az önce doldu. Lütfen başka bir saat seçin.");
        }
    }

    // Spec §4'teki 8 kontrol, sırayla; ilk hatada durur.
    // haricRandevuId: tarih değiştirilirken randevunun kendi eski saati çakışma sayılmasın diye (yeni randevuda 0).
    private async Task<(Sonuc<int>? Hata, DateTime Bitis, decimal Ucret)> KontrolEtAsync(
        KullaniciBaglami baglam, RandevuGirdisi girdi, int haricRandevuId = 0)
    {
        static (Sonuc<int>?, DateTime, decimal) Hata(HataTuru tur, string mesaj) =>
            (Sonuc<int>.Basarisiz(tur, mesaj), default, default);

        // 1. Hayvan var ve çağırana ait (Admin için sahiplik şartı yok).
        var hayvanVar = await db.EvcilHayvanlar.AnyAsync(h =>
            h.Id == girdi.EvcilHayvanId && (baglam.AdminMi || h.SahipId == baglam.KullaniciId));
        if (!hayvanVar) return Hata(HataTuru.Bulunamadi, "Evcil hayvan bulunamadı.");

        // 2. Hizmet var ve aktif.
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == girdi.HizmetId && h.AktifMi);
        if (hizmet is null) return Hata(HataTuru.Gecersiz, "Seçilen hizmet şu anda verilmiyor.");

        // 3. Hekim bu hizmeti verebiliyor (hekim yoksa da aynı mesaj).
        var veriyor = await db.Veterinerler.AnyAsync(v =>
            v.Id == girdi.VeterinerId && v.Hizmetler.Any(h => h.Id == girdi.HizmetId));
        if (!veriyor) return Hata(HataTuru.Gecersiz, "Seçilen veteriner bu hizmeti vermiyor.");

        // 4. Başlangıç gelecekte.
        var bas = girdi.Baslangic;
        if (bas <= Simdi) return Hata(HataTuru.Gecersiz, "Randevu saati gelecekte olmalıdır.");

        // 5. Bitiş = başlangıç + hizmet süresi; klinik o gün açık ve aralık klinik saatleri içinde.
        var bitis = bas.AddMinutes(hizmet.SureDakika);
        var tarih = DateOnly.FromDateTime(bas);
        var klinik = await db.KlinikCalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(s => s.Gun == bas.DayOfWeek);
        if (klinik is null || klinik.KapaliMi)
            return Hata(HataTuru.Gecersiz, $"Klinik {bas.DayOfWeek.TurkceAd()} günleri kapalı.");

        var basSaat = TimeOnly.FromDateTime(bas);
        var bitisSaat = TimeOnly.FromDateTime(bitis);
        if (DateOnly.FromDateTime(bitis) != tarih || basSaat < klinik.Acilis || bitisSaat > klinik.Kapanis)
            return Hata(HataTuru.Gecersiz,
                $"Randevu, klinik çalışma saatleri ({klinik.Acilis:HH:mm}–{klinik.Kapanis:HH:mm}) içinde olmalıdır.");

        // 6. Aralık hekimin o günkü müsaitlik aralıklarından birine tamamen sığıyor.
        var musait = await db.MusaitlikAraliklari.AnyAsync(a =>
            a.VeterinerId == girdi.VeterinerId && a.Gun == bas.DayOfWeek &&
            a.Baslangic <= basSaat && a.Bitis >= bitisSaat);
        if (!musait) return Hata(HataTuru.Gecersiz, "Seçilen saat veterinerin müsaitlik aralıkları dışında.");

        // 7. Hekimin dolu randevularıyla çakışma yok: [b1, e1) ile [b2, e2) ancak b1 < e2 && e1 > b2 ise çakışır.
        var hekimDolu = await db.Randevular.AnyAsync(r =>
            r.Id != haricRandevuId &&
            r.VeterinerId == girdi.VeterinerId && DoluDurumlar.Contains(r.Durum) &&
            bas < r.Bitis && bitis > r.Baslangic);
        if (hekimDolu)
            return Hata(HataTuru.Cakisma, await CakismaMesajiAsync(girdi.HizmetId, girdi.VeterinerId, bas, haricRandevuId));

        // 8. Aynı hayvanın çakışan randevusu yok (başka hekimle de olsa).
        var hayvanDolu = await db.Randevular.AnyAsync(r =>
            r.Id != haricRandevuId &&
            r.EvcilHayvanId == girdi.EvcilHayvanId && DoluDurumlar.Contains(r.Durum) &&
            bas < r.Bitis && bitis > r.Baslangic);
        if (hayvanDolu) return Hata(HataTuru.Cakisma, "Bu evcil hayvanın aynı saatte başka bir randevusu var.");

        return (null, bitis, hizmet.Ucret);
    }

    // Aynı hekimin aynı gündeki uygun saatlerinden istenen saate en yakını önerilir (eşitlikte erken olan).
    private async Task<string> CakismaMesajiAsync(int hizmetId, int veterinerId, DateTime istenen, int haricRandevuId)
    {
        var saatler = (await UygunSaatleriGetirAsync(hizmetId, DateOnly.FromDateTime(istenen), veterinerId, haricRandevuId))
            .SelectMany(h => h.Saatler);
        var oneri = saatler
            .OrderBy(s => Math.Abs((s - istenen).Ticks))
            .ThenBy(s => s)
            .Select(s => (DateTime?)s)
            .FirstOrDefault();
        return oneri is DateTime o
            ? $"Veteriner bu saatte dolu. En yakın boş saat: {o:HH:mm}."
            : "Veteriner bu saatte dolu ve o gün başka boş saati yok.";
    }

    // Spec §4: hizmeti verebilen her hekim için müsaitlik aralığı içinde 15 dakikalık adımlarla,
    // hizmet süresinin sığdığı, çakışmasız ve gelecekteki başlangıç saatleri.
    // haricRandevuId: tarih değiştirme ekranında randevunun kendi eski saati boş görünsün diye.
    public async Task<List<HekimUygunSaatleri>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih,
        int? veterinerId = null, int haricRandevuId = 0)
    {
        var hizmet = await db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi);
        var klinik = await db.KlinikCalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(s => s.Gun == tarih.DayOfWeek);
        if (hizmet is null || klinik is null || klinik.KapaliMi) return [];

        var hekimler = await db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.MusaitlikAraliklari.Where(a => a.Gun == tarih.DayOfWeek))
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId) && (veterinerId == null || v.Id == veterinerId))
            .OrderBy(v => v.Kullanici.AdSoyad)
            .ToListAsync();

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var hekimIdleri = hekimler.Select(v => v.Id).ToList();
        var dolular = await db.Randevular.AsNoTracking()
            .Where(r => r.Id != haricRandevuId &&
                        hekimIdleri.Contains(r.VeterinerId) && DoluDurumlar.Contains(r.Durum) &&
                        r.Baslangic < gunBasi.AddDays(1) && r.Bitis > gunBasi)
            .Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis })
            .ToListAsync();

        var simdi = Simdi;
        var sonuc = new List<HekimUygunSaatleri>();
        foreach (var v in hekimler)
        {
            var saatler = new List<DateTime>();
            foreach (var aralik in v.MusaitlikAraliklari.OrderBy(a => a.Baslangic))
            {
                // Müsaitlik klinik saatleriyle sınırlanır (klinik saatleri sonradan daraltılmış olabilir).
                var ilk = gunBasi + Max(aralik.Baslangic, klinik.Acilis).ToTimeSpan();
                var son = gunBasi + Min(aralik.Bitis, klinik.Kapanis).ToTimeSpan();
                for (var bas = ilk; bas.AddMinutes(hizmet.SureDakika) <= son; bas = bas.AddMinutes(AdimDakika))
                {
                    var bitis = bas.AddMinutes(hizmet.SureDakika);
                    var dolu = dolular.Any(d => d.VeterinerId == v.Id && bas < d.Bitis && bitis > d.Baslangic);
                    if (bas > simdi && !dolu) saatler.Add(bas);
                }
            }
            sonuc.Add(new HekimUygunSaatleri(v.Id, v.Kullanici.AdSoyad, v.Unvan, saatler));
        }
        return sonuc;
    }

    private static TimeOnly Max(TimeOnly a, TimeOnly b) => a > b ? a : b;
    private static TimeOnly Min(TimeOnly a, TimeOnly b) => a < b ? a : b;

    // 40001, SaveChanges'te DbUpdateException içinde; okumada ya da Commit'te doğrudan PostgresException olarak gelir.
    private static bool SerilestirmeHatasiMi(Exception ex) =>
        ex is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure };
}
