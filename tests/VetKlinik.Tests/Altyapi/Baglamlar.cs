using VetKlinik.Auth;
using VetKlinik.Models;

namespace VetKlinik.Tests.Altyapi;

public static class Baglamlar
{
    public static readonly KullaniciBaglami Admin = new("test-admin", AdminMi: true, VeterinerMi: false, VeterinerId: null);
    public static KullaniciBaglami Uye(Kullanici k) => new(k.Id, false, false, null);
    public static KullaniciBaglami Hekim(Veteriner v) => new(v.KullaniciId, false, true, v.Id);
}
