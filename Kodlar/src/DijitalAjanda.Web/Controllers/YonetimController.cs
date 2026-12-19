using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Yonetim;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DijitalAjanda.Web.Controllers;

// Yönetici paneli: Özet, Kullanıcılar, İletişim mesajları ve SSS sekmeleri.
// Yalnızca Admin rolü; diğer kullanıcılar Erişim engellendi sayfasına yönlenir.
// Değişiklik yapan bütün istekler (POST) CSRF doğrulama anahtarı ister.
[Authorize(Roles = Roller.Admin)]
[AutoValidateAntiforgeryToken]
[AnlikGuncelleme(CanliAlanlar.Yonetim)]
public class YonetimController : Controller
{
    private const string MesajAnahtari = "YonetimMesaj";
    private const string HataAnahtari = "YonetimHata";

    private readonly IYonetimServisi _servis;
    private readonly UserManager<Kullanici> _kullaniciYonetici;

    public YonetimController(IYonetimServisi servis, UserManager<Kullanici> kullaniciYonetici)
    {
        _servis = servis;
        _kullaniciYonetici = kullaniciYonetici;
    }

    private string KullaniciId => _kullaniciYonetici.GetUserId(User)!;

    // Sekmelerdeki "İletişim mesajları" rozeti için okunmamış mesaj sayısı her sayfada hazırlanır
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (HttpMethods.IsGet(Request.Method))
        {
            ViewData["OkunmamisMesaj"] = await _servis.OkunmamisMesajSayisiAsync();
        }
        await next();
    }

    // ---------- Özet ----------

    public async Task<IActionResult> Index()
    {
        return View(await _servis.OzetGetirAsync());
    }

    // ---------- Kullanıcılar ----------

    public async Task<IActionResult> Kullanicilar(string? arama, KullaniciDurumFiltresi durum = KullaniciDurumFiltresi.Tumu, int sayfa = 1)
    {
        return View(new KullanicilarSayfasi
        {
            Liste = await _servis.KullanicilariListeleAsync(arama, durum, sayfa),
            Arama = arama,
            Durum = durum,
            KendiId = KullaniciId
        });
    }

    [HttpPost]
    public async Task<IActionResult> KullaniciAktiflik(string id, bool aktif, string? donus)
    {
        Bildir(await _servis.AktiflikAyarlaAsync(KullaniciId, id, aktif));
        return Don(donus, nameof(Kullanicilar));
    }

    [HttpPost]
    public async Task<IActionResult> KullaniciRol(string id, bool admin, string? donus)
    {
        Bildir(await _servis.AdminRoluAyarlaAsync(KullaniciId, id, admin));
        return Don(donus, nameof(Kullanicilar));
    }

    // ---------- İletişim mesajları ----------

    public async Task<IActionResult> Mesajlar(MesajFiltresi filtre = MesajFiltresi.Tumu, int sayfa = 1)
    {
        return View(new MesajlarSayfasi
        {
            Liste = await _servis.MesajlariListeleAsync(filtre, sayfa),
            Filtre = filtre
        });
    }

    [HttpPost]
    public async Task<IActionResult> MesajOkundu(int id, bool okundu, string? donus)
    {
        if (!await _servis.MesajOkunduAyarlaAsync(id, okundu))
        {
            TempData[HataAnahtari] = "Mesaj bulunamadı.";
        }
        return Don(donus, nameof(Mesajlar));
    }

    [HttpPost]
    public async Task<IActionResult> MesajSil(int id, string? donus)
    {
        if (await _servis.MesajSilAsync(id))
        {
            TempData[MesajAnahtari] = "Mesaj silindi.";
        }
        else
        {
            TempData[HataAnahtari] = "Mesaj bulunamadı.";
        }
        return Don(donus, nameof(Mesajlar));
    }

    // ---------- SSS ----------

    public async Task<IActionResult> Sss()
    {
        return View(await _servis.SorulariListeleAsync());
    }

    [HttpGet]
    public async Task<IActionResult> SoruEkle()
    {
        var form = new SoruFormu { Sira = await _servis.SonrakiSiraAsync() };
        return View("SoruFormu", new SoruSayfasi { Form = form });
    }

    [HttpPost]
    public async Task<IActionResult> SoruEkle([Bind(Prefix = nameof(SoruSayfasi.Form))] SoruFormu form)
    {
        if (!ModelState.IsValid)
        {
            return View("SoruFormu", new SoruSayfasi { Form = form });
        }
        await _servis.SoruEkleAsync(form);
        TempData[MesajAnahtari] = "Soru eklendi; Sıkça Sorulan Sorular sayfasında görünüyor.";
        return RedirectToAction(nameof(Sss));
    }

    [HttpGet]
    public async Task<IActionResult> SoruDuzenle(int id)
    {
        var soru = await _servis.SoruGetirAsync(id);
        if (soru is null) return NotFound();
        return View("SoruFormu", new SoruSayfasi { Id = id, Form = SoruFormu.Olustur(soru) });
    }

    [HttpPost]
    public async Task<IActionResult> SoruDuzenle(int id, [Bind(Prefix = nameof(SoruSayfasi.Form))] SoruFormu form)
    {
        if (!ModelState.IsValid)
        {
            return View("SoruFormu", new SoruSayfasi { Id = id, Form = form });
        }
        if (!await _servis.SoruGuncelleAsync(id, form)) return NotFound();

        TempData[MesajAnahtari] = "Soru güncellendi.";
        return RedirectToAction(nameof(Sss));
    }

    [HttpPost]
    public async Task<IActionResult> SoruSil(int id)
    {
        if (await _servis.SoruSilAsync(id))
        {
            TempData[MesajAnahtari] = "Soru silindi.";
        }
        else
        {
            TempData[HataAnahtari] = "Soru bulunamadı.";
        }
        return RedirectToAction(nameof(Sss));
    }

    // ---------- Yardımcılar ----------

    private void Bildir(IslemSonucu sonuc)
    {
        TempData[sonuc.Basarili ? MesajAnahtari : HataAnahtari] = sonuc.Mesaj;
    }

    // İşlemden sonra listenin aynı sayfasına (arama ve filtre korunarak) dönülür; dış adreslere yönlendirilmez
    private IActionResult Don(string? donus, string varsayilanSayfa)
    {
        return !string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus)
            ? LocalRedirect(donus)
            : RedirectToAction(varsayilanSayfa);
    }
}
