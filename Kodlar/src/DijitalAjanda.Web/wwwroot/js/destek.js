// Sıkça sorulan sorular araması ve Bize ulaşın formundaki karakter sayacı
(function () {
    "use strict";

    // Türkçe büyük/küçük harf ve aksan farkı gözetmeden arama (İ/ı, Ş/ş...)
    const sadelestir = function (metin) {
        return metin.toLocaleLowerCase("tr").normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/ı/g, "i");
    };

    const arama = document.querySelector("[data-sss-arama]");
    if (arama) {
        const ogeler = Array.from(document.querySelectorAll("[data-sss-oge]"));
        const sonucYok = document.querySelector("[data-sss-sonuc-yok]");
        const metinler = ogeler.map(function (oge) { return sadelestir(oge.textContent); });

        arama.addEventListener("input", function () {
            const kelimeler = sadelestir(arama.value).split(/\s+/).filter(Boolean);
            let gorunen = 0;
            ogeler.forEach(function (oge, i) {
                const uyuyor = kelimeler.every(function (k) { return metinler[i].indexOf(k) !== -1; });
                oge.hidden = !uyuyor;
                if (uyuyor) gorunen++;
            });
            sonucYok.hidden = gorunen > 0;
        });
    }

    const mesaj = document.querySelector("[data-karakter-sayaci]");
    if (mesaj) {
        const gosterge = document.querySelector("[data-karakter-gosterge]");
        const enFazla = parseInt(mesaj.getAttribute("maxlength"), 10);
        const guncelle = function () {
            gosterge.textContent = mesaj.value.length + " / " + enFazla;
            gosterge.classList.toggle("sinirda", mesaj.value.length >= enFazla * 0.9);
        };
        mesaj.addEventListener("input", guncelle);
        guncelle();
    }
})();
