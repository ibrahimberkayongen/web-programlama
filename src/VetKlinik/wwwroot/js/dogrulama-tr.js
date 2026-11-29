// tr-TR kültüründe ondalık ayırıcı virgüldür ("150,50").
// jQuery Validate varsayılan olarak yalnızca noktayı kabul ettiği için number ve range kuralları yeniden tanımlanır.
(function ($) {
    function sayiyaCevir(deger) {
        return parseFloat(String(deger).replace(',', '.'));
    }

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(?:[.,]\d+)?$/.test(value);
    };

    $.validator.methods.range = function (value, element, param) {
        var sayi = sayiyaCevir(value);
        return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
    };
})(jQuery);
