namespace VetKlinik.Services;

// UygunSaatleriGetirAsync sonucu: bir hekim ve o gün alınabilecek başlangıç saatleri.
public sealed record HekimUygunSaatleri(int VeterinerId, string AdSoyad, string Unvan, List<DateTime> Saatler);
