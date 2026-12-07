using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class EvcilHayvanService(AppDbContext db, FotografService fotograflar, TimeProvider zaman)
{
    // Spec §5: sahiplik filtresi sorgunun içinde uygulanır, başkasının kaydı hiç okunmaz.
    // Admin hepsini, sahip kendi hayvanlarını, Veteriner reddedilmemiş/iptal edilmemiş randevusu olan hastalarını görür.
    private static Expression<Func<EvcilHayvan, bool>> Gorunur(KullaniciBaglami b) =>
        h => b.AdminMi
             || h.SahipId == b.KullaniciId
             || (b.VeterinerId != null && h.Randevular.Any(r => r.VeterinerId == b.VeterinerId &&
                    r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi));

    public Task<List<EvcilHayvan>> ListeleAsync(KullaniciBaglami baglam) =>
        db.EvcilHayvanlar.AsNoTracking()
            .Include(h => h.Sahip)
            .Where(Gorunur(baglam))
            .OrderBy(h => h.Ad)
            .ToListAsync();

    private static readonly CompareInfo Turkce = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    // Spec §7: MCP araçları hayvanı adıyla bulur. Yalnızca çağıranın kendi hayvanları aranır;
    // karşılaştırma Türkçe kurallarıyla büyük/küçük harf duyarsızdır (İ/i, I/ı). Kullanıcı başına
    // hayvan sayısı az olduğu için karşılaştırma bellekte yapılır.
    public async Task<List<EvcilHayvan>> AdaGoreBulAsync(KullaniciBaglami baglam, string ad)
    {
        var aranan = ad.Trim();
        var hayvanlar = await db.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.SahipId == baglam.KullaniciId)
            .OrderBy(h => h.Id)
            .ToListAsync();
        return hayvanlar.Where(h => Turkce.Compare(h.Ad.Trim(), aranan, CompareOptions.IgnoreCase) == 0).ToList();
    }

    public Task<EvcilHayvan?> GetirAsync(KullaniciBaglami baglam, int id) =>
        db.EvcilHayvanlar.AsNoTracking()
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapilmaTarihi))
                .ThenInclude(a => a.Veteriner)
                .ThenInclude(v => v!.Kullanici)
            .Where(Gorunur(baglam))
            .FirstOrDefaultAsync(h => h.Id == id);

    // Spec §6/§7: { gecmis, yaklasan }. Görünürlük GetirAsync'teki kuralla aynıdır; görünmeyen hayvan → null.
    public async Task<AsiTakvimi?> AsiTakvimiGetirAsync(KullaniciBaglami baglam, int hayvanId)
    {
        var hayvan = await GetirAsync(baglam, hayvanId);
        if (hayvan is null) return null;

        var bugun = DateOnly.FromDateTime(zaman.GetLocalNow().DateTime);
        var kayitlar = hayvan.AsiKayitlari;
        return new AsiTakvimi(
            kayitlar.OrderByDescending(a => a.YapilmaTarihi).ToList(),
            kayitlar.Where(a => a.SonrakiDozTarihi >= bugun).OrderBy(a => a.SonrakiDozTarihi).ToList());
    }

    public async Task<Sonuc<int>> OlusturAsync(KullaniciBaglami baglam, EvcilHayvanGirdisi girdi)
    {
        if (baglam.AdminMi || baglam.VeterinerMi)
            return Sonuc<int>.Basarisiz(HataTuru.Yetkisiz, "Evcil hayvan kaydını sahibi kendi hesabından oluşturur.");

        if (Kontrol(girdi) is string hata)
            return Sonuc<int>.Basarisiz(HataTuru.Gecersiz, hata);

        var hayvan = new EvcilHayvan { SahipId = baglam.KullaniciId };
        Aktar(girdi, hayvan);
        if (girdi.Fotograf is not null)
            hayvan.FotografYolu = await fotograflar.KaydetAsync(girdi.Fotograf);

        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        return Sonuc<int>.Basarili(hayvan.Id);
    }

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int id, EvcilHayvanGirdisi girdi)
    {
        var hayvan = await DuzenlenebilirAsync(baglam, id);
        if (hayvan is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Evcil hayvan bulunamadı.");

        if (Kontrol(girdi) is string hata)
            return Sonuc.Basarisiz(HataTuru.Gecersiz, hata);

        Aktar(girdi, hayvan);
        var eskiFotograf = hayvan.FotografYolu;
        if (girdi.Fotograf is not null)
            hayvan.FotografYolu = await fotograflar.KaydetAsync(girdi.Fotograf);
        else if (girdi.FotografiKaldir)
            hayvan.FotografYolu = null;

        await db.SaveChangesAsync();

        // Eski dosya, veritabanı güncellendikten sonra silinir.
        if (eskiFotograf != hayvan.FotografYolu)
            fotograflar.Sil(eskiFotograf);
        return Sonuc.Basarili();
    }

    public async Task<Sonuc> SilAsync(KullaniciBaglami baglam, int id)
    {
        var hayvan = await DuzenlenebilirAsync(baglam, id);
        if (hayvan is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Evcil hayvan bulunamadı.");

        // Randevu → EvcilHayvan ilişkisi Restrict: muayene geçmişi kaybolmasın.
        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
            return Sonuc.Basarisiz(HataTuru.Gecersiz, "Randevu geçmişi olan evcil hayvan silinemez.");

        var fotograf = hayvan.FotografYolu;
        db.EvcilHayvanlar.Remove(hayvan); // aşı kayıtları cascade ile silinir
        await db.SaveChangesAsync();
        fotograflar.Sil(fotograf);
        return Sonuc.Basarili();
    }

    // Düzenleme ve silme: yalnızca Admin ya da sahibi. Veteriner hastasını görür ama değiştiremez.
    private Task<EvcilHayvan?> DuzenlenebilirAsync(KullaniciBaglami baglam, int id) =>
        db.EvcilHayvanlar.FirstOrDefaultAsync(h => h.Id == id && (baglam.AdminMi || h.SahipId == baglam.KullaniciId));

    private static string? Kontrol(EvcilHayvanGirdisi girdi)
    {
        if (girdi.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            return "Doğum tarihi bugünden ileri olamaz.";
        if (girdi.Kilo <= 0)
            return "Kilo 0'dan büyük olmalıdır.";
        return girdi.Fotograf is null ? null : FotografService.Dogrula(girdi.Fotograf);
    }

    private static void Aktar(EvcilHayvanGirdisi girdi, EvcilHayvan hayvan)
    {
        hayvan.Ad = girdi.Ad.Trim();
        hayvan.Tur = girdi.Tur.Trim();
        hayvan.Irk = string.IsNullOrWhiteSpace(girdi.Irk) ? null : girdi.Irk.Trim();
        hayvan.DogumTarihi = girdi.DogumTarihi;
        hayvan.Kilo = girdi.Kilo;
    }
}
