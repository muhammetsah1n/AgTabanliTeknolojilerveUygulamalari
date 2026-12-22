<div align="center">

# Dijital Akademik Ajanda ve Çalışma Alanı

Notlarını, yapılacaklarını, etkinliklerini ve alışkanlıklarını tek bir yerden yönetebileceğin,
bullet journal yöntemiyle tasarlanmış ağ tabanlı bir ajanda uygulaması.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16+-4169E1?style=flat-square&logo=postgresql&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=flat-square&logo=bootstrap&logoColor=white)

<sub>Ankara Üniversitesi · BLM4581 Ağ Tabanlı Teknolojiler ve Uygulamaları · 2026–2027 Güz</sub>

📖 [Kullanım Kılavuzu](ProjeDokümanları/KullanimKilavuzu.md)

</div>

---

## Ekip — Dreamfire

| Ad Soyad | GitHub | Liderlik |
|---|---|---|
| Yağmur Kalyoncu |  [@Yagmurkalyoncu](https://github.com/Yagmurkalyoncu) | Hafta 1–3 |
| Muhammet Şahin  | [@muhammetsah1n](https://github.com/muhammetsah1n) | Hafta 4–6 |
| Şahnur Çöğür    | [@sahnurcgr](https://github.com/sahnurcgr) | Hafta 7–9 |

## Teknolojiler

- **ASP.NET Core MVC** (.NET 10)
- **PostgreSQL** + **Entity Framework Core** (Npgsql, Code-First, migration)
- **ASP.NET Core Identity** — giriş, e-posta doğrulamalı kayıt, şifre sıfırlama ve değiştirme, `Admin` / `Kullanici` rolleri
- **Gmail SMTP** (`System.Net.Mail`) — kayıt doğrulama ve şifre sıfırlama kodları
- **ASP.NET Core Web API** + **Swagger** (Swashbuckle) — yapılacaklar için REST API
- **Nager.Date** harici API'si — resmi tatiller (`HttpClient` + `IMemoryCache`)
- **ASP.NET Core Rate Limiting** — Bize ulaşın formunda, kod gönderme ve kod denemelerinde IP başına hız sınırı
- **ASP.NET Core SignalR** — cihazlar arası anlık güncelleme ve bildirimler (`@microsoft/signalr` istemcisi `wwwroot/lib` altında); `BackgroundService` ile hatırlatıcılar
- **Bootstrap 5.3**, Bootstrap Icons, Inter ve Caveat yazı tipleri (`wwwroot/lib` altında, internet gerektirmez)

## Kurulum

### Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [PostgreSQL 16+](https://www.postgresql.org/download/)
- Visual Studio 2026 veya VS Code + C# Dev Kit
- EF Core aracı: `dotnet tool install --global dotnet-ef`

### 1. Depoyu klonla

```bash
git clone https://github.com/muhammetsah1n/AgTabanliTeknolojilerveUygulamalari.git
cd AgTabanliTeknolojilerveUygulamalari
```

### 2. Gizli ayarları tanımla

Bağlantı dizesi ve yönetici bilgileri depoda tutulmaz; **User Secrets** ile tanımlanır
(Visual Studio'da: projeye sağ tık → *Manage User Secrets*).

```bash
cd Kodlar/src/DijitalAjanda.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=dijital_ajanda;Username=postgres;Password=SIFRENIZ"
dotnet user-secrets set "Admin:Email" "admin@dreamfire.com"
dotnet user-secrets set "Admin:Sifre" "YONETICI_SIFRESI"
```

<details>
<summary>SMTP (Gmail) ayarları</summary>

<br>

Kayıt doğrulama ve şifre sıfırlama kodları için kullanılır. Gmail'de iki adımlı doğrulama açıkken
*Google Hesabı → Güvenlik → Uygulama şifreleri* bölümünden 16 harfli bir uygulama şifresi oluşturun.
Ayarlanmazsa e-posta gönderilmez, 6 haneli kod uygulama konsoluna yazılır (yalnızca geliştirme için).

```bash
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com"
dotnet user-secrets set "Smtp:Kullanici" "hesabiniz@gmail.com"
dotnet user-secrets set "Smtp:Sifre" "GMAIL_UYGULAMA_SIFRESI"
```

Gönderen adresi boş bırakılırsa e-postalar `Smtp:Kullanici` adresinden "Dijital Ajanda" adıyla gider.

</details>

### 3. Çalıştır

```bash
dotnet run --project Kodlar/src/DijitalAjanda.Web
```

Uygulama <http://localhost:5211> adresinde açılır. Visual Studio'da `Kodlar/DijitalAjanda.sln` açılıp **F5** ile de çalıştırılabilir.

### Veritabanı ve migration

Uygulama açılışta bekleyen migration'ları uygular, `Admin` ve `Kullanici` rollerini ve yönetici hesabını oluşturur.
Elle yapmak için:

```bash
# Veritabanını güncelle
dotnet ef database update --project Kodlar/src/DijitalAjanda.Web

# Yeni migration ekle
dotnet ef migrations add DegisiklikAdi --project Kodlar/src/DijitalAjanda.Web -o Data/Migrations
```

> `relation ... already exists` hatası alırsan eski veritabanını sil ve uygulamayı yeniden başlat:
> `dotnet ef database drop --project Kodlar/src/DijitalAjanda.Web`

### Docker ile yayına alma

`Kodlar/Dockerfile` uygulamayı Release modunda derleyip yalnızca ASP.NET Core çalışma ortamı içeren bir imaj üretir
(`docker build -t dijital-ajanda Kodlar`). Yayında ayarlar ortam değişkenleriyle verilir:

| Değişken | Açıklama |
|---|---|
| `DATABASE_URL` | `postgres://kullanici:sifre@sunucu:5432/veritabani` (Render verir) ya da `ConnectionStrings__DefaultConnection` |
| `Admin__Email`, `Admin__Sifre` | İlk açılışta oluşturulan yönetici hesabı |
| `Smtp__Host`, `Smtp__Kullanici`, `Smtp__Sifre` | Gmail SMTP (doğrulama ve şifre sıfırlama kodları) |
| `PORT` | Dinlenecek port (Render kendisi verir; varsayılan 8080) |

- Uygulama açılırken bekleyen migration'lar otomatik uygulanır.
- Oturum çerezlerini imzalayan Data Protection anahtarları veritabanında (`DataProtectionKeys`) tutulur; sunucu
  yeniden başlasa da kullanıcıların oturumu kapanmaz.
- HTTPS'i karşılayan vekil sunucunun `X-Forwarded-Proto` / `X-Forwarded-For` başlıkları okunur (güvenli çerezler ve IP başına hız sınırı).

## Yapılacaklar Web API'si

Bugün sayfasındaki yapılacaklar (gün görünümünde ekleme, işaretleme, metne tıklayıp düzenleme, silme; hafta ve ay
kutularında ekleme, düzenleme, silme) sayfa yenilenmeden bu API ile yapılır.
İstekler oturum çerezi ile yetkilendirilir; her kullanıcı yalnızca kendi maddelerini görür.

| Yöntem | Adres | Açıklama | Başarılı yanıt |
|---|---|---|---|
| GET | `/api/yapilacaklar?tarih=2026-11-09` | Günün yapılacakları (tarih verilmezse hepsi) | 200 |
| GET | `/api/yapilacaklar/{id}` | Tek yapılacak | 200 |
| POST | `/api/yapilacaklar` | `{ "baslik", "tarih" }` ile ekler | 201 |
| PUT | `/api/yapilacaklar/{id}` | `{ "baslik", "tarih", "tamamlandiMi" }` ile günceller | 200 |
| DELETE | `/api/yapilacaklar/{id}` | Siler | 204 |
| PATCH | `/api/yapilacaklar/{id}/tamamla` | `{ "tamamlandiMi": true }` ile işaretler; gövdesizse durumu tersine çevirir | 200 |

Hatalı istekler Türkçe mesajlı `400` (alan bazında `errors`), oturum yoksa `401`, kayıt yoksa `404` döner.

- **Swagger:** geliştirme ortamında <http://localhost:5211/swagger>. Önce uygulamada giriş yapın, sonra Swagger'dan deneyin.
- **Postman:** `Kodlar/tests/postman/DijitalAjanda-Yapilacaklar.postman_collection.json` koleksiyonunu içe aktarın,
  `email` / `sifre` değişkenlerine kayıtlı bir kullanıcı yazın ve Runner ile çalıştırın (oturumsuz erişim, giriş, CRUD ve doğrulama testleri).

## Alışkanlık ve Su Takibi

- **Alışkanlıklar** (`/Aliskanliklar`): bu haftanın pazartesi–pazar ızgarası. Kutuya tıklamak günü işaretler ya da
  işareti kaldırır (gelecek günler işaretlenemez). *Hafta* sütunu `yapılan/hedef` gösterir, hedefe ulaşılınca koyulaşır.
  Alışkanlık eklemek ve düzenlemek için form sayfa içinde açılır (ad, 1–7 günlük haftalık hedef, 7 renk).
- **Seri:** bugüne kadar kesintisiz işaretlenen gün sayısı. Bugün henüz işaretlenmediyse seri bozulmaz, dünden sayılır.
  Seri hücresinin üzerine gelince **en uzun seri** görünür.
- **Su takibi** (`/SuTakibi`): 1 bardak = 250 ml; günde en fazla 40 bardak. Günlük hedef 1,5 / 2 / 2,5 / 3 litre
  seçilebilir ve hesaba kaydedilir. Son 7 gün grafiğinde hedefe ulaşılan günler koyu gösterilir;
  *hedef serisi* hedefe ulaşılan ardışık günleri sayar.
- Seri hesapları `Services/SeriHesaplayici.cs` içindedir ve veritabanından bağımsız olarak test edilir.

## Kitaplık ve Stickerlar

- **Kitaplık** (`/Kitaplik`, Alışkanlıklar'ın üçüncü sekmesi): okunan kitaplar ve izlenen filmler iki rafta dizilir.
  Kitap ekle / Film ekle formunda ad, yazar / yönetmen, tür, 0–5 puan ve 7 sırt renginden biri seçilir (**Rafa koy**).
  Sırtın üzerine gelince ad, yazar ve ★ puan görünür; sırta tıklayınca düzenleme açılır, oradan **Raftan kaldır**.
- **Stickerlar** (Bugün sayfası; gün, hafta ve ay görünümleri): **sticker yapıştır** kutusuna tıklayıp görsel seçilir; sticker
  sayfanın istenen yerine sürüklenir (ya da odaklanıp ok tuşlarıyla kaydırılır), konumu kaydedilir; × ile kaldırılır.
  Her sayfanın kendi stickerları vardır: gün sayfası o güne, hafta sayfası o haftaya, ay sayfası o aya aittir; birbirini etkilemez.
- **Yükleme güvenliği:** yalnızca PNG, JPEG, GIF ve WebP; en fazla 2 MB; bir sayfaya en fazla 20 sticker. Dosya türü adından ya da
  tarayıcının bildirdiği türden değil, dosyanın ilk baytlarından anlaşılır (`Services/GorselDogrulayici.cs`); SVG kabul edilmez.
  Dosyalar rastgele adla `wwwroot/uploads/stickerlar` klasörüne kaydedilir (bu klasör depoya girmez) ve `nosniff` başlığıyla sunulur.
  Sticker silinince dosyası da silinir; yalnızca bu klasördeki, bu biçimde adlandırılmış dosyalar silinebilir.

## Resmi Tatiller (Nager.Date API)

- Takvimdeki, hafta ve ay görünümlerindeki resmi tatiller, Ramazan ve Kurban Bayramı dahil,
  [Nager.Date](https://date.nager.at) API'sinden alınır: `GET https://date.nager.at/api/v3/PublicHolidays/{yil}/TR`
  (`Services/NagerTatilServisi.cs`). Ayar: `appsettings.json` → `NagerDate` (adres, ülke, 5 sn zaman aşımı).
- Her yılın listesi bir kez istenir ve 12 saat önbellekte tutulur. Yılbaşı haftası gibi iki yıla yayılan aralıklarda iki yıl da alınır.
- Yalnızca bütün ülkede geçerli resmi tatiller gösterilir; *(Tentative Date)* eki kaldırılır; aynı güne düşen iki tatil
  `·` ile birleştirilir (ör. 19 Mayıs 2027).
- API'ye ulaşılamazsa, hata dönerse ya da 5 saniyede yanıt gelmezse sayfa yine açılır: sabit tarihli 7 tatil gösterilir
  ve API 10 dakika sonra yeniden denenir.

## Destek: SSS ve Bize Ulaşın

- **Sıkça Sorulan Sorular** (`/Sss`, alt bilgideki *Destek* bölümünden): sorular `SikcaSorulanSorular` tablosundan
  `Sira`ya göre gelir ve açılır-kapanır kartlarda gösterilir. Arama kutusu büyük/küçük harf ve Türkçe karakter farkı gözetmeden süzer.
  İlk 10 soru `SssVarsayilanSorulari` migration'ıyla eklenir (`Data/SssVarsayilanlari.cs`); Yönetim panelinden eklenir, düzenlenir ve silinir.
- **Bize Ulaşın** (`/BizeUlasin`): ad soyad, e-posta, konu (Öneri / Hata bildirimi / Diğer) ve 10–2000 karakterlik mesaj.
  Giriş yapan kullanıcının adı ve e-postası hazır gelir. Mesajlar `IletisimMesajlari` tablosuna kaydedilir.
- **Spam koruması:** aynı IP adresinden 10 dakikada en fazla 5 mesaj (fazlasında *Biraz bekle* sayfası, HTTP 429);
  botların doldurduğu görünmez bir tuzak alanı (dolu gelirse mesaj kaydedilmez); CSRF doğrulaması.
- Giriş yapmadan da her iki sayfa açılır.

## Anlık Güncelleme ve Hatırlatıcılar (SignalR)

- Giriş yapan kullanıcının her sekmesi ve cihazı `/hub/ajanda` hub'ına bağlanır (`Hubs/AjandaHub.cs`). Bağlantılar
  kullanıcıya özel gruba, yöneticiler ayrıca `yoneticiler` grubuna eklenir; bir kullanıcının bildirimi başkasına gitmez.
- **Cihazlar arası güncelleme:** Bugün, Alışkanlıklar, Su takibi, Kitaplık ve Yönetim sayfalarında başarılı bir
  değişiklikten (POST / PUT / PATCH / DELETE) sonra `[AnlikGuncelleme]` filtresi aynı kullanıcının diğer cihazlarına
  *hangi sayfa değişti* bilgisini yollar. Değişikliği yapan sekme `X-Canli-Baglanti` başlığıyla tanınır ve kendine bildirim almaz.
  Geçersiz istekler (doğrulama hatası, 4xx / 5xx) bildirilmez.
- Bildirimi alan sayfa kaydırma konumunu koruyarak kendiliğinden yenilenir. Kullanıcı o sırada bir alana yazı yazıyorsa
  yenilenmez; üstte *Başka bir cihazda değişiklik yapıldı — Yenile* şeridi çıkar. Bağlantı koparsa kendiliğinden yeniden kurulur.
- **Etkinlik hatırlatıcıları:** `HatirlaticiServisi` (arka plan servisi) 30 saniyede bir, hatırlatma zamanı gelen
  etkinlikleri bulur ve sahibinin açık bütün sayfalarına bildirim kartı gönderir (ör. *15 dakika sonra · 14:30*; tıklanınca
  o günün sayfası açılır). İzin verildiyse masaüstü bildirimi de gösterilir (üst menüdeki zil düğmesi).
  Her hatırlatıcı bir kez gönderilir (`HatirlaticiGonderildi`); etkinliğin başlangıcı değiştirilirse yeniden kurulur.
  15 dakikadan fazla geciken hatırlatıcılar gönderilmez. Saat dilimi `Hatirlatici:SaatDilimi` ayarındadır (varsayılan Europe/Istanbul).
- Bize ulaşın formundan yeni mesaj gelince açık olan yönetici sayfalarına bildirim gider ve okunmamış mesaj sayacı güncellenir.

## Hesap: E-posta Doğrulaması ve Hesabım

- **Kayıt:** Kayıt olunca e-posta adresine 6 haneli bir kod gönderilir; kod girilmeden giriş yapılamaz (`RequireConfirmedEmail`).
  Kod yanlışsa ya da süresi dolduysa uyarı verilir, **Kodu tekrar gönder** ile yenisi istenir. Doğrulanmamış hesapla
  giriş denenirse (şifre doğruysa) yeni kod gönderilip doğrulama sayfası açılır. Aynı e-postayla yeniden kayıt olunursa
  doğrulanmamış eski kayıt silinir. Bu özellikten önce açılmış hesaplar migration ile doğrulanmış sayılır.
- **Hız sınırı:** kod gönderen (kayıt, şifremi unuttum, tekrar gönder) ve kod denenen formlarda IP başına 10 dakikada 10 istek.
- **Hesabım** (`/Hesabim`, üst menüde e-posta adresine tıklayınca): ad soyad değiştirme; mevcut şifreyle şifre değiştirme
  (bu cihaz açık kalır, diğer cihazlardaki oturumlar 1 dakika içinde kapanır); şifre ve onay kutusuyla **hesabı silme**.
  Silmeden önce silinecek kayıtların sayısı gösterilir; hesapla birlikte bütün kayıtlar (cascade) ve yüklenen sticker
  görselleri silinir. Yönetici hesabı bu sayfadan silinemez.

## Yönetim Paneli

`/Yonetim` yalnızca Admin rolüne açıktır (giriş ekranındaki **Yönetici girişi** sekmesi).

- **Özet:** kullanıcı (aktif) sayısı, toplam görev, etkinlik, not ve alışkanlık sayıları, okunmamış mesaj sayısı.
- **Kullanıcılar:** e-postasını henüz doğrulamamış hesaplar "E-posta doğrulanmadı" notuyla gösterilir; ad / e-posta araması, Tümü / Aktif / Pasif / Admin süzgeci, sayfalama (20'şer). Kullanıcıyı
  pasifleştirme / aktif etme ve Admin yetkisi verme / alma. Pasifleştirilen kullanıcının açık oturumları en geç 1 dakikada
  kapanır ve yeniden giriş yapamaz; rol değişikliği de 1 dakika içinde geçerli olur. Yönetici kendi hesabını
  pasifleştiremez, kendi Admin yetkisini alamaz.
- **İletişim mesajları:** Tümü / Okunmamış / Okunmuş süzgeci, sayfalama (10'ar), okundu / okunmadı işaretleme, silme.
  Sekmedeki rozet okunmamış mesaj sayısını gösterir.
- **SSS:** soruları listeleme, ekleme, düzenleme (soru 5–250, cevap 5–2000 karakter, sıra 1–999) ve silme.
  Değişiklikler herkese açık SSS sayfasına hemen yansır.
- Silme, pasifleştirme ve yetki işlemleri onay sorar; bütün formlarda CSRF doğrulaması vardır.

### Birim testleri

```bash
dotnet test Kodlar/DijitalAjanda.sln
```

`Kodlar/tests/DijitalAjanda.Tests` (xUnit, 206 test). Veritabanı kullanan servisler bellekte çalışan SQLite ile
test edilir (PostgreSQL gerekmez): yapılacak ekleme / listeleme / güncelleme / silme, su bardağı ve günlük sınır,
kitaplık rafları, alışkanlık işaretleme ve seri; her serviste **başka kullanıcının kaydına erişilemediği** ve
hesap silinince kayıtların da silindiği doğrulanır. Diğer testler: e-posta doğrulama kodu ve Hesabım formlarının kuralları, Render'ın `postgres://` adresinin bağlantı dizesine çevrilmesi, güncel seri, en uzun seri, haftalık hedef sayımı, su hedef serisi,
su takibindeki yüzde / litre hesapları; görsel yükleme güvenliği (dosya imzası, boyut sınırı, SVG'nin reddedilmesi,
rastgele dosya adı, klasör dışındaki dosyaların silinememesi); stickerın hangi gün / hafta / ay sayfasına ait olduğu;
Nager.Date yanıtının dönüştürülmesi, yıl geçişi, önbellek ve API hatasında yedek tatil listesi (sahte HTTP katmanıyla,
gerçek API'ye gidilmeden); Bize ulaşın formunun doğrulama kuralları ve bot tuzağı;
hatırlatıcı zamanı ve metni, anlık güncellemenin hangi isteklerde ve kime gönderildiği (sahte hub ile);
yönetim panelinin kuralları (kendini pasifleştirememe, arama deseni, sayfalama, SSS formu doğrulaması).

## Roller

| Rol | Erişim |
|---|---|
| Ziyaretçi | Ana sayfa, kayıt, giriş, şifremi unuttum, gizlilik |
| Kullanici | Bugün sayfası (kendi not, yapılacak ve etkinlikleri), Yapılacaklar API'si, Alışkanlıklar, Kitaplık ve diğer ajanda sayfaları, Hesabım |
| Admin | Yönetim paneli (`/Yonetim`: özet, kullanıcılar, iletişim mesajları, SSS) — giriş ekranındaki **Yönetici girişi** sekmesinden |

Yetkisiz erişimler **Erişim engellendi**, olmayan sayfalar ve hatalar **Hata** sayfasına yönlendirilir.

## Veritabanı Tabloları

| Tablo | İlişki |
|---|---|
| AspNetUsers (Kullanici) | 1–N: Notlar, Gorevler, Etkinlikler, Stickerlar, Aliskanliklar, SuKayitlari, Kitaplar |
| Notlar, Gorevler, Etkinlikler | Bugün sayfasının not (–), yapılacak (• / ×) ve etkinlik (○) maddeleri; etkinliklerde tür (7 hazır tür ya da kullanıcının kendi türü), bitiş saati ve hatırlatıcı (kaç × dakika / saat / gün / hafta; gönderildi mi) |
| Aliskanliklar | 1–N: AliskanlikKayitlari (aynı gün tek kayıt) |
| SuKayitlari | Kullanıcı başına günde tek kayıt |
| Kitaplar | Kitap ve filmler (tür, 0–5 puan, sırt rengi) |
| Stickerlar | Bugün sayfasındaki stickerlar: görünüm (gün / hafta / ay) ve sayfanın tarihi, görsel yolu, konum (X yüzde, Y piksel) |
| SikcaSorulanSorular, IletisimMesajlari | SSS sayfası ve Bize ulaşın formu; yönetim panelinden yönetilir (mesajlarda okundu bilgisi) |

## Klasör Yapısı

```text
ProjeDokümanları/            Proje kuralları, plan belgesi ve kullanım kılavuzu
Kodlar/
├── tests/
│   ├── postman/             Yapılacaklar API'sinin Postman koleksiyonu
│   └── DijitalAjanda.Tests/ xUnit birim testleri (servisler SQLite ile, seri hesapları, görsel yükleme, tatiller, hatırlatıcı, anlık güncelleme, yönetim, hesap formları)
└── src/DijitalAjanda.Web/
    ├── Controllers/         Home, Hesap, Hesabim, Bugun, Tema, Aliskanliklar, SuTakibi, Kitaplik, Stickerlar, Sss, BizeUlasin, Yonetim; Api/YapilacaklarController
    ├── Hubs/                AjandaHub (SignalR)
    ├── Data/                DbContext, roller, seed işlemi, migration'lar
    ├── Models/              Entities (tablolar), ViewModels (Hesap, Bugun, Aliskanliklar, Kitaplik, Destek ve Yonetim form/sayfa modelleri), Api (istek/yanıt modelleri, Nager.Date tatili)
    ├── Services/            Bugün, madde, yapılacak, alışkanlık, su, kitap, sticker, tatil (Nager.Date), destek ve yönetim servisleri, anlık bildirim ve hatırlatıcı (arka plan) servisleri, seri hesabı, görsel doğrulama ve deposu, e-posta, Türkçe Identity mesajları
    ├── Views/               Home, Hesap, Hesabim, Bugun (gün/hafta/ay), Aliskanliklar, SuTakibi, Kitaplik, Sss, BizeUlasin, Yonetim, Shared (layout, header, footer, hata)
    ├── wwwroot/             site.css/js (tema), bugun.css/js, aliskanliklar.css/js, kitaplik.css, stickerlar.css/js, destek.css/js, yonetim.css/js, canli.css/js (SignalR), uploads/ (yüklenen görseller) ve kütüphaneler
    └── Program.cs
```

## Haftalık İlerleme

| Hafta | Lider | Kapsam | Durum |
|:---:|---|---|:---:|
| 1 | Yağmur Kalyoncu | Proje iskeleti, ortak sayfa düzeni, açık/koyu tema, ana sayfa | ✅ |
| 2 | Yağmur Kalyoncu | Entity'ler, PostgreSQL + migration, kayıt/giriş, şifre sıfırlama, roller, hata sayfaları | ✅ |
| 3 | Yağmur Kalyoncu | Bugün sayfası (gün/hafta/ay; hafta ve ay kutularında ekleme, düzenleme, silme; saat kadranıyla etkinlik ekleme; takvim ve resmi tatiller; yaklaşan etkinlikler), tanıtım sayfası, hesaba kaydedilen tema, responsive düzen | ✅ |
| 4 | Muhammet Şahin | Yapılacaklar Web API + Swagger, Bugün sayfasının API'ye bağlanması, etkinlik türü / bitiş saati / hatırlatıcı, model doğrulama, Postman testleri | ✅ |
| 5 | Muhammet Şahin | Alışkanlık takibi (haftalık ızgara, haftalık hedef, seri ve en uzun seri), su takibi (bardak ekle / geri al, günlük hedef, son 7 gün grafiği, hedef serisi), seri hesabı birim testleri | ✅ |
| 6 | Muhammet Şahin | Kitaplık (kitap/film ekleme, düzenleme, raftan kaldırma, puan, sırt rengi, raf görünümü), Bugün sayfasına (gün, hafta, ay) sticker yükleme ve sürükleme, dosya yükleme güvenliği ve testleri | ✅ |
| 7 | Şahnur Çöğür | Nager.Date harici API (dini bayramlar dahil resmi tatiller, önbellek, yedek liste), SSS sayfası (arama), Bize ulaşın formu (hız sınırı, bot tuzağı), testleri | ✅ |
| 8 | Şahnur Çöğür | SignalR ile cihazlar arası anlık güncelleme, etkinlik hatırlatıcıları (arka plan servisi, masaüstü bildirimi), Admin paneli (özet, kullanıcı yönetimi, iletişim mesajları, SSS yönetimi), testleri | ✅ |
| 9 | Şahnur Çöğür | E-posta doğrulamalı kayıt, Hesabım (profil, şifre, hesabı silme), servis testleri (SQLite) ve Postman eklemeleri, hata düzeltmeleri, kullanım kılavuzu; Docker ile yayına alma | ⏳ |


