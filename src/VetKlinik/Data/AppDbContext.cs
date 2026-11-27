using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Kullanici>(options)
{
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikAraligi> MusaitlikAraliklari => Set<MusaitlikAraligi>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();
    public DbSet<McpAnahtari> McpAnahtarlari => Set<McpAnahtari>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Tek klinik, tek saat dilimi: tüm zamanlar yerel saat olarak saklanır.
        builder.Properties<DateTime>().HaveColumnType("timestamp without time zone");
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // Identity tabloları

        b.Entity<KlinikCalismaSaati>().HasIndex(x => x.Gun).IsUnique();
        b.Entity<Hizmet>().HasIndex(x => x.Ad).IsUnique();
        b.Entity<UzmanlikAlani>().HasIndex(x => x.Ad).IsUnique();

        b.Entity<Veteriner>(e =>
        {
            e.HasIndex(x => x.KullaniciId).IsUnique();
            e.HasOne(x => x.Kullanici).WithMany()
                .HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Uzmanliklar).WithMany(x => x.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));
            e.HasMany(x => x.Hizmetler).WithMany(x => x.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));
        });

        b.Entity<MusaitlikAraligi>()
            .HasOne(x => x.Veteriner).WithMany(x => x.MusaitlikAraliklari)
            .HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<EvcilHayvan>()
            .HasOne(x => x.Sahip).WithMany()
            .HasForeignKey(x => x.SahipId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<AsiKaydi>(e =>
        {
            e.HasOne(x => x.EvcilHayvan).WithMany(x => x.AsiKayitlari)
                .HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Veteriner).WithMany()
                .HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Randevu>(e =>
        {
            // Randevusu olan hayvan/hekim/hizmet silinemez; hizmet pasifleştirilir.
            e.HasOne(x => x.EvcilHayvan).WithMany(x => x.Randevular)
                .HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Veteriner).WithMany(x => x.Randevular)
                .HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hizmet).WithMany()
                .HasForeignKey(x => x.HizmetId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Durum).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => new { x.VeterinerId, x.Baslangic });
        });

        b.Entity<MuayeneNotu>(e =>
        {
            e.HasIndex(x => x.RandevuId).IsUnique();
            e.HasOne(x => x.Randevu).WithOne(x => x.MuayeneNotu)
                .HasForeignKey<MuayeneNotu>(x => x.RandevuId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<McpAnahtari>(e =>
        {
            e.HasIndex(x => x.AnahtarHash).IsUnique();
            e.HasOne(x => x.Kullanici).WithMany()
                .HasForeignKey(x => x.KullaniciId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
