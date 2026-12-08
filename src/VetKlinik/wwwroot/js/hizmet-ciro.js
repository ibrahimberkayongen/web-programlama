// Admin rapor sayfası: /api/raporlar/hizmet-ciro ucunu jQuery ile çağırır ve tabloyu sayfa yenilenmeden çizer.
// GET isteği olduğu için RequestVerificationToken başlığı gerekmez (yalnızca /api yazma istekleri ister).
$(function () {
    const $form = $('#raporFormu');
    if ($form.length === 0) return;
    const $sonuc = $('#raporSonucu');
    const para = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });

    // Varsayılan aralık: içinde bulunulan ay (yerel tarih; toISOString UTC'ye kaydırabileceği için kullanılmaz).
    function isoTarih(d) {
        return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
    }
    const bugun = new Date();
    $('#baslangic').val(isoTarih(new Date(bugun.getFullYear(), bugun.getMonth(), 1)));
    $('#bitis').val(isoTarih(new Date(bugun.getFullYear(), bugun.getMonth() + 1, 0)));

    $form.on('submit', function (e) {
        e.preventDefault();
        yukle();
    });
    yukle();

    function yukle() {
        $sonuc.empty().append($('<p class="text-muted">').text('Rapor yükleniyor…'));
        $.getJSON('/api/raporlar/hizmet-ciro', { baslangic: $('#baslangic').val(), bitis: $('#bitis').val() })
            .done(ciz)
            .fail(function (xhr) {
                const mesaj = (xhr.responseJSON && xhr.responseJSON.detail) || 'Rapor alınamadı. Sayfayı yenileyip tekrar deneyin.';
                $sonuc.empty().append($('<div class="alert alert-danger">').text(mesaj));
            });
    }

    function ciz(satirlar) {
        $sonuc.empty();
        if (satirlar.length === 0) {
            $sonuc.append($('<p class="text-muted">').text('Bu aralıkta onaylanan ya da tamamlanan randevu yok.'));
            return;
        }
        const toplam = { randevu: 0, onaylanan: 0, tamamlanan: 0, ciro: 0 };
        const $govde = $('<tbody>');
        satirlar.forEach(function (s) {
            toplam.randevu += s.randevuSayisi;
            toplam.onaylanan += s.onaylananSayisi;
            toplam.tamamlanan += s.tamamlananSayisi;
            toplam.ciro += s.ciro;
            $govde.append($('<tr>').append(
                $('<td>').text(s.hizmetAdi),
                $('<td class="text-end">').text(s.randevuSayisi),
                $('<td class="text-end">').text(s.onaylananSayisi),
                $('<td class="text-end">').text(s.tamamlananSayisi),
                $('<td class="text-end">').text(para.format(s.ciro))));
        });
        const $alt = $('<tfoot class="fw-semibold">').append($('<tr>').append(
            $('<td>').text('Toplam'),
            $('<td class="text-end">').text(toplam.randevu),
            $('<td class="text-end">').text(toplam.onaylanan),
            $('<td class="text-end">').text(toplam.tamamlanan),
            $('<td class="text-end">').text(para.format(toplam.ciro))));
        const $baslik = $('<thead>').append($('<tr>').append(
            $('<th>').text('Hizmet'),
            $('<th class="text-end">').text('Randevu'),
            $('<th class="text-end">').text('Onaylanan'),
            $('<th class="text-end">').text('Tamamlanan'),
            $('<th class="text-end">').text('Ciro')));
        $sonuc.append($('<div class="table-responsive">').append(
            $('<table class="table align-middle">').append($baslik, $govde, $alt)));
    }
});
