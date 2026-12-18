using System.Globalization;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Destek;

namespace DijitalAjanda.Web.Models.ViewModels.Yonetim;

// Yönetici paneli sayfalarının görünüm modelleri

public class KullanicilarSayfasi
{
    public required SayfaliListe<KullaniciSatiri> Liste { get; init; }
    public string? Arama { get; init; }
    public KullaniciDurumFiltresi Durum { get; init; }

    // Giriş yapmış yöneticinin kendi satırında "Pasifleştir" ve "Admin'liği al" düğmeleri gösterilmez
    public required string KendiId { get; init; }
}

public class MesajlarSayfasi
{
    public required SayfaliListe<IletisimMesaji> Liste { get; init; }
    public MesajFiltresi Filtre { get; init; }
}

public class SoruSayfasi
{
    // Boşsa yeni soru, doluysa düzenlenen sorunun numarası
    public int? Id { get; init; }
    public required SoruFormu Form { get; init; }
}

// Liste altındaki sayfa bağlantıları; Degerler arama ve filtre gibi korunacak adres parametreleridir
public record SayfaBaglantilari(int Sayfa, int SayfaSayisi, string Action, Dictionary<string, string?> Degerler);

public static class YonetimGorunumu
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    // Veritabanındaki UTC zamanı sunucunun yerel saatine çevirir: "26.10.2026 16:50"
    public static string TarihSaat(DateTime utc) => utc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", Turkce);

    public static string Tarih(DateTime utc) => utc.ToLocalTime().ToString("dd.MM.yyyy", Turkce);

    public static string KonuAdi(MesajKonusu konu) =>
        IletisimFormu.Konular.FirstOrDefault(k => k.Konu == konu).Ad ?? "Diğer";
}
