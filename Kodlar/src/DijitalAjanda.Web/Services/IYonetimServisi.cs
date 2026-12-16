using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Yonetim;

namespace DijitalAjanda.Web.Services;

// Yönetici paneli: özet kartları, kullanıcı yönetimi, iletişim mesajları ve SSS yönetimi
public interface IYonetimServisi
{
    Task<YonetimOzeti> OzetGetirAsync();

    // ---------- Kullanıcılar ----------
    Task<SayfaliListe<KullaniciSatiri>> KullanicilariListeleAsync(string? arama, KullaniciDurumFiltresi durum, int sayfa);

    // yapanId: işlemi yapan yönetici (kendi hesabını pasifleştiremez / yetkisini alamaz)
    Task<IslemSonucu> AktiflikAyarlaAsync(string yapanId, string hedefId, bool aktif);
    Task<IslemSonucu> AdminRoluAyarlaAsync(string yapanId, string hedefId, bool admin);

    // ---------- İletişim mesajları ----------
    Task<SayfaliListe<IletisimMesaji>> MesajlariListeleAsync(MesajFiltresi filtre, int sayfa);
    Task<bool> MesajOkunduAyarlaAsync(int id, bool okundu);
    Task<bool> MesajSilAsync(int id);
    Task<int> OkunmamisMesajSayisiAsync();

    // ---------- SSS ----------
    Task<List<SikcaSorulanSoru>> SorulariListeleAsync();
    Task<SikcaSorulanSoru?> SoruGetirAsync(int id);
    Task<int> SonrakiSiraAsync();
    Task<int> SoruEkleAsync(SoruFormu form);
    Task<bool> SoruGuncelleAsync(int id, SoruFormu form);
    Task<bool> SoruSilAsync(int id);
}
