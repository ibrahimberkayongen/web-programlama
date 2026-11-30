using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class HizmetService(AppDbContext db)
{
    public Task<List<Hizmet>> ListeleAsync(bool yalnizcaAktifler = false) =>
        db.Hizmetler.AsNoTracking()
            .Where(h => !yalnizcaAktifler || h.AktifMi)
            .OrderBy(h => h.Ad)
            .ToListAsync();

    public Task<Hizmet?> GetirAsync(int id) =>
        db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);

    public async Task<Sonuc<int>> OlusturAsync(KullaniciBaglami baglam, HizmetGirdisi girdi)
    {
        if (!baglam.AdminMi)
            return Sonuc<int>.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var ad = girdi.Ad.Trim();
        if (await AdKullaniliyorMuAsync(ad, haricId: 0))
            return Sonuc<int>.Basarisiz(HataTuru.Cakisma, $"\"{ad}\" adında bir hizmet zaten var.");

        var hizmet = new Hizmet();
        Aktar(girdi, hizmet);
        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        return Sonuc<int>.Basarili(hizmet.Id);
    }

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int id, HizmetGirdisi girdi)
    {
        if (!baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Hizmet bulunamadı.");

        var ad = girdi.Ad.Trim();
        if (await AdKullaniliyorMuAsync(ad, haricId: id))
            return Sonuc.Basarisiz(HataTuru.Cakisma, $"\"{ad}\" adında bir hizmet zaten var.");

        Aktar(girdi, hizmet);
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public async Task<Sonuc> SilAsync(KullaniciBaglami baglam, int id)
    {
        if (!baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Hizmet bulunamadı.");

        // Randevu → Hizmet ilişkisi Restrict: geçmiş randevuların ücreti ve adı kaybolmasın.
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
            return Sonuc.Basarisiz(HataTuru.Gecersiz,
                "Bu hizmete ait randevular olduğu için silinemez. Bunun yerine pasif yapabilirsiniz.");

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    // Veritabanındaki benzersiz indeks büyük/küçük harfe duyarlı; burada "Aşı" ile "aşı" da aynı sayılır.
    private Task<bool> AdKullaniliyorMuAsync(string ad, int haricId) =>
        db.Hizmetler.AnyAsync(h => h.Ad.ToLower() == ad.ToLower() && h.Id != haricId);

    private static void Aktar(HizmetGirdisi girdi, Hizmet hizmet)
    {
        hizmet.Ad = girdi.Ad.Trim();
        hizmet.Aciklama = string.IsNullOrWhiteSpace(girdi.Aciklama) ? null : girdi.Aciklama.Trim();
        hizmet.SureDakika = girdi.SureDakika;
        hizmet.Ucret = girdi.Ucret;
        hizmet.AktifMi = girdi.AktifMi;
    }
}
