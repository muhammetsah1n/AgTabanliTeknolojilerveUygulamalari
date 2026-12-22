// Anlık güncelleme (SignalR, sunucu: Hubs/AjandaHub.cs). Giriş yapmış kullanıcının bütün sayfalarında çalışır.
//  - AjandaDegisti: aynı hesapla başka bir cihaz/sekmede değişiklik yapıldı. Açık sayfa o alana aitse
//    (<meta name="canli-alan">) sayfa kaydırma konumu korunarak yenilenir; kullanıcı o sırada bir şey
//    yazıyorsa yenilenmez, üstte "Yenile" şeridi gösterilir.
//  - Hatirlatici: etkinlik hatırlatıcısı; sayfada bildirim kartı ve izin verildiyse masaüstü bildirimi.
//  - YeniMesaj: (yöneticiler) Bize ulaşın formundan yeni mesaj geldi; okunmamış rozetleri güncellenir.
(function () {
    "use strict";
    if (!window.signalR) return;

    const sayfaAlani = (document.querySelector('meta[name="canli-alan"]') || {}).content || null;
    const KAYDIRMA_ANAHTARI = "canli-kaydirma";
    let ayriliyor = false;

    const baglanti = new signalR.HubConnectionBuilder()
        .withUrl("/hub/ajanda")
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .configureLogging(signalR.LogLevel.Warning)
        .build();

    // ---------- Değişikliği yapan sekme kendine bildirim almasın ----------
    // Bu sayfadan sunucuya giden fetch istekleri bağlantı numarasını başlıkta taşır; sunucu bildirimi
    // bu bağlantı dışındaki cihaz ve sekmelere gönderir (Services/AnlikGuncellemeAttribute.cs)
    const asilFetch = window.fetch.bind(window);
    function ayniSite(adres) {
        try { return new URL(adres, location.href).origin === location.origin; } catch (e) { return false; }
    }
    window.fetch = function (girdi, secenekler) {
        const adres = typeof girdi === "string" ? girdi : (girdi && girdi.url) || String(girdi);
        if (baglanti.connectionId && ayniSite(adres)) {
            secenekler = Object.assign({}, secenekler);
            const basliklar = new Headers(secenekler.headers || (girdi instanceof Request ? girdi.headers : undefined));
            basliklar.set("X-Canli-Baglanti", baglanti.connectionId);
            secenekler.headers = basliklar;
        }
        return asilFetch(girdi, secenekler);
    };

    // Form gönderilip sayfa değişirken gelen bildirim yok sayılır (yeni sayfa zaten güncel olacak)
    window.addEventListener("beforeunload", function () { ayriliyor = true; });
    window.addEventListener("pageshow", function () { ayriliyor = false; });

    // ---------- Sayfayı yenileme ----------

    // Kullanıcı o an bir şey yazıyor, bir seçim penceresi açık ya da bir şeyi sürüklüyor mu?
    function duzenleniyor() {
        const odak = document.activeElement;
        if (odak && odak !== document.body) {
            if (odak.isContentEditable || odak.matches("textarea, select, input:not([type=checkbox]):not([type=radio]):not([type=button]):not([type=submit]):not([type=hidden])")) {
                return true;
            }
        }
        if (document.querySelector('.duzenleniyor, .tasiniyor, [aria-expanded="true"], .al-satir-ici-form:not([hidden]), .modal.show, dialog[open]')) {
            return true;
        }
        // Yazılıp henüz kaydedilmemiş metin varsa
        return Array.from(document.querySelectorAll("main textarea, main input[type=text], main input:not([type])"))
            .some(function (alan) { return alan.value !== alan.defaultValue; });
    }

    function yenile() {
        try { sessionStorage.setItem(KAYDIRMA_ANAHTARI, JSON.stringify({ adres: location.href, y: window.scrollY })); } catch (e) { }
        location.reload();
    }

    // Yenilemeden sonra kullanıcı sayfada kaldığı yere döner
    try {
        const kayit = JSON.parse(sessionStorage.getItem(KAYDIRMA_ANAHTARI) || "null");
        sessionStorage.removeItem(KAYDIRMA_ANAHTARI);
        if (kayit && kayit.adres === location.href) {
            window.addEventListener("load", function () { window.scrollTo(0, kayit.y); });
        }
    } catch (e) { }

    let serit = null;
    function seritGoster(metin) {
        if (!serit) {
            serit = document.createElement("div");
            serit.className = "canli-serit";
            serit.setAttribute("role", "status");
            serit.innerHTML = '<i class="bi bi-arrow-repeat" aria-hidden="true"></i><span></span>' +
                '<button type="button" class="btn btn-ana btn-sm">Yenile</button>' +
                '<button type="button" class="btn-kapat" aria-label="Kapat"><i class="bi bi-x-lg"></i></button>';
            serit.querySelector(".btn-ana").addEventListener("click", yenile);
            serit.querySelector(".btn-kapat").addEventListener("click", function () { serit.hidden = true; });
            document.body.appendChild(serit);
        }
        serit.querySelector("span").textContent = metin;
        serit.hidden = false;
    }

    baglanti.on("AjandaDegisti", function (degisiklik) {
        if (ayriliyor || !sayfaAlani || degisiklik.alan !== sayfaAlani) return;
        if (duzenleniyor()) {
            seritGoster("Başka bir cihazda değişiklik yapıldı.");
        } else {
            yenile();
        }
    });

    // ---------- Bildirim kartları ----------

    let kutu = null;
    function kartGoster(ikon, baslik, metin, adres) {
        if (!kutu) {
            kutu = document.createElement("div");
            kutu.className = "canli-bildirimler";
            kutu.setAttribute("aria-live", "polite");
            document.body.appendChild(kutu);
        }
        const kart = document.createElement(adres ? "a" : "div");
        kart.className = "canli-kart";
        if (adres) kart.href = adres;
        kart.innerHTML = '<span class="canli-kart-ikon"><i class="bi" aria-hidden="true"></i></span>' +
            '<span class="canli-kart-metin"><strong></strong><small></small></span>' +
            '<button type="button" class="btn-kapat" aria-label="Kapat"><i class="bi bi-x-lg"></i></button>';
        kart.querySelector(".bi").classList.add(ikon);
        kart.querySelector("strong").textContent = baslik;
        kart.querySelector("small").textContent = metin;

        const kaldir = function () { kart.classList.add("kapaniyor"); setTimeout(function () { kart.remove(); }, 200); };
        kart.querySelector(".btn-kapat").addEventListener("click", function (e) { e.preventDefault(); kaldir(); });
        kutu.appendChild(kart);
        setTimeout(kaldir, 15000);
    }

    // ---------- Hatırlatıcıları açma / kapama (üst menüdeki zil) ----------
    // Tarayıcı, verilmiş bildirim iznini sitenin geri almasına izin vermez; bu yüzden kullanıcının tercihi
    // bu tarayıcıda ayrıca saklanır. Kapalıyken hatırlatıcı kartı ve masaüstü bildirimi gösterilmez.
    const TERCIH_ANAHTARI = "hatirlaticiBildirimleri";
    function hatirlaticilarAcik() {
        try { return localStorage.getItem(TERCIH_ANAHTARI) !== "kapali"; } catch (e) { return true; }
    }
    function hatirlaticiTercihi(acik) {
        try { localStorage.setItem(TERCIH_ANAHTARI, acik ? "acik" : "kapali"); } catch (e) { }
    }

    function masaustuBildirimi(baslik, metin, adres) {
        if (!("Notification" in window) || Notification.permission !== "granted") return;
        // Sayfa önde ve görünürse sayfadaki kart yeter
        if (document.visibilityState === "visible" && document.hasFocus()) return;
        try {
            const bildirim = new Notification(baslik, { body: metin, tag: "dijital-ajanda-" + baslik });
            bildirim.onclick = function () { window.focus(); if (adres) location.href = adres; bildirim.close(); };
        } catch (e) { }
    }

    baglanti.on("Hatirlatici", function (b) {
        if (!hatirlaticilarAcik()) return;
        kartGoster("bi-alarm", b.baslik, b.zaman, b.adres);
        masaustuBildirimi("⏰ " + b.baslik, b.zaman, b.adres);
    });

    baglanti.on("YeniMesaj", function (m) {
        document.querySelectorAll("[data-okunmamis-sayac]").forEach(function (sayac) {
            sayac.textContent = m.okunmamis;
            if (!sayac.hasAttribute("data-sifirda-gorun")) sayac.hidden = m.okunmamis === 0;
        });
        const uyari = document.querySelector("[data-yeni-mesaj-uyarisi]");
        if (uyari) uyari.hidden = false;
        kartGoster("bi-envelope", "Yeni mesaj: " + m.adSoyad, m.konu, "/Yonetim/Mesajlar?filtre=Okunmamis");
    });

    // ---------- Zil: hatırlatıcıları aç / kapat, masaüstü bildirim izni ----------

    const zil = document.getElementById("bildirimIzni");
    function zilGuncelle() {
        if (!zil) return;
        const acik = hatirlaticilarAcik();
        const izin = Notification.permission;
        let ikon, metin;
        if (!acik) {
            ikon = "bi-bell-slash";
            metin = "Hatırlatıcı bildirimleri kapalı · açmak için tıkla";
        } else if (izin === "granted") {
            ikon = "bi-bell-fill";
            metin = "Hatırlatıcı bildirimleri açık · kapatmak için tıkla";
        } else if (izin === "denied") {
            ikon = "bi-bell";
            metin = "Hatırlatıcılar sayfada gösteriliyor; masaüstü bildirimleri tarayıcıda engelli · kapatmak için tıkla";
        } else {
            ikon = "bi-bell";
            metin = "Masaüstü hatırlatıcı bildirimlerini aç";
        }
        zil.querySelector("i").className = "bi " + ikon;
        zil.title = metin;
        zil.setAttribute("aria-label", metin);
        zil.setAttribute("aria-pressed", acik ? "true" : "false");
    }
    if (zil && "Notification" in window) {
        zil.hidden = false;
        zilGuncelle();
        zil.addEventListener("click", function () {
            if (!hatirlaticilarAcik()) {
                hatirlaticiTercihi(true);
                if (Notification.permission === "default") {
                    Notification.requestPermission().then(zilGuncelle);
                }
                zilGuncelle();
                kartGoster("bi-bell-fill", "Hatırlatıcılar açıldı", "Etkinlik zamanı gelince haber vereceğim.");
            } else if (Notification.permission === "default") {
                // İlk tıklama: masaüstü bildirim izni istenir
                Notification.requestPermission().then(zilGuncelle);
            } else {
                hatirlaticiTercihi(false);
                zilGuncelle();
                kartGoster("bi-bell-slash", "Hatırlatıcılar kapatıldı", "Bu tarayıcıda hatırlatıcı bildirimi gösterilmeyecek. Açmak için zile tekrar tıkla.");
            }
        });
        // Başka bir sekmede değiştirilirse zil de güncellenir
        window.addEventListener("storage", function (e) { if (e.key === TERCIH_ANAHTARI) zilGuncelle(); });
    }

    // ---------- Bağlantı ----------

    // Bağlantı koptuysa o arada kaçan değişiklikler için yenileme önerilir
    baglanti.onreconnected(function () {
        if (sayfaAlani) seritGoster("Bağlantı yeniden kuruldu; son değişiklikleri görmek için sayfayı yenileyebilirsin.");
    });

    async function baslat() {
        try {
            await baglanti.start();
        } catch (e) {
            // Sunucuya ulaşılamadı (ör. uygulama yeniden başlıyor); biraz sonra yeniden denenir
            setTimeout(baslat, 10000);
        }
    }
    baglanti.onclose(function () { if (!ayriliyor) setTimeout(baslat, 10000); });
    baslat();
})();
