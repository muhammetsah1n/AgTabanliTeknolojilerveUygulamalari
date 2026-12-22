namespace DijitalAjanda.Web.Services;

// Program.cs'te tanımlanan hız sınırı (rate limiting) kurallarının adları
public static class HizSinirlari
{
    // Bize ulaşın formu: IP başına 10 dakikada 5 mesaj
    public const string Iletisim = "iletisim";

    // E-postaya kod gönderen istekler (kayıt, kodu tekrar gönder, şifremi unuttum): IP başına 10 dakikada 10 istek
    public const string KodGonderme = "kod-gonderme";

    // 6 haneli kodun denendiği formlar (e-posta doğrulama, şifre sıfırlama): IP başına 10 dakikada 10 deneme
    public const string KodDenemesi = "kod-denemesi";
}
