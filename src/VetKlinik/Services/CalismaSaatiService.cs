using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class CalismaSaatiService(AppDbContext db)
{
    // 7 satır olduğu için sıralama bellekte yapılır (Pazartesi → Pazar).
    public async Task<List<KlinikCalismaSaati>> ListeleAsync()
    {
        var saatler = await db.KlinikCalismaSaatleri.AsNoTracking().ToListAsync();
        return saatler.OrderBy(s => s.Gun.HaftaSirasi()).ToList();
    }

    public Task<KlinikCalismaSaati?> GetirAsync(int id) =>
        db.KlinikCalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    // Ana sayfadaki "Bugün" satırı için; tarih çağırandan gelir (TimeProvider controller'da).
    public Task<KlinikCalismaSaati?> BugunAsync(DateOnly bugun) =>
        db.KlinikCalismaSaatleri.AsNoTracking().FirstOrDefaultAsync(s => s.Gun == bugun.DayOfWeek);

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int id, CalismaSaatiGirdisi girdi)
    {
        if (!baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var saat = await db.KlinikCalismaSaatleri.FindAsync(id);
        if (saat is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Çalışma saati kaydı bulunamadı.");

        if (!girdi.KapaliMi && girdi.Acilis >= girdi.Kapanis)
            return Sonuc.Basarisiz(HataTuru.Gecersiz, "Kapanış saati açılış saatinden sonra olmalıdır.");

        // Hekim müsaitlikleri klinik saatleri dışına taşamaz. Saatler daralıyor ya da gün
        // kapatılıyorsa önce o günkü müsaitlik aralıklarının düzeltilmesi gerekir.
        var tasanAralikSayisi = await db.MusaitlikAraliklari.CountAsync(a =>
            a.Gun == saat.Gun &&
            (girdi.KapaliMi || a.Baslangic < girdi.Acilis || a.Bitis > girdi.Kapanis));
        if (tasanAralikSayisi > 0)
            return Sonuc.Basarisiz(HataTuru.Gecersiz,
                $"Bu değişiklikle {tasanAralikSayisi} veteriner müsaitlik aralığı klinik saatleri dışında kalıyor. " +
                "Önce o aralıkları düzenleyin.");

        saat.Acilis = girdi.Acilis;
        saat.Kapanis = girdi.Kapanis;
        saat.KapaliMi = girdi.KapaliMi;
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }
}
