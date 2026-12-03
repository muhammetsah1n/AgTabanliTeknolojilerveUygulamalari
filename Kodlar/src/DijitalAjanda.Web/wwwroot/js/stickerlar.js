// Bugün sayfasındaki stickerlar (gün, hafta ve ay görünümlerinin her birinin kendi stickerları var): görsel seçilince yükler, sürükleyip bırakınca (ya da ok tuşlarıyla) yeni konumu kaydeder,
// × ile kaldırır. Konum sunucuya tam sayı gider: x = sayfa genişliğinin yüzdesi × 100, y = piksel.
document.addEventListener("DOMContentLoaded", function () {
    const yukleForm = document.querySelector("[data-sticker-yukle]");
    const sayfa = document.querySelector(".bugun-sayfa");
    if (!yukleForm || !sayfa) return;

    const ENFAZLA_BOYUT = 2 * 1024 * 1024;
    const TURLER = ["image/png", "image/jpeg", "image/gif", "image/webp"];
    const tasiAdresi = yukleForm.dataset.tasi;
    const silAdresi = yukleForm.dataset.sil;
    const anahtar = yukleForm.querySelector('input[name="__RequestVerificationToken"]').value;
    const tarih = yukleForm.querySelector('input[name="tarih"]').value;
    const gorunum = yukleForm.querySelector('input[name="gorunum"]').value;
    const dosyaAlani = yukleForm.querySelector('input[type="file"]');
    const yukleKutusu = yukleForm.querySelector(".sticker-yukle");

    // ---------- Ortak ----------

    const uyari = document.getElementById("bugunUyari");
    let uyariZamani;
    function bildir(mesaj) {
        if (!uyari) { alert(mesaj); return; }
        uyari.textContent = mesaj;
        uyari.hidden = false;
        clearTimeout(uyariZamani);
        uyariZamani = setTimeout(function () { uyari.hidden = true; }, 6000);
    }

    async function gonder(adres, govde) {
        govde.set("__RequestVerificationToken", anahtar);
        const yanit = await fetch(adres, { method: "POST", headers: { "X-Requested-With": "XMLHttpRequest" }, body: govde });
        if (yanit.status === 413) throw new Error("Görsel en fazla 2 MB olabilir.");
        if (yanit.redirected || yanit.status === 401) throw new Error("Oturumun sona ermiş, lütfen yeniden giriş yap.");
        if (!yanit.ok) {
            let mesaj = "Kaydedilemedi, lütfen tekrar deneyin.";
            try { mesaj = (await yanit.json()).hata || mesaj; } catch (e) { }
            throw new Error(mesaj);
        }
        try { return await yanit.json(); } catch (e) { return {}; }
    }

    // Stickerı sayfanın içinde tutarak piksel konumuna yerleştirir
    function konumla(el, x, y) {
        const genislik = sayfa.clientWidth;
        x = Math.min(Math.max(0, x), Math.max(0, genislik - el.offsetWidth));
        y = Math.min(Math.max(0, y), 5000);
        el.style.left = (x / genislik * 100).toFixed(2) + "%";
        el.style.top = Math.round(y) + "px";
    }

    function kaydet(el) {
        const govde = new URLSearchParams();
        govde.set("id", el.dataset.sticker);
        govde.set("x", Math.round(el.offsetLeft / sayfa.clientWidth * 10000));
        govde.set("y", Math.round(el.offsetTop));
        gonder(tasiAdresi, govde).catch(function (hata) { bildir(hata.message); });
    }

    function oneGetir(el) {
        sayfa.querySelectorAll(".sticker.ustte").forEach(function (s) { s.classList.remove("ustte"); });
        el.classList.add("ustte");
    }

    // ---------- Yükleme ----------

    function stickerOlustur(veri) {
        const el = document.createElement("div");
        el.className = "sticker " + (sayfa.querySelectorAll(".sticker").length % 2 === 0 ? "sag" : "sol");
        el.dataset.sticker = veri.id;
        el.tabIndex = 0;
        el.title = "Sürükleyip istediğin yere taşı";
        el.setAttribute("aria-label", "Sticker. Sürükleyerek ya da ok tuşlarıyla taşıyabilirsin.");
        el.style.left = (veri.x / 100) + "%";
        el.style.top = veri.y + "px";

        const resim = document.createElement("img");
        resim.src = veri.src;
        resim.alt = "";
        resim.draggable = false;

        const form = document.createElement("form");
        form.method = "post";
        form.action = silAdresi + "/" + encodeURIComponent(veri.id);
        form.className = "sticker-sil-form";
        form.innerHTML = '<input type="hidden" name="tarih"><input type="hidden" name="gorunum">' +
            '<button type="submit" class="sticker-sil" aria-label="Stickerı kaldır"><i class="bi bi-x-lg"></i></button>';
        form.querySelector('[name="tarih"]').value = tarih;
        form.querySelector('[name="gorunum"]').value = gorunum;

        el.append(resim, form);
        sayfa.appendChild(el);
        oneGetir(el);
        return el;
    }

    dosyaAlani.addEventListener("change", async function () {
        const dosya = dosyaAlani.files && dosyaAlani.files[0];
        if (!dosya) return;
        dosyaAlani.value = "";

        // Tarayıcıda ön kontrol; asıl kontrol sunucuda dosyanın içeriğine bakılarak yapılır
        if (!TURLER.includes(dosya.type)) { bildir("Yalnızca PNG, JPEG, GIF ya da WebP görseli yüklenebilir."); return; }
        if (dosya.size > ENFAZLA_BOYUT) { bildir("Görsel en fazla 2 MB olabilir."); return; }

        // Yeni sticker yükleme kutusunun sağına, öncekilerle üst üste binmeyecek şekilde konur
        const s = sayfa.getBoundingClientRect();
        const k = yukleKutusu.getBoundingClientRect();
        const sira = sayfa.querySelectorAll(".sticker").length % 4;
        let x = k.right - s.left + 20 + sira * 130;
        if (x + 120 > sayfa.clientWidth) x = Math.max(0, k.left - s.left - 140 - sira * 130);
        const y = k.top - s.top + 5;

        const govde = new FormData();
        govde.set("gorsel", dosya);
        govde.set("tarih", tarih);
        govde.set("gorunum", gorunum);
        govde.set("x", Math.round(Math.max(0, x) / sayfa.clientWidth * 10000));
        govde.set("y", Math.round(y));

        yukleKutusu.classList.add("yukleniyor");
        try {
            stickerOlustur(await gonder(yukleForm.action, govde));
        } catch (hata) {
            bildir(hata.message);
        } finally {
            yukleKutusu.classList.remove("yukleniyor");
        }
    });

    // ---------- Sürükleme ----------

    let surukleme = null;

    sayfa.addEventListener("pointerdown", function (e) {
        const el = e.target.closest(".sticker");
        if (!el || e.button !== 0 || e.target.closest(".sticker-sil-form")) return;
        e.preventDefault();
        try { el.setPointerCapture(e.pointerId); } catch (h) { }
        surukleme = { el: el, sx: e.clientX, sy: e.clientY, x: el.offsetLeft, y: el.offsetTop, oynadi: false };
        oneGetir(el);
    });

    sayfa.addEventListener("pointermove", function (e) {
        const m = surukleme;
        if (!m) return;
        const dx = e.clientX - m.sx;
        const dy = e.clientY - m.sy;
        if (!m.oynadi && Math.abs(dx) + Math.abs(dy) < 5) return;
        m.oynadi = true;
        m.el.classList.add("tasiniyor");
        konumla(m.el, m.x + dx, m.y + dy);
    });

    function birak() {
        const m = surukleme;
        surukleme = null;
        if (!m) return;
        m.el.classList.remove("tasiniyor");
        if (m.oynadi) kaydet(m.el);
    }
    sayfa.addEventListener("pointerup", birak);
    sayfa.addEventListener("pointercancel", birak);

    // Klavye: ok tuşları 10 piksel (Shift ile 1 piksel) taşır, Delete kaldırır
    const bekleyenKayit = new Map();
    sayfa.addEventListener("keydown", function (e) {
        const el = e.target.closest(".sticker");
        if (!el || e.target !== el) return;
        if (e.key === "Delete") {
            e.preventDefault();
            el.querySelector(".sticker-sil-form").requestSubmit();
            return;
        }
        const adim = e.shiftKey ? 1 : 10;
        const yon = { ArrowLeft: [-adim, 0], ArrowRight: [adim, 0], ArrowUp: [0, -adim], ArrowDown: [0, adim] }[e.key];
        if (!yon) return;
        e.preventDefault();
        oneGetir(el);
        konumla(el, el.offsetLeft + yon[0], el.offsetTop + yon[1]);
        clearTimeout(bekleyenKayit.get(el));
        bekleyenKayit.set(el, setTimeout(function () { kaydet(el); }, 500));
    });

    // ---------- Kaldırma ----------

    sayfa.addEventListener("submit", async function (e) {
        const form = e.target.closest(".sticker-sil-form");
        if (!form) return;
        e.preventDefault();
        const el = form.closest(".sticker");
        const dugme = form.querySelector("button");
        dugme.disabled = true;
        try {
            await gonder(form.action, new FormData(form));
            el.remove();
        } catch (hata) {
            bildir(hata.message);
            dugme.disabled = false;
        }
    });
});
