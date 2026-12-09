using DijitalAjanda.Web.Models.Entities;

namespace DijitalAjanda.Web.Data;

// SSS sayfasının ilk soruları; migration ile bir kez eklenir (HasData).
// 8. haftada Yönetim panelinden eklenip düzenlenebilecek.
public static class SssVarsayilanlari
{
    public static readonly SikcaSorulanSoru[] Sorular =
    {
        new()
        {
            Id = 1, Sira = 1,
            Soru = "Dijital Ajanda nedir?",
            Cevap = "Notlarını, yapılacaklarını, etkinliklerini, alışkanlıklarını, su takibini ve okuduğun kitapları tek yerde " +
                    "tuttuğun, kâğıt ajanda (bullet journal) görünümlü bir web uygulamasıdır. Ankara Üniversitesi BLM4581 " +
                    "Ağ Tabanlı Teknolojiler ve Uygulamaları dersi için geliştirilen bir dönem projesidir."
        },
        new()
        {
            Id = 2, Sira = 2,
            Soru = "Hesap açmak ücretli mi?",
            Cevap = "Hayır. Kayıt Ol sayfasından ad soyad, e-posta ve en az 6 karakterli bir şifreyle ücretsiz hesap açabilirsin."
        },
        new()
        {
            Id = 3, Sira = 3,
            Soru = "Şifremi unuttum, ne yapmalıyım?",
            Cevap = "Giriş sayfasındaki \"Şifremi unuttum\" bağlantısına tıkla ve hesabına bağlı e-posta adresini yaz. " +
                    "E-postana gelen 6 haneli kodu girip yeni şifreni belirleyebilirsin."
        },
        new()
        {
            Id = 4, Sira = 4,
            Soru = "Bugün sayfasına neler ekleyebilirim?",
            Cevap = "Not (–), yapılacak (•, bitince ×) ve etkinlik (○) ekleyebilirsin. Etkinliklere tür, başlangıç ve bitiş saati " +
                    "ve hatırlatıcı verilebilir. Aynı maddeleri gün, hafta ve ay görünümlerinde görür, hafta ve ay kutularından da düzenleyebilirsin."
        },
        new()
        {
            Id = 5, Sira = 5,
            Soru = "Resmi tatiller takvimde nereden geliyor?",
            Cevap = "Resmi tatiller, Ramazan ve Kurban Bayramı dahil, Nager.Date adlı açık tatil servisinden alınır ve takvimde, " +
                    "hafta ve ay görünümlerinde işaretlenir. Servise ulaşılamadığı anlarda yalnızca sabit tarihli tatiller gösterilir."
        },
        new()
        {
            Id = 6, Sira = 6,
            Soru = "Alışkanlık serim neden sıfırlandı?",
            Cevap = "Seri, bugüne kadar kesintisiz işaretlediğin gün sayısıdır. Bugünü henüz işaretlemediysen serin bozulmaz, " +
                    "dünden sayılır; ama bir günü boş bırakırsan seri yeniden başlar. En uzun serini, seri hücresinin üzerine gelerek görebilirsin."
        },
        new()
        {
            Id = 7, Sira = 7,
            Soru = "Sticker olarak hangi görselleri yükleyebilirim?",
            Cevap = "PNG, JPEG, GIF ve WebP görselleri yükleyebilirsin. Bir görsel en fazla 2 MB olabilir ve bir sayfaya en fazla " +
                    "20 sticker yapıştırılabilir. Güvenlik nedeniyle SVG dosyaları kabul edilmez."
        },
        new()
        {
            Id = 8, Sira = 8,
            Soru = "Açık / koyu tema tercihim kaydediliyor mu?",
            Cevap = "Evet. Giriş yaptıysan seçtiğin tema hesabına kaydedilir ve başka bir cihazdan girdiğinde de aynı tema açılır. " +
                    "Giriş yapmadıysan tercih yalnızca bu tarayıcıda hatırlanır."
        },
        new()
        {
            Id = 9, Sira = 9,
            Soru = "Kayıtlarımı kimler görebilir?",
            Cevap = "Notların, yapılacakların, etkinliklerin ve diğer kayıtların yalnızca sana gösterilir. Yönetici rolündeki " +
                    "kullanıcılar içeriklerini değil, yalnızca hesap bilgilerini görebilir."
        },
        new()
        {
            Id = 10, Sira = 10,
            Soru = "Bir hata buldum ya da bir önerim var, nasıl iletebilirim?",
            Cevap = "Bize Ulaşın sayfasındaki formu doldurman yeterli. Konu olarak \"Hata bildirimi\" ya da \"Öneri\" seçersen " +
                    "mesajın doğru yere daha hızlı ulaşır."
        }
    };
}
