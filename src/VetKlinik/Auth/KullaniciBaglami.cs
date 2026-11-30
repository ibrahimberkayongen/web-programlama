namespace VetKlinik.Auth;

// Spec §5: "kim çağırıyor" bilgisi. Her servis metoduna parametre olarak verilir;
// servis, sahiplik ve rol kontrollerini bu nesneye bakarak yapar.
public sealed record KullaniciBaglami(string KullaniciId, bool AdminMi, bool VeterinerMi, int? VeterinerId);
