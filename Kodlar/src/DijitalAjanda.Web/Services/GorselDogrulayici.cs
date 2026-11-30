namespace DijitalAjanda.Web.Services;

public record GorselDogrulamaSonucu(bool Gecerli, string? Uzanti, string? Hata)
{
    public static GorselDogrulamaSonucu Tamam(string uzanti) => new(true, uzanti, null);
    public static GorselDogrulamaSonucu Red(string hata) => new(false, null, hata);
}

// Yüklenen görselin güvenlik kontrolü. Dosyanın türü adına ya da tarayıcının bildirdiği türe (ikisi de
// kullanıcı tarafından değiştirilebilir) değil, dosyanın ilk baytlarındaki imzaya bakılarak belirlenir.
// Veritabanına ve diske dokunmaz; birim testleriyle doğrudan denenir.
public static class GorselDogrulayici
{
    // 2 MB
    public const long EnBuyukBoyut = 2 * 1024 * 1024;

    // İmzayı tanımak için okunan bayt sayısı (WebP için 12 bayt gerekir)
    public const int ImzaUzunlugu = 12;

    public static readonly IReadOnlyList<string> IzinVerilenUzantilar = new[] { ".png", ".jpg", ".gif", ".webp" };

    public static GorselDogrulamaSonucu Dogrula(long boyut, ReadOnlySpan<byte> baslangic)
    {
        if (boyut <= 0) return GorselDogrulamaSonucu.Red("Dosya boş.");
        if (boyut > EnBuyukBoyut) return GorselDogrulamaSonucu.Red("Görsel en fazla 2 MB olabilir.");

        var uzanti = UzantiBul(baslangic);
        return uzanti is null
            ? GorselDogrulamaSonucu.Red("Yalnızca PNG, JPEG, GIF ya da WebP görseli yüklenebilir.")
            : GorselDogrulamaSonucu.Tamam(uzanti);
    }

    // İmzaya göre uzantı; tanınmayan (SVG, HTML, çalıştırılabilir dosya...) her şey için null.
    // SVG bilerek kabul edilmez: içine tarayıcıda çalışan betik yazılabilir.
    public static string? UzantiBul(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return ".png";
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            return ".jpg";
        if (b.Length >= 6 && (b[..6].SequenceEqual("GIF87a"u8) || b[..6].SequenceEqual("GIF89a"u8)))
            return ".gif";
        if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }
}
