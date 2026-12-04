using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Tests.Altyapi;

// Spec §8: testler gerçek PostgreSQL'de, "vetklinik_test" veritabanında çalışır.
// Parola, uygulamanın user-secrets'ından okunur; yalnızca veritabanı adı değiştirilir.
public sealed class TestVeritabani : IAsyncLifetime
{
    public string BaglantiDizesi { get; }

    public TestVeritabani()
    {
        var ayarlar = new ConfigurationBuilder()
            .AddUserSecrets(typeof(AppDbContext).Assembly)
            .Build();
        var asil = ayarlar.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("user-secrets içinde ConnectionStrings:DefaultConnection yok.");
        BaglantiDizesi = new NpgsqlConnectionStringBuilder(asil) { Database = "vetklinik_test" }.ConnectionString;
    }

    public AppDbContext YeniBaglam() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(BaglantiDizesi).Options);

    // Test oturumu başında veritabanı sıfırdan kurulur. Klinik saatleri SeedData'daki gibi eklenir
    // (Gun alanı benzersiz olduğu için testler bunları tekrar eklemez).
    public async Task InitializeAsync()
    {
        await using var db = YeniBaglam();
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            db.KlinikCalismaSaatleri.Add(gun switch
            {
                DayOfWeek.Sunday => new KlinikCalismaSaati { Gun = gun, KapaliMi = true },
                DayOfWeek.Saturday => new KlinikCalismaSaati { Gun = gun, Acilis = new(10, 0), Kapanis = new(15, 0) },
                _ => new KlinikCalismaSaati { Gun = gun, Acilis = new(9, 0), Kapanis = new(18, 0) }
            });
        }
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

// Tüm DB testleri tek koleksiyonda: aynı veritabanını paylaşırlar ve sırayla çalışırlar.
[CollectionDefinition("Veritabani")]
public class VeritabaniKoleksiyonu : ICollectionFixture<TestVeritabani>;
