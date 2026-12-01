using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Services;

public class VeterinerService(AppDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
{
    public Task<List<Veteriner>> ListeleAsync(int? uzmanlikId = null, int? hizmetId = null) =>
        db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Where(v => uzmanlikId == null || v.Uzmanliklar.Any(u => u.Id == uzmanlikId))
            .Where(v => hizmetId == null || v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.Kullanici.AdSoyad)
            .AsSplitQuery() // iki koleksiyon Include'u: tek sorgu yerine kartezyen çarpımsız 3 sorgu
            .ToListAsync();

    public Task<Veteriner?> GetirAsync(int id) =>
        db.Veterinerler.AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

    public async Task<Sonuc<int>> OlusturAsync(KullaniciBaglami baglam, VeterinerOlusturGirdisi girdi)
    {
        if (!baglam.AdminMi)
            return Sonuc<int>.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        if (await kullaniciYoneticisi.FindByEmailAsync(girdi.Email) is not null)
            return Sonuc<int>.Basarisiz(HataTuru.Cakisma, "Bu e-posta adresiyle kayıtlı bir hesap zaten var.");

        // Hesap, rol ve veteriner kaydı birlikte oluşur ya da hiçbiri oluşmaz.
        // UserManager aynı (scoped) AppDbContext'i kullandığı için işlem onu da kapsar.
        await using var islem = await db.Database.BeginTransactionAsync();

        var kullanici = new Kullanici
        {
            UserName = girdi.Email,
            Email = girdi.Email,
            EmailConfirmed = true,
            AdSoyad = girdi.AdSoyad.Trim(),
            PhoneNumber = girdi.Telefon
        };
        var hesap = await kullaniciYoneticisi.CreateAsync(kullanici, girdi.Sifre);
        if (!hesap.Succeeded)
            return Sonuc<int>.Basarisiz(HataTuru.Gecersiz, HatalariBirlestir(hesap));

        var rol = await kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Veteriner);
        if (!rol.Succeeded)
            return Sonuc<int>.Basarisiz(HataTuru.Gecersiz, HatalariBirlestir(rol));

        var veteriner = new Veteriner { KullaniciId = kullanici.Id };
        ProfiliAktar(girdi, veteriner);
        await IliskileriAtaAsync(girdi, veteriner);
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();

        await islem.CommitAsync();
        return Sonuc<int>.Basarili(veteriner.Id);
    }

    public async Task<Sonuc> GuncelleAsync(KullaniciBaglami baglam, int id, VeterinerGirdisi girdi)
    {
        if (!baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var veteriner = await IzlenenVeterinerAsync(id);
        if (veteriner is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Veteriner bulunamadı.");

        ProfiliAktar(girdi, veteriner);
        await IliskileriAtaAsync(girdi, veteriner);
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    // Veteriner yalnızca kendi profilini düzenler; uzmanlık ve hizmetleri Admin belirler.
    public async Task<Sonuc> ProfilGuncelleAsync(KullaniciBaglami baglam, VeterinerProfilGirdisi girdi)
    {
        if (baglam.VeterinerId is not int veterinerId)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var veteriner = await IzlenenVeterinerAsync(veterinerId);
        if (veteriner is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Veteriner bulunamadı.");

        ProfiliAktar(girdi, veteriner);
        await db.SaveChangesAsync();
        return Sonuc.Basarili();
    }

    public async Task<Sonuc> SilAsync(KullaniciBaglami baglam, int id)
    {
        if (!baglam.AdminMi)
            return Sonuc.Basarisiz(HataTuru.Yetkisiz, Sonuc.YetkisizMesaji);

        var veteriner = await db.Veterinerler.FindAsync(id);
        if (veteriner is null)
            return Sonuc.Basarisiz(HataTuru.Bulunamadi, "Veteriner bulunamadı.");

        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
            return Sonuc.Basarisiz(HataTuru.Gecersiz, "Randevusu bulunan veteriner silinemez.");
        if (await db.EvcilHayvanlar.AnyAsync(h => h.SahipId == veteriner.KullaniciId))
            return Sonuc.Basarisiz(HataTuru.Gecersiz, "Bu hesaba kayıtlı evcil hayvanlar olduğu için silinemez.");

        // Veteriner kaydı (müsaitlikleriyle birlikte, cascade) ve giriş hesabı birlikte silinir.
        // Aşı kayıtlarındaki VeterinerId alanı veritabanında NULL'a çekilir (SetNull).
        await using var islem = await db.Database.BeginTransactionAsync();

        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();

        var kullanici = await kullaniciYoneticisi.FindByIdAsync(veteriner.KullaniciId);
        if (kullanici is not null)
        {
            var silme = await kullaniciYoneticisi.DeleteAsync(kullanici);
            if (!silme.Succeeded)
                return Sonuc.Basarisiz(HataTuru.Gecersiz, HatalariBirlestir(silme));
        }

        await islem.CommitAsync();
        return Sonuc.Basarili();
    }

    private Task<Veteriner?> IzlenenVeterinerAsync(int id) =>
        db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == id);

    private static void ProfiliAktar(VeterinerProfilGirdisi girdi, Veteriner veteriner)
    {
        veteriner.Unvan = girdi.Unvan.Trim();
        veteriner.Biyografi = string.IsNullOrWhiteSpace(girdi.Biyografi) ? null : girdi.Biyografi.Trim();
        // Yeni kayıtta Kullanici navigation'ı boş; ad/telefon OlusturAsync'te zaten atanmış olur.
        if (veteriner.Kullanici is not null)
        {
            veteriner.Kullanici.AdSoyad = girdi.AdSoyad.Trim();
            veteriner.Kullanici.PhoneNumber = girdi.Telefon;
        }
    }

    // Çoka-çok listeler Clear + AddRange ile yenilenir; EF ara tablodaki farkı kendisi hesaplar.
    private async Task IliskileriAtaAsync(VeterinerGirdisi girdi, Veteriner veteriner)
    {
        var uzmanliklar = await db.UzmanlikAlanlari.Where(u => girdi.UzmanlikIdleri.Contains(u.Id)).ToListAsync();
        var hizmetler = await db.Hizmetler.Where(h => girdi.HizmetIdleri.Contains(h.Id)).ToListAsync();

        veteriner.Uzmanliklar.Clear();
        veteriner.Uzmanliklar.AddRange(uzmanliklar);
        veteriner.Hizmetler.Clear();
        veteriner.Hizmetler.AddRange(hizmetler);
    }

    private static string HatalariBirlestir(IdentityResult sonuc) =>
        string.Join(" ", sonuc.Errors.Select(e => e.Description).Distinct());
}
