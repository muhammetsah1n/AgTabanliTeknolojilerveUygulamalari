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

    public BizeUlasinController(IDestekServisi destekServisi, UserManager<Kullanici> kullaniciYonetici)
    {
        _destekServisi = destekServisi;
        _kullaniciYonetici = kullaniciYonetici;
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
}
