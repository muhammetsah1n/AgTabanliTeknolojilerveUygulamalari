namespace DijitalAjanda.Web.Services;

// Program.cs'te tanımlanan hız sınırı (rate limiting) kurallarının adları
public static class HizSinirlari
{
    // Bize ulaşın formu: IP başına 10 dakikada 5 mesaj
    public const string Iletisim = "iletisim";
}
