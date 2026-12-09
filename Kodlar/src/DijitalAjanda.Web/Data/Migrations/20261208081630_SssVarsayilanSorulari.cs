using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DijitalAjanda.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SssVarsayilanSorulari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "SikcaSorulanSorular",
                columns: new[] { "Id", "Cevap", "Sira", "Soru" },
                values: new object[,]
                {
                    { 1, "Notlarını, yapılacaklarını, etkinliklerini, alışkanlıklarını, su takibini ve okuduğun kitapları tek yerde tuttuğun, kâğıt ajanda (bullet journal) görünümlü bir web uygulamasıdır. Ankara Üniversitesi BLM4581 Ağ Tabanlı Teknolojiler ve Uygulamaları dersi için geliştirilen bir dönem projesidir.", 1, "Dijital Ajanda nedir?" },
                    { 2, "Hayır. Kayıt Ol sayfasından ad soyad, e-posta ve en az 6 karakterli bir şifreyle ücretsiz hesap açabilirsin.", 2, "Hesap açmak ücretli mi?" },
                    { 3, "Giriş sayfasındaki \"Şifremi unuttum\" bağlantısına tıkla ve hesabına bağlı e-posta adresini yaz. E-postana gelen 6 haneli kodu girip yeni şifreni belirleyebilirsin.", 3, "Şifremi unuttum, ne yapmalıyım?" },
                    { 4, "Not (–), yapılacak (•, bitince ×) ve etkinlik (○) ekleyebilirsin. Etkinliklere tür, başlangıç ve bitiş saati ve hatırlatıcı verilebilir. Aynı maddeleri gün, hafta ve ay görünümlerinde görür, hafta ve ay kutularından da düzenleyebilirsin.", 4, "Bugün sayfasına neler ekleyebilirim?" },
                    { 5, "Resmi tatiller, Ramazan ve Kurban Bayramı dahil, Nager.Date adlı açık tatil servisinden alınır ve takvimde, hafta ve ay görünümlerinde işaretlenir. Servise ulaşılamadığı anlarda yalnızca sabit tarihli tatiller gösterilir.", 5, "Resmi tatiller takvimde nereden geliyor?" },
                    { 6, "Seri, bugüne kadar kesintisiz işaretlediğin gün sayısıdır. Bugünü henüz işaretlemediysen serin bozulmaz, dünden sayılır; ama bir günü boş bırakırsan seri yeniden başlar. En uzun serini, seri hücresinin üzerine gelerek görebilirsin.", 6, "Alışkanlık serim neden sıfırlandı?" },
                    { 7, "PNG, JPEG, GIF ve WebP görselleri yükleyebilirsin. Bir görsel en fazla 2 MB olabilir ve bir sayfaya en fazla 20 sticker yapıştırılabilir. Güvenlik nedeniyle SVG dosyaları kabul edilmez.", 7, "Sticker olarak hangi görselleri yükleyebilirim?" },
                    { 8, "Evet. Giriş yaptıysan seçtiğin tema hesabına kaydedilir ve başka bir cihazdan girdiğinde de aynı tema açılır. Giriş yapmadıysan tercih yalnızca bu tarayıcıda hatırlanır.", 8, "Açık / koyu tema tercihim kaydediliyor mu?" },
                    { 9, "Notların, yapılacakların, etkinliklerin ve diğer kayıtların yalnızca sana gösterilir. Yönetici rolündeki kullanıcılar içeriklerini değil, yalnızca hesap bilgilerini görebilir.", 9, "Kayıtlarımı kimler görebilir?" },
                    { 10, "Bize Ulaşın sayfasındaki formu doldurman yeterli. Konu olarak \"Hata bildirimi\" ya da \"Öneri\" seçersen mesajın doğru yere daha hızlı ulaşır.", 10, "Bir hata buldum ya da bir önerim var, nasıl iletebilirim?" }
                });

            // Id'ler elle verildiği için kimlik sayacı ilerlemez; sonraki eklemeler (Yönetim paneli) 11'den başlasın
            migrationBuilder.Sql(
                "SELECT setval(pg_get_serial_sequence('\"SikcaSorulanSorular\"', 'Id'), " +
                "(SELECT COALESCE(MAX(\"Id\"), 1) FROM \"SikcaSorulanSorular\"));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "SikcaSorulanSorular",
                keyColumn: "Id",
                keyValue: 10);
        }
    }
}
