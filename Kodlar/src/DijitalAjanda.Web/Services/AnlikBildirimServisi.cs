using DijitalAjanda.Web.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace DijitalAjanda.Web.Services;

// Anlık güncellemenin hangi sayfayı ilgilendirdiği. Tarayıcı açık sayfanın alanını
// <meta name="canli-alan"> etiketinden okur (_Layout.cshtml); alan eşleşirse sayfa yenilenir.
public static class CanliAlanlar
{
    public const string Bugun = "bugun";
    public const string Aliskanliklar = "aliskanliklar";
    public const string Su = "su";
    public const string Kitaplik = "kitaplik";
    public const string Yonetim = "yonetim";

    // Yalnızca liste sayfaları kendiliğinden yenilenir; form sayfaları (yeni kitap, düzenle...) yenilenmez
    private static readonly string[] YonetimListeleri = { "Index", "Kullanicilar", "Mesajlar", "Sss" };

    public static string? SayfaAlani(string? controller, string? action) => controller switch
    {
        "Bugun" when action == "Index" => Bugun,
        "Aliskanliklar" when action == "Index" => Aliskanliklar,
        "SuTakibi" when action == "Index" => Su,
        "Kitaplik" when action == "Index" => Kitaplik,
        "Yonetim" when YonetimListeleri.Contains(action) => Yonetim,
        _ => null
    };
}

public interface IAnlikBildirimServisi
{
    // Kullanıcının diğer cihaz ve sekmelerine "bu sayfa değişti" der.
    // haricBaglantiId: değişikliği yapan sekme (kendi ekranını zaten güncellediği için yenilenmez)
    Task AjandaDegistiAsync(string kullaniciId, string alan, string? haricBaglantiId = null);

    Task HatirlaticiGonderAsync(string kullaniciId, HatirlaticiBildirimi bildirim);

    // Bize ulaşın formundan yeni mesaj geldiğinde açık yönetici panellerine
    Task YeniMesajAsync(YeniMesajBildirimi bildirim);
}

public class AnlikBildirimServisi : IAnlikBildirimServisi
{
    private readonly IHubContext<AjandaHub, IAjandaIstemcisi> _hub;

    public AnlikBildirimServisi(IHubContext<AjandaHub, IAjandaIstemcisi> hub)
    {
        _hub = hub;
    }

    public Task AjandaDegistiAsync(string kullaniciId, string alan, string? haricBaglantiId = null)
    {
        var grup = AjandaHub.KullaniciGrubu(kullaniciId);
        var alicilar = string.IsNullOrEmpty(haricBaglantiId)
            ? _hub.Clients.Group(grup)
            : _hub.Clients.GroupExcept(grup, haricBaglantiId);
        return alicilar.AjandaDegisti(new AjandaDegisikligi(alan));
    }

    public Task HatirlaticiGonderAsync(string kullaniciId, HatirlaticiBildirimi bildirim) =>
        _hub.Clients.Group(AjandaHub.KullaniciGrubu(kullaniciId)).Hatirlatici(bildirim);

    public Task YeniMesajAsync(YeniMesajBildirimi bildirim) =>
        _hub.Clients.Group(AjandaHub.YoneticiGrubu).YeniMesaj(bildirim);
}
