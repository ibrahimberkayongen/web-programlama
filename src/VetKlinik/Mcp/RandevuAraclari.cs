using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;
using VetKlinik.Services;
using VetKlinik.Services.Girdiler;

namespace VetKlinik.Mcp;

[McpServerToolType]
public static class RandevuAraclari
{
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Bir hizmet ve gün için boş hekimleri ve randevu başlangıç saatlerini listeler. Yanıtta aktif hizmetler (id ve ad) de bulunur.")]
    public static async Task<string> UygunSaatler(
        HizmetService hizmetler, RandevuService randevular,
        [Description("Hizmet Id'si; bilinmiyorsa yanıttaki hizmet listesine bakın")] int hizmetId,
        [Description("Gün, yyyy-MM-dd biçiminde, ör. 2026-12-14")] DateOnly tarih)
    {
        var aktifler = await hizmetler.ListeleAsync(yalnizcaAktifler: true);
        var sb = new StringBuilder("Aktif hizmetler: ")
            .AppendJoin(", ", aktifler.Select(h => $"{h.Id} = {h.Ad} ({h.SureDakika} dk)"))
            .AppendLine();

        var hizmet = aktifler.FirstOrDefault(h => h.Id == hizmetId);
        if (hizmet is null) return sb.Append($"{hizmetId} numaralı aktif hizmet yok.").ToString();

        var bos = (await randevular.UygunSaatleriGetirAsync(hizmetId, tarih)).Where(h => h.Saatler.Count > 0).ToList();
        sb.AppendLine($"{McpMetin.Tarih(tarih)} için {hizmet.Ad} uygun saatleri:");
        if (bos.Count == 0)
            return sb.Append("Boş saat yok (klinik kapalı, hekim müsait değil ya da saatler dolu).").ToString();

        foreach (var h in bos)
            sb.AppendLine($"- {h.Unvan} {h.AdSoyad} (veterinerId={h.VeterinerId}): " +
                          string.Join(", ", h.Saatler.Select(s => s.ToString("HH:mm"))));
        return sb.Append($"Randevu için randevu_olustur aracında baslangic alanına ör. {tarih:yyyy-MM-dd}T{bos[0].Saatler[0]:HH:mm}:00 yazın.").ToString();
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Evcil hayvanınız için Bekliyor durumunda randevu talebi oluşturur. Saat doluysa nedenini ve en yakın boş saati bildirir.")]
    public static async Task<string> RandevuOlustur(
        McpKullanici kim, EvcilHayvanService hayvanlar, RandevuService randevular,
        [Description("Hayvanın adı, ör. Pamuk")] string hayvanAdi,
        [Description("Hizmet Id'si (uygun_saatler yanıtındaki hizmet listesi)")] int hizmetId,
        [Description("Veteriner Id'si (uygun_saatler yanıtındaki veterinerId)")] int veterinerId,
        [Description("Başlangıç; klinik saatiyle, saat dilimi olmadan: yyyy-MM-ddTHH:mm:ss")] DateTime baslangic,
        [Description("Aynı adlı birden fazla hayvan varsa adaylar listesindeki hayvanId; yoksa boş bırakın")] int? hayvanId = null)
    {
        var baglam = await kim.BaglamAsync();
        var (hayvan, mesaj) = await HayvanBulucu.BulAsync(hayvanlar, baglam, hayvanAdi, hayvanId);
        if (hayvan is null) return mesaj!;

        var sonuc = await randevular.OlusturAsync(baglam, new RandevuGirdisi
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            // Spec §3: zamanlar kliniğin yerel saati; "Z" ya da ofset gelirse duvar saati korunur.
            Baslangic = DateTime.SpecifyKind(baslangic, DateTimeKind.Unspecified)
        });
        if (!sonuc.BasariliMi) return "Randevu oluşturulamadı: " + McpMetin.Hata(sonuc);

        var r = (await randevular.GetirAsync(baglam, sonuc.Deger))!;
        return $"Randevu talebi alındı (randevuId={r.Id}): {r.EvcilHayvan.Ad}, {r.Hizmet.Ad}, " +
               $"{r.Veteriner.Unvan} {r.Veteriner.Kullanici.AdSoyad}, {McpMetin.Zaman(r.Baslangic)}–{r.Bitis:HH:mm}, " +
               $"ücret {r.Ucret:0.##} TL. Durum: Bekliyor (hekim onayı bekleniyor).";
    }

    [McpServerTool(Name = "randevu_iptal", Destructive = true)]
    [Description("Kendi randevunuzu iptal eder. Yalnızca bekleyen ya da onaylanmış ve saati gelmemiş randevular iptal edilebilir.")]
    public static async Task<string> RandevuIptal(
        McpKullanici kim, RandevuService randevular,
        [Description("İptal edilecek randevunun Id'si")] int randevuId)
    {
        var sonuc = await randevular.IptalAsync(await kim.BaglamAsync(), randevuId);
        return sonuc.BasariliMi
            ? $"{randevuId} numaralı randevu iptal edildi."
            : "Randevu iptal edilemedi: " + McpMetin.Hata(sonuc);
    }
}
