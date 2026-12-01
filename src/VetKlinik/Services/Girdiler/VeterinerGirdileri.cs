using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Services.Girdiler;

// Veterinerin kendi profil sayfasında düzenleyebildiği alanlar.
public class VeterinerProfilGirdisi
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3-100 karakter olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur.")]
    [StringLength(50, ErrorMessage = "Unvan en fazla 50 karakter olabilir.")]
    [Display(Name = "Unvan")]
    public string Unvan { get; set; } = "Vet. Hek.";

    [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Biyografi")]
    public string? Biyografi { get; set; }

    public static VeterinerProfilGirdisi ProfilKopyala(Veteriner v) => new()
    {
        AdSoyad = v.Kullanici.AdSoyad,
        Telefon = v.Kullanici.PhoneNumber,
        Unvan = v.Unvan,
        Biyografi = v.Biyografi
    };
}

// Admin ayrıca uzmanlıkları ve verebildiği hizmetleri belirler.
public class VeterinerGirdisi : VeterinerProfilGirdisi
{
    public List<int> UzmanlikIdleri { get; set; } = [];
    public List<int> HizmetIdleri { get; set; } = [];

    public static VeterinerGirdisi Kopyala(Veteriner v) => new()
    {
        AdSoyad = v.Kullanici.AdSoyad,
        Telefon = v.Kullanici.PhoneNumber,
        Unvan = v.Unvan,
        Biyografi = v.Biyografi,
        UzmanlikIdleri = v.Uzmanliklar.Select(u => u.Id).ToList(),
        HizmetIdleri = v.Hizmetler.Select(h => h.Id).ToList()
    };
}

// Hesap açılırken giriş bilgileri de alınır. Veteriner hesabını yalnızca Admin açar (spec §5).
public class VeterinerOlusturGirdisi : VeterinerGirdisi
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "İlk şifre")]
    public string Sifre { get; set; } = "";
}
