using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Auth;

namespace VetKlinik.Areas.Admin.Controllers;

// Sayfa yalnızca iskeleti çizer; veriyi hizmet-ciro.js /api/raporlar/hizmet-ciro'dan alır.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarController : Controller
{
    public IActionResult Index() => View();
}
