using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models;

// Telefon için IdentityUser'ın kendi PhoneNumber alanı kullanılır.
public class Kullanici : IdentityUser
{
    [MaxLength(100)]
    public string AdSoyad { get; set; } = "";
}
