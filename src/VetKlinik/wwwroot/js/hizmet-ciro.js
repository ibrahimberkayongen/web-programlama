// Admin rapor sayfası: /api/raporlar/hizmet-ciro ucunu jQuery ile çağırır; özet kutuları, çubuk grafiği ve tabloyu
// sayfa yenilenmeden çizer. GET isteği olduğu için RequestVerificationToken başlığı gerekmez.
// Grafik kütüphane kullanmaz: her çubuk, genişliği (değer / en büyük değer) yüzdesi olan bir <div>'dir.
$(function () {
    const $form = $('#raporFormu');
    if ($form.length === 0) return;
    const $sonuc = $('#raporSonucu');
    const para = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });

    // Yerel tarih → "yyyy-MM-dd" (toISOString UTC'ye kaydırabileceği için kullanılmaz).
    function isoTarih(d) {
        return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
    }

    // Hızlı dönem düğmeleri: tarih kutularını doldurur ve raporu hemen getirir.
    function donemAyarla(donem) {
        const bugun = new Date();
        const y = bugun.getFullYear(), a = bugun.getMonth();
        const araliklar = {
            'bu-ay': [new Date(y, a, 1), new Date(y, a + 1, 0)],
            'gecen-ay': [new Date(y, a - 1, 1), new Date(y, a, 0)],          // ayın 0. günü = önceki ayın son günü
            'son-30': [new Date(y, a, bugun.getDate() - 29), bugun]
        };
        $('#baslangic').val(isoTarih(araliklar[donem][0]));
        $('#bitis').val(isoTarih(araliklar[donem][1]));
        $form.find('[data-donem]').removeClass('aktif').attr('aria-pressed', 'false');
        $form.find('[data-donem="' + donem + '"]').addClass('aktif').attr('aria-pressed', 'true');
    }

    $form.on('click', '[data-donem]', function () {
        donemAyarla($(this).data('donem'));
        yukle();
    });
    // Tarih elle değişince hızlı dönem vurgusu kalkar.
    $('#baslangic, #bitis').on('change', function () {
        $form.find('[data-donem]').removeClass('aktif').attr('aria-pressed', 'false');
    });

    $form.on('submit', function (e) {
        e.preventDefault();
        yukle();
    });

    donemAyarla('bu-ay');   // varsayılan: içinde bulunulan ay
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

    function ikon(ad) {
        const ns = 'http://www.w3.org/2000/svg';
        const svg = document.createElementNS(ns, 'svg');
        svg.setAttribute('class', 'vk-ikon');
        svg.setAttribute('aria-hidden', 'true');
        const use = document.createElementNS(ns, 'use');
        use.setAttribute('href', '/img/ikonlar.svg#' + ad);
        svg.appendChild(use);
        return svg;
    }

    function ciz(satirlar) {
        $sonuc.empty();
        if (satirlar.length === 0) {
            $sonuc.append($('<div class="vk-panel vk-bos">').append(
                $('<div class="vk-bos-ikon">').append(ikon('grafik')),
                $('<p>').text('Bu aralıkta onaylanan ya da tamamlanan randevu yok.')));
            return;
        }
        const toplam = { randevu: 0, onaylanan: 0, tamamlanan: 0, ciro: 0 };
        satirlar.forEach(function (s) {
            toplam.randevu += s.randevuSayisi;
            toplam.onaylanan += s.onaylananSayisi;
            toplam.tamamlanan += s.tamamlananSayisi;
            toplam.ciro += s.ciro;
        });

        $sonuc.append(ozetKutulari(toplam), grafik(satirlar, toplam), tablo(satirlar, toplam));
    }

    function ozetKutulari(toplam) {
        const kutu = function (baslik, deger, ikonAdi) {
            return $('<div class="vk-kpi">').append(
                $('<span class="vk-kpi-ikon" aria-hidden="true">').append(ikon(ikonAdi)),
                $('<div>').append($('<p class="vk-kpi-etiket">').text(baslik), $('<p class="vk-kpi-deger">').text(deger)));
        };
        return $('<div class="vk-kpi-izgara">').append(
            kutu('Toplam randevu', toplam.randevu, 'takvim'),
            kutu('Tamamlanan', toplam.tamamlanan, 'onay'),
            kutu('Toplam ciro', para.format(toplam.ciro), 'cuzdan'));
    }

    // Ciro varsa çubuklar ciroya, hiç ciro yoksa (henüz tamamlanan yok) randevu sayısına göre çizilir.
    function grafik(satirlar, toplam) {
        const ciroyaGore = toplam.ciro > 0;
        const deger = function (s) { return ciroyaGore ? s.ciro : s.randevuSayisi; };
        const sirali = satirlar.slice().sort(function (x, y) { return deger(y) - deger(x); });
        const enBuyuk = Math.max.apply(null, sirali.map(deger)) || 1;

        const $liste = $('<ul class="vk-cubuklar">');
        sirali.forEach(function (s) {
            const yuzde = Math.round(deger(s) / enBuyuk * 100);
            $liste.append($('<li class="vk-cubuk">').append(
                $('<span class="vk-cubuk-ad">').text(s.hizmetAdi).attr('title', s.hizmetAdi),
                $('<div class="vk-cubuk-iz" aria-hidden="true">').append($('<div class="vk-cubuk-dolgu">').css('width', yuzde + '%')),
                $('<span class="vk-cubuk-deger">').append(
                    document.createTextNode(ciroyaGore ? para.format(s.ciro) : s.randevuSayisi + ' randevu'),
                    $('<small>').text(ciroyaGore ? s.randevuSayisi + ' randevu' : 'ciro yok'))));
        });
        return $('<section class="vk-panel mb-4">').append(
            $('<h2>').text(ciroyaGore ? 'Hizmetlere göre ciro' : 'Hizmetlere göre randevu sayısı'), $liste);
    }

    function tablo(satirlar, toplam) {
        const $govde = $('<tbody>');
        satirlar.forEach(function (s) {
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
        return $('<div class="table-responsive">').append(
            $('<table class="table align-middle">').append($baslik, $govde, $alt));
    }
});
