namespace DijitalAjanda.Web.Services;

// Yönetici panelinin veritabanından bağımsız kuralları (birim testleri: YonetimKurallariTestleri)
public static class YonetimKurallari
{
    public const int KullaniciSayfaBoyutu = 20;
    public const int MesajSayfaBoyutu = 10;

    // Yönetici kendini dışarıda bırakamaz: kendi hesabını pasifleştiremez, kendi yetkisini alamaz.
    // Böylece paneli kullanan en az bir aktif yönetici her zaman kalır.
    public static string? AktiflikHatasi(string yapanId, string hedefId, bool aktif) =>
        !aktif && yapanId == hedefId ? "Kendi hesabını pasifleştiremezsin." : null;

    public static string? RolHatasi(string yapanId, string hedefId, bool admin) =>
        !admin && yapanId == hedefId ? "Kendi yönetici yetkini alamazsın." : null;

    // Arama metni ILIKE deseninde kullanılır; kullanıcının yazdığı % ve _ joker karakter sayılmaz
    public static string AramaDeseni(string arama)
    {
        var kacisli = arama.Trim()
            .Replace(@"\", @"\\")
            .Replace("%", @"\%")
            .Replace("_", @"\_");
        return $"%{kacisli}%";
    }

    // SSS tablosunda cevabın kısaltılmış hali ("…" ile biter)
    public static string Kisalt(string metin, int enFazla)
    {
        var tekSatir = string.Join(' ', metin.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return tekSatir.Length <= enFazla ? tekSatir : tekSatir[..enFazla].TrimEnd() + "…";
    }
}
