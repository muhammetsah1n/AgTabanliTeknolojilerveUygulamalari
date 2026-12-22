using Npgsql;

namespace DijitalAjanda.Web.Services;

// Veritabanı bağlantı dizesini yapılandırmadan bulur. Yerelde user-secrets'taki
// ConnectionStrings:DefaultConnection kullanılır; Render gibi barındırma servisleri ise bağlantıyı
// DATABASE_URL ortam değişkeninde "postgres://kullanici:sifre@sunucu:5432/veritabani" biçiminde verir.
public static class BaglantiDizesi
{
    public static string? Bul(IConfiguration yapilandirma)
    {
        var dizi = yapilandirma.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(dizi))
        {
            dizi = yapilandirma["DATABASE_URL"];
        }
        return string.IsNullOrWhiteSpace(dizi) ? null : Coz(dizi);
    }

    // "postgres://" / "postgresql://" adresini Npgsql biçimine çevirir; zaten "Host=..." biçimindeyse olduğu gibi döner
    public static string Coz(string dizi)
    {
        dizi = dizi.Trim();
        if (!dizi.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !dizi.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return dizi;
        }

        var adres = new Uri(dizi);
        var kullanici = adres.UserInfo.Split(':', 2);
        var sorgu = System.Web.HttpUtility.ParseQueryString(adres.Query);

        var kurucu = new NpgsqlConnectionStringBuilder
        {
            Host = adres.Host,
            Port = adres.IsDefaultPort || adres.Port <= 0 ? 5432 : adres.Port,
            Database = Uri.UnescapeDataString(adres.AbsolutePath.TrimStart('/')),
            Username = Uri.UnescapeDataString(kullanici[0]),
            Password = kullanici.Length > 1 ? Uri.UnescapeDataString(kullanici[1]) : null,
            // Sunucu destekliyorsa şifreli bağlantı kurulur (Render'ın dış adresi SSL ister, iç adresi istemez)
            SslMode = SslMode.Prefer
        };
        if (sorgu["sslmode"] is { } ssl && Enum.TryParse<SslMode>(ssl, ignoreCase: true, out var sslModu))
        {
            kurucu.SslMode = sslModu;
        }
        return kurucu.ConnectionString;
    }
}
