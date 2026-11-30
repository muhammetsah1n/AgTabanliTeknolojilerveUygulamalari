using DijitalAjanda.Web.Models.Entities;

namespace DijitalAjanda.Web.Models.ViewModels.Bugun;

// Bugün sayfasına yapıştırılmış bir sticker. Konum, Bugün sayfasının sol üst köşesine göre:
// X genişliğin yüzdesi (ekran daralınca sticker da orantılı kayar), Y piksel.
public class StickerOge
{
    public int Id { get; set; }
    public string Src { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
}

public static class StickerAyarlari
{
    // Bir sayfaya (gün, hafta ya da ay) en fazla yapıştırılabilecek sticker sayısı
    public const int SayfaBasinaEnFazla = 20;

    public const double EnBuyukY = 5000;

    // Konum sınırları: X 0–100 (yüzde), Y 0–5000 piksel
    public static double XSinirla(double x) => Math.Clamp(double.IsFinite(x) ? x : 0, 0, 100);
    public static double YSinirla(double y) => Math.Clamp(double.IsFinite(y) ? y : 0, 0, EnBuyukY);

    // Her görünümün kendi stickerları vardır. Sayfa, görünüm ve şu tarihle bulunur:
    // gün → o gün, hafta → haftanın pazartesisi, ay → ayın 1'i. Böylece haftanın hangi gününden açılırsa açılsın
    // hafta sayfası aynı stickerları gösterir.
    public static DateOnly SayfaTarihi(Gorunum gorunum, DateOnly tarih) => gorunum switch
    {
        Gorunum.Hafta => TurkceTarih.HaftaBasi(tarih),
        Gorunum.Ay => new DateOnly(tarih.Year, tarih.Month, 1),
        _ => tarih
    };

    public static StickerGorunumu Veritabani(Gorunum gorunum) => gorunum switch
    {
        Gorunum.Hafta => StickerGorunumu.Hafta,
        Gorunum.Ay => StickerGorunumu.Ay,
        _ => StickerGorunumu.Gun
    };
}
