namespace VetKlinik.Services;

public enum HataTuru
{
    Bulunamadi,
    Gecersiz,
    Cakisma,
    Yetkisiz
}

// Servis metotlarının ortak dönüş tipi: ya başarılıdır ya da bir hata türü ve kullanıcıya
// gösterilecek mesaj taşır. MVC, API ve MCP bu hata türünü kendi karşılığına çevirir (spec §4).
public class Sonuc
{
    public const string YetkisizMesaji = "Bu işlem için yetkiniz yok.";

    public HataTuru? Hata { get; protected init; }
    public string? Mesaj { get; protected init; }
    public bool BasariliMi => Hata is null;

    public static Sonuc Basarili() => new();
    public static Sonuc Basarisiz(HataTuru hata, string mesaj) => new() { Hata = hata, Mesaj = mesaj };
}

// Başarılı olduğunda bir değer de döndüren sürüm (ör. yeni kaydın Id'si).
public class Sonuc<T> : Sonuc
{
    public T? Deger { get; private init; }

    public static Sonuc<T> Basarili(T deger) => new() { Deger = deger };
    public static new Sonuc<T> Basarisiz(HataTuru hata, string mesaj) => new() { Hata = hata, Mesaj = mesaj };
}
