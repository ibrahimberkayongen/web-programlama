using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class SeedData
{
    public static async Task CalistirAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var rolYoneticisi = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in Roller.Tumu)
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
        }

        var config = sp.GetRequiredService<IConfiguration>();
        var email = config["Admin:Email"]
            ?? throw new InvalidOperationException("Admin:Email ayarı eksik.");
        var sifre = config["Admin:Sifre"]
            ?? throw new InvalidOperationException("Admin:Sifre ayarı eksik.");

        var kullaniciYoneticisi = sp.GetRequiredService<UserManager<Kullanici>>();
        if (await kullaniciYoneticisi.FindByEmailAsync(email) is null)
        {
            var admin = new Kullanici
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                AdSoyad = "Sistem Yöneticisi"
            };
            var sonuc = await kullaniciYoneticisi.CreateAsync(admin, sifre);
            if (!sonuc.Succeeded)
                throw new InvalidOperationException(
                    "Admin oluşturulamadı: " + string.Join(", ", sonuc.Errors.Select(e => e.Description)));
            await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
        }

        if (!await db.KlinikCalismaSaatleri.AnyAsync())
        {
            foreach (var gun in Enum.GetValues<DayOfWeek>())
            {
                db.KlinikCalismaSaatleri.Add(gun switch
                {
                    DayOfWeek.Sunday => new KlinikCalismaSaati
                        { Gun = gun, Acilis = new TimeOnly(0, 0), Kapanis = new TimeOnly(0, 0), KapaliMi = true },
                    DayOfWeek.Saturday => new KlinikCalismaSaati
                        { Gun = gun, Acilis = new TimeOnly(10, 0), Kapanis = new TimeOnly(14, 0) },
                    _ => new KlinikCalismaSaati
                        { Gun = gun, Acilis = new TimeOnly(9, 0), Kapanis = new TimeOnly(18, 0) }
                });
            }
            await db.SaveChangesAsync();
        }
    }
}
