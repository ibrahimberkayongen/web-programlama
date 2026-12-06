// Randevu Al 1. adım: "Saatleri göster" sayfayı yenilemeden /api/uygun-saatler'den doldurulur.
// JS kapalıysa form normal GET olarak gönderilir ve sunucu aynı listeyi çizer (RandevularController.Al).
$(function () {
    const $form = $('#saatFormu');
    if ($form.length === 0) return;
    const $sonuc = $('#saatler');
    const token = $('input[name="__RequestVerificationToken"]').first().val();
    const postAdresi = $form.data('post-adresi');

    // Tarayıcı "required" alanları submit'ten önce denetler; buraya yalnızca dolu form gelir.
    $form.on('submit', function (e) {
        e.preventDefault();
        const hayvanId = $('#hayvanId').val();
        const hizmetId = $('#hizmetId').val();
        const tarih = $('#tarih').val();
        $sonuc.empty().append($('<p class="text-muted">').text('Saatler yükleniyor…'));

        $.getJSON('/api/uygun-saatler', { hizmetId: hizmetId, tarih: tarih })
            .done(function (hekimler) {
                // Adres çubuğu güncellenir: sayfa yenilenirse sunucu aynı seçimi gösterir.
                history.replaceState(null, '', '?' + $form.serialize());
                ciz(hekimler, hayvanId, hizmetId);
            })
            .fail(function (xhr) {
                const mesaj = (xhr.responseJSON && xhr.responseJSON.detail) || 'Saatler alınamadı. Sayfayı yenileyip tekrar deneyin.';
                $sonuc.empty().append($('<div class="alert alert-danger">').text(mesaj));
            });
    });

    function ciz(hekimler, hayvanId, hizmetId) {
        $sonuc.empty();
        const bos = hekimler.filter(function (h) { return h.saatler.length > 0; });
        if (bos.length === 0) {
            $sonuc.append($('<p class="text-muted">').text('Bu tarihte seçilen hizmet için boş saat yok. Başka bir gün deneyin.'));
            return;
        }
        bos.forEach(function (hekim) {
            const $dugmeler = $('<div class="d-flex flex-wrap gap-2">');
            hekim.saatler.forEach(function (saat) {
                // "2026-12-07T09:15:00" → değer "2026-12-07T09:15", etiket "09:15".
                // Date nesnesi kullanılmaz: tarayıcının saat dilimi değeri kaydırmasın.
                const $f = $('<form method="post">').attr('action', postAdresi);
                [['__RequestVerificationToken', token], ['EvcilHayvanId', hayvanId], ['HizmetId', hizmetId],
                 ['VeterinerId', hekim.veterinerId], ['Baslangic', saat.substring(0, 16)]]
                    .forEach(function (alan) {
                        $f.append($('<input type="hidden">').attr('name', alan[0]).val(alan[1]));
                    });
                $f.append($('<button type="submit" class="btn btn-sm btn-outline-success">').text(saat.substring(11, 16)));
                $dugmeler.append($f);
            });
            // Hekim adı .text() ile eklenir (HTML enjeksiyonu yok).
            $sonuc.append($('<div class="card mb-3">').append($('<div class="card-body">').append(
                $('<h2 class="h5">').text(hekim.unvan + ' ' + hekim.adSoyad), $dugmeler)));
        });
    }
});
