using VetKlinik.Models;

namespace VetKlinik.Services;

// Bir hayvanın aşı geçmişi ve bugünden itibaren vadesi gelecek dozlar. API ve MCP aynı tipi kullanır.
public sealed record AsiTakvimi(List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan);
