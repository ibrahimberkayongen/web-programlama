// Randevu Al sayfası.
// 1. adım: "Saatleri göster" sayfayı yenilemeden /api/uygun-saatler'den doldurulur.
// 2. adım: saat düğmesine basınca randevu hemen gönderilmez; saat seçilir ve alttaki onay çubuğunda özet görünür.
//          "Randevuyu onayla" seçilen saatin POST formunu gönderir.
// JS kapalıysa: 1. adım normal GET, 2. adımda her saat düğmesi kendi formunu doğrudan gönderir (RandevularController.Al).
$(function () {
    const $form = $('#saatFormu');
    if ($form.length === 0) return;
    const $sonuc = $('#saatler');
    const $cubuk = $('#onayCubugu');
    const token = $('input[name="__RequestVerificationToken"]').first().val();
    const postAdresi = $form.data('post-adresi');
    const sprite = '/img/ikonlar.svg';
    let $seciliForm = null;

    // ---- 1. adım: saatleri getir ----
    // Tarayıcı "required" alanları submit'ten önce denetler; buraya yalnızca dolu form gelir.
    $form.on('submit', function (e) {
        e.preventDefault();
        const hayvanId = $('#hayvanId').val();
        const hizmetId = $('#hizmetId').val();
        const tarih = $('#tarih').val();
        secimiTemizle();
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

    function ikon(ad) {
        // Sunucudaki Ikon.Svg("ad") ile aynı işaretleme.
        const ns = 'http://www.w3.org/2000/svg';
        const svg = document.createElementNS(ns, 'svg');
        svg.setAttribute('class', 'vk-ikon');
        svg.setAttribute('aria-hidden', 'true');
        const use = document.createElementNS(ns, 'use');
        use.setAttribute('href', sprite + '#' + ad);
        svg.appendChild(use);
        return svg;
    }

    function basHarfler(adSoyad) {
        return adSoyad.split(' ').filter(Boolean).slice(0, 2).map(function (p) { return p[0].toLocaleUpperCase('tr-TR'); }).join('');
    }

    function ciz(hekimler, hayvanId, hizmetId) {
        $sonuc.empty();
        const bos = hekimler.filter(function (h) { return h.saatler.length > 0; });
        if (bos.length === 0) {
            $sonuc.append($('<div class="vk-panel vk-bos">').append(
                $('<div class="vk-bos-ikon">').append(ikon('takvim')),
                $('<p>').text('Bu tarihte seçilen hizmet için boş saat yok. Başka bir gün deneyin.')));
            return;
        }
        bos.forEach(function (hekim) {
            const hekimAdi = hekim.unvan + ' ' + hekim.adSoyad;
            // "2026-12-07T09:15:00" → saat 9 → Sabah. Date nesnesi kullanılmaz: tarayıcının saat dilimi değeri kaydırmasın.
            const sabah = hekim.saatler.filter(function (s) { return parseInt(s.substring(11, 13), 10) < 12; });
            const ogleden = hekim.saatler.filter(function (s) { return parseInt(s.substring(11, 13), 10) >= 12; });

            const $govde = $('<div class="card-body">').append(
                $('<div class="vk-hekim-saat-bas">').append(
                    $('<span class="vk-avatar" aria-hidden="true">').text(basHarfler(hekim.adSoyad)),
                    $('<div>').append(
                        $('<h2>').text(hekimAdi),          // .text(): HTML enjeksiyonu yok
                        $('<small>').text(hekim.saatler.length + ' boş saat'))));
            [['Sabah', sabah], ['Öğleden sonra', ogleden]].forEach(function (grup) {
                if (grup[1].length > 0) $govde.append(saatGrubu(grup[0], grup[1], hekim, hekimAdi, hayvanId, hizmetId));
            });
            $sonuc.append($('<div class="card vk-hekim-saat mb-3">').append($govde));
        });
    }

    function saatGrubu(baslik, saatler, hekim, hekimAdi, hayvanId, hizmetId) {
        const $liste = $('<div class="vk-saat-liste">');
        saatler.forEach(function (saat) {
            const $f = $('<form method="post">').attr('action', postAdresi)
                .attr('data-hekim', hekimAdi).attr('data-saat', saat.substring(11, 16));
            [['__RequestVerificationToken', token], ['EvcilHayvanId', hayvanId], ['HizmetId', hizmetId],
             ['VeterinerId', hekim.veterinerId], ['Baslangic', saat.substring(0, 16)]]
                .forEach(function (alan) {
                    $f.append($('<input type="hidden">').attr('name', alan[0]).val(alan[1]));
                });
            $f.append($('<button type="submit" class="vk-saat-btn" aria-pressed="false">').text(saat.substring(11, 16)));
            $liste.append($f);
        });
        return $('<div class="vk-saat-grup">').append($('<h3>').append(ikon('saat'), document.createTextNode(' ' + baslik)), $liste);
    }

    // ---- 2. adım: saat seç, özeti göster, onaylayınca gönder ----
    // Hem sunucunun hem JS'in çizdiği saat formları için tek dinleyici (#saatler içinde olay yetkilendirme).
    $sonuc.on('submit', 'form', function (e) {
        e.preventDefault();
        secimiTemizle();
        $seciliForm = $(this);
        $seciliForm.find('.vk-saat-btn').addClass('secili').attr('aria-pressed', 'true');
        ozetiDoldur($seciliForm);
        $cubuk.prop('hidden', false);
        $('#onayGonder').prop('disabled', false).trigger('focus');
    });

    function ozetiDoldur($f) {
        // Hizmet seçeneğinin metni "Ad (20 dk, ₺350,00)" biçimindedir; parantez içi süre ve ücrettir.
        const hizmetMetni = $('#hizmetId option:selected').text();
        const parca = hizmetMetni.match(/^(.*) \(([^,]+), (.+)\)$/);
        const tarih = $('#tarih').val().split('-');   // "2026-12-15"
        const gun = new Date(+tarih[0], +tarih[1] - 1, +tarih[2])
            .toLocaleDateString('tr-TR', { day: 'numeric', month: 'long', weekday: 'long' });

        $('#ozetHayvan').text($('#hayvanId option:selected').text());
        $('#ozetHizmet').text(parca ? parca[1] + ' (' + parca[2] + ')' : hizmetMetni);
        $('#ozetHekim').text($f.data('hekim'));
        $('#ozetZaman').text(gun + ', ' + $f.data('saat'));
        $('#ozetUcret').text(parca ? parca[3] : '-');
    }

    function secimiTemizle() {
        $seciliForm = null;
        $sonuc.find('.vk-saat-btn').removeClass('secili').attr('aria-pressed', 'false');
        $cubuk.prop('hidden', true);
    }

    $('#onayVazgec').on('click', secimiTemizle);

    // Saatler listelendikten sonra seçim değişirse özet ile gönderilecek form farklılaşmasın:
    // hayvan değişince formlardaki EvcilHayvanId güncellenir (boş saatler hayvana bağlı değil);
    // hizmet ya da tarih değişince eski saatler geçersizdir, liste temizlenir.
    $('#hayvanId').on('change', function () {
        secimiTemizle();
        $sonuc.find('input[name="EvcilHayvanId"]').val($(this).val());
    });
    $('#hizmetId, #tarih').on('change', function () {
        secimiTemizle();
        if ($sonuc.children().length > 0)
            $sonuc.empty().append($('<p class="text-muted">').text('Seçim değişti; boş saatleri görmek için "Saatleri göster"e basın.'));
    });

    $('#onayGonder').on('click', function () {
        if ($seciliForm === null) return;
        $(this).prop('disabled', true);   // çift tıklamada iki randevu gitmesin
        // form.submit() 'submit' olayını tetiklemez; yukarıdaki dinleyici tekrar çalışmaz, form doğrudan gider.
        $seciliForm[0].submit();
    });
});
