using DijitalAjanda.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DijitalAjanda.Web.Hubs;

// Tarayıcının sunucudan anlık bildirim aldığı SignalR bağlantısı (/hub/ajanda, istemci: wwwroot/js/canli.js).
// Her bağlantı kullanıcının kendi grubuna katılır; aynı hesabın açık olduğu bütün cihaz ve sekmeler bu grupta
// buluşur. Yöneticiler ayrıca yeni iletişim mesajları için "yoneticiler" grubuna katılır.
// İstemci sunucuya bir şey göndermez; bildirimler Services/AnlikBildirimServisi.cs üzerinden yollanır.
[Authorize]
public class AjandaHub : Hub<IAjandaIstemcisi>
{
    public const string Adres = "/hub/ajanda";
    public const string YoneticiGrubu = "yoneticiler";

    public static string KullaniciGrubu(string kullaniciId) => $"kullanici:{kullaniciId}";

    public override async Task OnConnectedAsync()
    {
        // Context.UserIdentifier: oturumdaki kullanıcı numarası (Identity NameIdentifier)
        if (Context.UserIdentifier is string kullaniciId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, KullaniciGrubu(kullaniciId));
        }
        if (Context.User?.IsInRole(Roller.Admin) == true)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, YoneticiGrubu);
        }
        // Bağlantı kapanınca gruplardan kendiliğinden çıkılır
        await base.OnConnectedAsync();
    }
}

// Sunucunun tarayıcıda çağırdığı yöntemler (canli.js'teki baglanti.on("...") adları).
// Mesajlar JSON olarak, alan adları küçük harfle başlayarak gönderilir (alan, baslik...).
public interface IAjandaIstemcisi
{
    Task AjandaDegisti(AjandaDegisikligi degisiklik);
    Task Hatirlatici(HatirlaticiBildirimi bildirim);
    Task YeniMesaj(YeniMesajBildirimi bildirim);
}

// Alan: değişen sayfa (CanliAlanlar); o sayfayı açık tutan diğer cihazlar sayfayı yeniler
public record AjandaDegisikligi(string Alan);

// Zaman: "15 dakika sonra · 14:30"; Adres: etkinliğin günündeki Bugün sayfası
public record HatirlaticiBildirimi(int EtkinlikId, string Baslik, string Zaman, string Adres);

public record YeniMesajBildirimi(string AdSoyad, string Konu, int Okunmamis);
