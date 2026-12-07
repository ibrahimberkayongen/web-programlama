using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

// Araç parametrelerinden DI'da kayıtlı olanlar (servisler, McpKullanici, TimeProvider) istekten çözülür;
// geri kalanlar istemcinin gönderdiği argümanlardır ve JSON şemasında görünür.
[McpServerToolType]
public static class HayvanAraclari
{
    [McpServerTool(Name = "evcil_hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının kendi evcil hayvanlarını listeler: ad, tür, ırk ve yaş.")]
    public static async Task<string> EvcilHayvanlarim(McpKullanici kim, EvcilHayvanService hayvanlar, TimeProvider zaman)
    {
        var baglam = await kim.BaglamAsync();
        var liste = (await hayvanlar.ListeleAsync(baglam)).Where(h => h.SahipId == baglam.KullaniciId).ToList();
        if (liste.Count == 0) return "Kayıtlı evcil hayvanınız yok.";

        var bugun = McpMetin.Bugun(zaman);
        return "Evcil hayvanlarınız:\n" + string.Join("\n", liste.Select(h => "- " + McpMetin.Hayvan(h, bugun)));
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Bir evcil hayvanın aşı geçmişini ve yaklaşan dozlarını gösterir. Hayvan adıyla aranır; büyük/küçük harf fark etmez.")]
    public static async Task<string> AsiTakviminiGetir(
        McpKullanici kim, EvcilHayvanService hayvanlar,
        [Description("Hayvanın adı, ör. Pamuk")] string hayvanAdi,
        [Description("Aynı adlı birden fazla hayvan varsa adaylar listesindeki hayvanId; yoksa boş bırakın")] int? hayvanId = null)
    {
        var baglam = await kim.BaglamAsync();
        var (hayvan, mesaj) = await HayvanBulucu.BulAsync(hayvanlar, baglam, hayvanAdi, hayvanId);
        if (hayvan is null) return mesaj!;

        var takvim = await hayvanlar.AsiTakvimiGetirAsync(baglam, hayvan.Id);
        if (takvim is null) return $"\"{hayvanAdi}\" adında hayvanınız bulunamadı.";

        var sb = new StringBuilder($"{hayvan.Ad} aşı takvimi\n\nYaklaşan dozlar:\n");
        if (takvim.Yaklasan.Count == 0) sb.AppendLine("- Yaklaşan doz yok.");
        foreach (var a in takvim.Yaklasan)
            sb.AppendLine($"- {a.AsiAdi}: {McpMetin.Tarih(a.SonrakiDozTarihi!.Value)}");

        sb.Append("\nGeçmiş:\n");
        if (takvim.Gecmis.Count == 0) sb.AppendLine("- Aşı kaydı yok.");
        foreach (var a in takvim.Gecmis)
            sb.AppendLine($"- {a.AsiAdi}: {McpMetin.Tarih(a.YapilmaTarihi)}" +
                          (a.SonrakiDozTarihi is DateOnly s ? $" (sonraki doz {McpMetin.Tarih(s)})" : ""));
        return sb.ToString().TrimEnd();
    }
}
