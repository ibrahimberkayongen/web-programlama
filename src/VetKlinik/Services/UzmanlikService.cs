using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class UzmanlikService(AppDbContext db)
{
    public Task<List<UzmanlikAlani>> ListeleAsync() =>
        db.UzmanlikAlanlari.AsNoTracking().OrderBy(u => u.Ad).ToListAsync();

    public Task<UzmanlikAlani?> GetirAsync(int id) =>
        db.UzmanlikAlanlari.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);

    public async Task<Sonuc<int>> OlusturAsync(KullaniciBaglami baglam, UzmanlikGirdisi girdi)
    {
        if (!baglam.AdminMi)
            return Sonuc<int>.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var ad = girdi.Ad.Trim();
        if (await AdKullaniliyorMuAsync(ad, haricId: 0))
            return Sonuc<int>.Basarisiz(HataTuru.Cakisma, $"\"{ad}\" adında bir uzmanlık alanı zaten var.");

        var uzmanlik = new UzmanlikAlani { Ad = ad };
        db.UzmanlikAlanlari.Add(uzmanlik);
        await db.SaveChangesAsync();
        return Sonuc<int>.Basarili(uzmanlik.Id);
    }

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int id, UzmanlikGirdisi girdi)
    {
        if (!baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var uzmanlik = await db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Uzmanlık alanı bulunamadı.");

        var ad = girdi.Ad.Trim();
        if (await AdKullaniliyorMuAsync(ad, haricId: id))
            return Sonuc.Basarisiz(HataTuru.Cakisma, $"\"{ad}\" adında bir uzmanlık alanı zaten var.");

        uzmanlik.Ad = ad;
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    // Çoka-çok ara tablodaki (VeterinerUzmanliklari) satırlar cascade ile silinir;
    // hekim kaydı etkilenmez, yalnızca bu uzmanlık listesinden çıkar.
    public async Task<Sonuc> SilAsync(KullaniciBaglami baglam, int id)
    {
        if (!baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var uzmanlik = await db.UzmanlikAlanlari.FindAsync(id);
        if (uzmanlik is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Uzmanlık alanı bulunamadı.");

        db.UzmanlikAlanlari.Remove(uzmanlik);
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    private Task<bool> AdKullaniliyorMuAsync(string ad, int haricId) =>
        db.UzmanlikAlanlari.AnyAsync(u => u.Ad.ToLower() == ad.ToLower() && u.Id != haricId);
}
