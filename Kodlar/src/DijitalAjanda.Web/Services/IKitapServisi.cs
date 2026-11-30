using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Kitaplik;

namespace DijitalAjanda.Web.Services;

// Kitaplık: okunan kitaplar ve izlenen filmler (Kitaplar tablosu). Her işlem yalnızca kullanıcının
// kendi kayıtlarına uygulanır; kayıt bulunamazsa ya da başkasına aitse null / false döner.
public interface IKitapServisi
{
    // Kitaplar ve filmler ayrı raflarda, eklenme sırasına göre
    Task<KitaplikViewModel> RaflariGetirAsync(string kullaniciId);

    Task<Kitap?> GetirAsync(string kullaniciId, int id);
    Task<int> EkleAsync(string kullaniciId, KitapFormu form);
    Task<bool> GuncelleAsync(string kullaniciId, int id, KitapFormu form);

    // "Raftan kaldır"
    Task<bool> SilAsync(string kullaniciId, int id);
}
