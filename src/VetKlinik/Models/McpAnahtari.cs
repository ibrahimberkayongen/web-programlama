using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models;

public class McpAnahtari
{
    public int Id { get; set; }

    public string KullaniciId { get; set; } = "";
    public Kullanici Kullanici { get; set; } = null!;

    // Ham anahtarın SHA-256 hash'i (hex, 64 karakter). Ham anahtar saklanmaz.
    [MaxLength(64)]
    public string AnahtarHash { get; set; } = "";

    // Listede anahtarı tanımak için ilk karakterler, ör. "vk_3fA9".
    [MaxLength(12)]
    public string Onek { get; set; } = "";

    public DateTime OlusturmaTarihi { get; set; }
    public DateTime? SonKullanim { get; set; }
    public bool IptalMi { get; set; }
}
