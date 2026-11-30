using DijitalAjanda.Web.Models.ViewModels.Bugun;

namespace DijitalAjanda.Web.Services;

public record StickerEklemeSonucu(StickerOge? Sticker, string? Hata);

// Bugün sayfasındaki stickerlar (Stickerlar tablosu + wwwroot/uploads/stickerlar). Gün, hafta ve ay görünümlerinin
// her birinin kendi stickerları vardır; tarih, StickerAyarlari.SayfaTarihi ile sayfanın tarihine çevrilir.
// Her işlem yalnızca kullanıcının kendi stickerlarına uygulanır.
public interface IStickerServisi
{
    Task<List<StickerOge>> ListeleAsync(string kullaniciId, Gorunum gorunum, DateOnly tarih);

    // Görsel doğrulanıp kaydedilemezse ya da sayfanın sınırı dolduysa Hata dolu döner
    Task<StickerEklemeSonucu> EkleAsync(string kullaniciId, Gorunum gorunum, DateOnly tarih, IFormFile gorsel, double x, double y);

    Task<bool> TasiAsync(string kullaniciId, int id, double x, double y);

    // Kaydı ve görsel dosyasını siler
    Task<bool> SilAsync(string kullaniciId, int id);
}
