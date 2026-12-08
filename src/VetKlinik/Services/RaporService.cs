using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

// Yalnızca Admin'in gördüğü özetler: hizmet-ciro raporu (spec §6) ve admin paneli.
public class RaporService(AppDbContext db, TimeProvider zaman)
{
    private DateOnly Bugun => DateOnly.FromDateTime(zaman.GetLocalNow().DateTime);

    // baslangic/bitis: iki ucu dahil, randevunun başlangıç gününe göre (RandevuService.ListeleAsync ile aynı kural).
    public async Task<Sonuc<List<HizmetCiroSatiri>>> HizmetCiroAsync(
        KullaniciBaglami baglam, DateOnly? baslangic, DateOnly? bitis)
    {
        if (!baglam.AdminMi)
            return Sonuc<List<HizmetCiroSatiri>>.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);
        if (baslangic > bitis)
            return Sonuc<List<HizmetCiroSatiri>>.Basarisiz(HataTuru.Gecersiz, "Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        DateTime? alt = baslangic?.ToDateTime(TimeOnly.MinValue);
        DateTime? ust = bitis?.AddDays(1).ToDateTime(TimeOnly.MinValue);

        // GroupBy SQL'e çevrilir: GROUP BY hizmet + COUNT(*) / COUNT(CASE…) / SUM(CASE…).
        var satirlar = await db.Randevular.AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
            .Where(r => alt == null || r.Baslangic >= alt)
            .Where(r => ust == null || r.Baslangic < ust)
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
            .Select(g => new HizmetCiroSatiri(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                // Randevu.Ucret: randevu alındığı andaki ücret; hizmetin fiyatı sonradan değişse de geçmiş ciro korunur.
                g.Sum(r => r.Durum == RandevuDurumu.Tamamlandi ? r.Ucret : 0m)))
            .ToListAsync();

        return Sonuc<List<HizmetCiroSatiri>>.Basarili(
            satirlar.OrderByDescending(s => s.Ciro).ThenBy(s => s.HizmetAdi).ToList());
    }

    public async Task<Sonuc<PanelOzeti>> PanelOzetiAsync(KullaniciBaglami baglam)
    {
        if (!baglam.AdminMi)
            return Sonuc<PanelOzeti>.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var bugun = Bugun;
        var ayBasi = new DateOnly(bugun.Year, bugun.Month, 1);
        var ayCirosu = await HizmetCiroAsync(baglam, ayBasi, ayBasi.AddMonths(1).AddDays(-1));

        var uyeRolu = db.Roles.Where(r => r.Name == Roller.Uye).Select(r => r.Id);
        var gunBasi = bugun.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        return Sonuc<PanelOzeti>.Basarili(new PanelOzeti(
            UyeSayisi: await db.UserRoles.CountAsync(ur => uyeRolu.Contains(ur.RoleId)),
            VeterinerSayisi: await db.Veterinerler.CountAsync(),
            HayvanSayisi: await db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi: await db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            BuAyCiro: ayCirosu.Deger!.Sum(s => s.Ciro),
            BugunkuRandevular: await db.Randevular.AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner).ThenInclude(v => v.Kullanici)
                .Where(r => r.Baslangic >= gunBasi && r.Baslangic < gunSonu)
                .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
                .OrderBy(r => r.Baslangic)
                .ToListAsync()));
    }
}
