using DijitalAjanda.Web.Hubs;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Destek;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DijitalAjanda.Web.Controllers;

// Bize ulaşın (/BizeUlasin); giriş yapmadan da mesaj gönderilebilir
public class BizeUlasinController : Controller
{
    private const string GonderildiAnahtari = "IletisimGonderildi";

    private readonly IDestekServisi _destekServisi;
    private readonly UserManager<Kullanici> _kullaniciYonetici;
    private readonly IYonetimServisi _yonetimServisi;
    private readonly IAnlikBildirimServisi _bildirim;
    private readonly ILogger<BizeUlasinController> _logger;

    public BizeUlasinController(IDestekServisi destekServisi, UserManager<Kullanici> kullaniciYonetici,
        IYonetimServisi yonetimServisi, IAnlikBildirimServisi bildirim, ILogger<BizeUlasinController> logger)
    {
        _destekServisi = destekServisi;
        _kullaniciYonetici = kullaniciYonetici;
        _yonetimServisi = yonetimServisi;
        _bildirim = bildirim;
        _logger = logger;
    }

    // /BizeUlasin?konu=Hata — SSS sayfasındaki bağlantılar formu ilgili konuyla açar
    [HttpGet]
    public async Task<IActionResult> Index(MesajKonusu konu = MesajKonusu.Oneri)
    {
        var form = new IletisimFormu { Konu = Enum.IsDefined(konu) ? konu : MesajKonusu.Oneri };

        // Giriş yapan kullanıcının adı ve e-postası hazır gelir
        if (await _kullaniciYonetici.GetUserAsync(User) is Kullanici kullanici)
        {
            form.AdSoyad = kullanici.AdSoyad ?? string.Empty;
            form.Email = kullanici.Email ?? string.Empty;
        }

        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizSinirlari.Iletisim)]
    public async Task<IActionResult> Index(IletisimFormu form)
    {
        if (!ModelState.IsValid) return View(form);

        // Bot tuzağını dolduran isteğe başarılı görünür ama mesaj kaydedilmez
        if (!form.BotMu)
        {
            await _destekServisi.MesajKaydetAsync(form);
            await YoneticilereBildirAsync(form);
        }

        TempData[GonderildiAnahtari] = true;
        return RedirectToAction(nameof(Gonderildi));
    }

    // Gönderimden sonraki teşekkür sayfası; doğrudan açılırsa forma döner
    [HttpGet]
    public IActionResult Gonderildi()
    {
        if (TempData[GonderildiAnahtari] is not true) return RedirectToAction(nameof(Index));

        return View();
    }

    // Açık yönetici panellerinde okunmamış mesaj rozeti sayfa yenilenmeden güncellenir (SignalR)
    private async Task YoneticilereBildirAsync(IletisimFormu form)
    {
        try
        {
            var konu = IletisimFormu.Konular.FirstOrDefault(k => k.Konu == form.Konu).Ad ?? "Diğer";
            var okunmamis = await _yonetimServisi.OkunmamisMesajSayisiAsync();
            await _bildirim.YeniMesajAsync(new YeniMesajBildirimi(form.AdSoyad.Trim(), konu, okunmamis));
        }
        catch (Exception ex)
        {
            // Mesaj kaydedildi; bildirim gitmese de yönetici paneli açılınca görünür
            _logger.LogWarning(ex, "Yeni mesaj bildirimi gönderilemedi.");
        }
    }
}
