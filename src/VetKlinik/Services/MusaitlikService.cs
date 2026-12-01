using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class MusaitlikService(AppDbContext db)
{
    public async Task<List<MusaitlikAraligi>> ListeleAsync(int veterinerId)
    {
        var araliklar = await db.MusaitlikAraliklari.AsNoTracking()
            .Where(a => a.VeterinerId == veterinerId)
            .ToListAsync();
        return araliklar.OrderBy(a => a.Gun.HaftaSirasi()).ThenBy(a => a.Baslangic).ToList();
    }

    public Task<MusaitlikAraligi?> GetirAsync(int id) =>
        db.MusaitlikAraliklari.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);

    public async Task<Sonuc> EkleAsync(KullaniciBaglami baglam, int veterinerId, MusaitlikGirdisi girdi)
    {
        if (YetkiHatasi(baglam, veterinerId) is Sonuc yetki) return yetki;

        if (!await db.Veterinerler.AnyAsync(v => v.Id == veterinerId))
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Veteriner bulunamadı.");

        if (await KurallariKontrolEtAsync(veterinerId, girdi, haricId: 0) is Sonuc kural) return kural;

        db.MusaitlikAraliklari.Add(new MusaitlikAraligi
        {
            VeterinerId = veterinerId,
            Gun = girdi.Gun,
            Baslangic = girdi.Baslangic,
            Bitis = girdi.Bitis
        });
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int id, MusaitlikGirdisi girdi)
    {
        var aralik = await db.MusaitlikAraliklari.FindAsync(id);
        if (aralik is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Müsaitlik aralığı bulunamadı.");

        if (YetkiHatasi(baglam, aralik.VeterinerId) is Sonuc yetki) return yetki;
        if (await KurallariKontrolEtAsync(aralik.VeterinerId, girdi, haricId: id) is Sonuc kural) return kural;

        aralik.Gun = girdi.Gun;
        aralik.Baslangic = girdi.Baslangic;
        aralik.Bitis = girdi.Bitis;
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public async Task<Sonuc> SilAsync(KullaniciBaglami baglam, int id)
    {
        var aralik = await db.MusaitlikAraliklari.FindAsync(id);
        if (aralik is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Müsaitlik aralığı bulunamadı.");

        if (YetkiHatasi(baglam, aralik.VeterinerId) is Sonuc yetki) return yetki;

        db.MusaitlikAraliklari.Remove(aralik);
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    // Admin her hekimin, Veteriner yalnızca kendi müsaitliğini yönetir.
    // Başka hekimin kaydı "yok" sayılır (spec §4: rolü uygun ama kayıt kendisinin değil → Bulunamadi).
    private static Sonuc? YetkiHatasi(KullaniciBaglami baglam, int veterinerId)
    {
        if (baglam.AdminMi || baglam.VeterinerId == veterinerId) return null;
        return baglam.VeterinerMi
            ? Sonuc.Basarisiz(HataTuru.Bulunamadi, "Müsaitlik aralığı bulunamadı.")
            : Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);
    }

    private async Task<Sonuc?> KurallariKontrolEtAsync(int veterinerId, MusaitlikGirdisi girdi, int haricId)
    {
        if (girdi.Baslangic >= girdi.Bitis)
            return Sonuc.Basarisiz(HataTuru.Gecersiz, "Bitiş saati başlangıç saatinden sonra olmalıdır.");

        var klinik = await db.KlinikCalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(s => s.Gun == girdi.Gun);
        if (klinik is null || klinik.KapaliMi)
            return Sonuc.Basarisiz(HataTuru.Gecersiz, $"Klinik {girdi.Gun.TurkceAd()} günleri kapalı.");

        if (girdi.Baslangic < klinik.Acilis || girdi.Bitis > klinik.Kapanis)
            return Sonuc.Basarisiz(HataTuru.Gecersiz,
                $"Aralık, kliniğin {girdi.Gun.TurkceAd()} saatleri ({klinik.Acilis:HH:mm}–{klinik.Kapanis:HH:mm}) içinde olmalıdır.");

        // İki aralık [b1, e1) ve [b2, e2) ancak b1 < e2 ve e1 > b2 ise çakışır; bitişik aralıklar serbesttir.
        var cakisiyor = await db.MusaitlikAraliklari.AnyAsync(a =>
            a.VeterinerId == veterinerId && a.Gun == girdi.Gun && a.Id != haricId &&
            girdi.Baslangic < a.Bitis && girdi.Bitis > a.Baslangic);
        if (cakisiyor)
            return Sonuc.Basarisiz(HataTuru.Cakisma, "Bu aralık aynı gündeki başka bir müsaitlik aralığıyla çakışıyor.");

        return null;
    }
}
