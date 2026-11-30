using System.ComponentModel.DataAnnotations;

namespace DijitalAjanda.Web.Models.Entities;

public class Sticker
{
    public int Id { get; set; }

    [Required]
    public string KullaniciId { get; set; } = string.Empty;
    public Kullanici? Kullanici { get; set; }

    // Görünüm + Tarih, stickerın hangi sayfada olduğunu belirtir:
    // gün sayfasında o gün, hafta sayfasında haftanın pazartesisi, ay sayfasında ayın 1'i
    public StickerGorunumu Gorunum { get; set; } = StickerGorunumu.Gun;

    public DateOnly Tarih { get; set; }

    // wwwroot/uploads altındaki dosyanın yolu
    [Required, StringLength(260)]
    public string GorselYolu { get; set; } = string.Empty;

    // Sayfa üzerindeki konum: X sayfa genişliğinin yüzdesi, Y piksel
    public double KonumX { get; set; }
    public double KonumY { get; set; }
}
