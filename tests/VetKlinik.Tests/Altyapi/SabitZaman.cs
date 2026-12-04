namespace VetKlinik.Tests.Altyapi;

// Servisler "şimdi"yi TimeProvider.GetLocalNow()'dan alır. Yerel saat dilimini UTC yaparak
// GetLocalNow()'ın makinenin saat diliminden bağımsız olarak tam verilen değeri döndürmesini sağlarız.
public sealed class SabitZaman(DateTime simdi) : TimeProvider
{
    // Pazartesi 7 Aralık 2026, 08:00 — test randevuları bir hafta sonrasına (14 Aralık) kurulur.
    public static readonly SabitZaman Varsayilan = new(new DateTime(2026, 12, 7, 8, 0, 0));

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(simdi, DateTimeKind.Utc));
}

public static class Tarih
{
    // 14 Aralık 2026 Pazartesi; 13 Aralık Pazar (klinik kapalı).
    public static DateTime Pzt(int saat, int dakika = 0) => new(2026, 12, 14, saat, dakika, 0);
    public static readonly DateOnly Pazartesi = new(2026, 12, 14);
    public static readonly DateOnly Pazar = new(2026, 12, 13);
}
