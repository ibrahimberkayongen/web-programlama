using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class AsiService(AppDbContext db)
{
    public Task<AsiKaydi?> GetirAsync(int id) =>
        db.AsiKayitlari.AsNoTracking().Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);

    public async Task<Sonuc> EkleAsync(KullaniciBaglami baglam, int hayvanId, AsiGirdisi girdi)
    {
        if (await YetkiHatasiAsync(baglam, hayvanId) is Sonuc yetki) return yetki;
        if (Kontrol(girdi) is string hata) return Sonuc.Basarisiz(HataTuru.Gecersiz, hata);

        db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = hayvanId,
            AsiAdi = girdi.AsiAdi.Trim(),
            YapilmaTarihi = girdi.YapilmaTarihi,
            SonrakiDozTarihi = girdi.SonrakiDozTarihi,
            VeterinerId = baglam.VeterinerId // Admin eklerse boş kalır
        });
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int asiId, AsiGirdisi girdi)
    {
        var kayit = await db.AsiKayitlari.FindAsync(asiId);
        if (kayit is null) return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Aşı kaydı bulunamadı.");

        if (await YetkiHatasiAsync(baglam, kayit.EvcilHayvanId) is Sonuc yetki) return yetki;
        if (Kontrol(girdi) is string hata) return Sonuc.Basarisiz(HataTuru.Gecersiz, hata);

        kayit.AsiAdi = girdi.AsiAdi.Trim();
        kayit.YapilmaTarihi = girdi.YapilmaTarihi;
        kayit.SonrakiDozTarihi = girdi.SonrakiDozTarihi;
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public async Task<Sonuc> SilAsync(KullaniciBaglami baglam, int asiId)
    {
        if (!baglam.AdminMi) return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var kayit = await db.AsiKayitlari.FindAsync(asiId);
        if (kayit is null) return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Aşı kaydı bulunamadı.");

        db.AsiKayitlari.Remove(kayit);
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    // Admin tüm hayvanlara, Veteriner yalnızca randevusu olan hastalarına aşı yazar. Üye yalnızca okur.
    private async Task<Sonuc?> YetkiHatasiAsync(KullaniciBaglami baglam, int hayvanId)
    {
        if (!baglam.AdminMi && !baglam.VeterinerMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var hastaMi = await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId &&
            (baglam.AdminMi || h.Randevular.Any(r => r.VeterinerId == baglam.VeterinerId &&
                r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)));
        return hastaMi ? null : Sonuc.Basarisiz(HataTuru.Bulunamadi, "Evcil hayvan bulunamadı.");
    }

    private static string? Kontrol(AsiGirdisi girdi)
    {
        if (girdi.YapilmaTarihi > DateOnly.FromDateTime(DateTime.Today))
            return "Yapılma tarihi bugünden ileri olamaz.";
        if (girdi.SonrakiDozTarihi is DateOnly sonraki && sonraki <= girdi.YapilmaTarihi)
            return "Sonraki doz tarihi yapılma tarihinden sonra olmalıdır.";
        return null;
    }
}
