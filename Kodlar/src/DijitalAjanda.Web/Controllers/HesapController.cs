using System.Text.Encodings.Web;
using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Hesap;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DijitalAjanda.Web.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYonetici;
    private readonly SignInManager<Kullanici> _girisYonetici;
    private readonly IEpostaGonderici _eposta;
    private readonly ILogger<HesapController> _logger;

    public HesapController(
        UserManager<Kullanici> kullaniciYonetici,
        SignInManager<Kullanici> girisYonetici,
        IEpostaGonderici eposta,
        ILogger<HesapController> logger)
    {
        _kullaniciYonetici = kullaniciYonetici;
        _girisYonetici = girisYonetici;
        _eposta = eposta;
        _logger = logger;
    }

    // ---------- Giriş ----------

    [HttpGet]
    public IActionResult Giris(GirisTuru tur = GirisTuru.Kullanici, string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return AnaSayfayaYonlendir(User.IsInRole(Roller.Admin));
        }

        return View(new GirisViewModel { Tur = tur, ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = await _kullaniciYonetici.FindByEmailAsync(model.Email.Trim());
        if (kullanici is null)
        {
            ModelState.AddModelError(string.Empty, HataliGirisMesaji(model));
            return View(model);
        }

        if (!kullanici.AktifMi)
        {
            ModelState.AddModelError(string.Empty, "Hesabın yönetici tarafından pasifleştirilmiş.");
            return View(model);
        }

        // Önce şifre kontrol edilir; rol bilgisi şifreyi bilmeyen birine gösterilmez
        var sonuc = await _girisYonetici.CheckPasswordSignInAsync(kullanici, model.Sifre, lockoutOnFailure: true);
        if (sonuc.IsNotAllowed)
        {
            // E-postası doğrulanmamış hesap: şifre doğruysa yeni kod gönderilir ve doğrulama ekranı açılır
            if (!await _kullaniciYonetici.IsEmailConfirmedAsync(kullanici)
                && await _kullaniciYonetici.CheckPasswordAsync(kullanici, model.Sifre))
            {
                await DogrulamaKoduGonderAsync(kullanici);
                return RedirectToAction(nameof(EpostaDogrula), new { email = kullanici.Email });
            }
            ModelState.AddModelError(string.Empty, HataliGirisMesaji(model));
            return View(model);
        }
        if (sonuc.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. 5 dakika sonra tekrar dene.");
            return View(model);
        }
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(string.Empty, HataliGirisMesaji(model));
            return View(model);
        }

        var adminMi = await _kullaniciYonetici.IsInRoleAsync(kullanici, Roller.Admin);
        if (model.YoneticiMi && !adminMi)
        {
            ModelState.AddModelError(string.Empty, "Yönetici e-postası veya şifresi hatalı.");
            return View(model);
        }
        if (!model.YoneticiMi && adminMi)
        {
            ModelState.AddModelError(nameof(model.Email), "Bu bir yönetici hesabı; “Yönetici girişi” sekmesini seç.");
            return View(model);
        }

        await _girisYonetici.SignInAsync(kullanici, isPersistent: model.BeniHatirla);

        kullanici.SonGirisTarihi = DateTime.UtcNow;
        await _kullaniciYonetici.UpdateAsync(kullanici);

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }
        return AnaSayfayaYonlendir(adminMi);
    }

    // ---------- Kayıt ----------

    [HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return AnaSayfayaYonlendir(User.IsInRole(Roller.Admin));
        }

        return View(new KayitViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizSinirlari.KodGonderme)]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();

        // Doğrulanmamış eski bir kayıt (ör. adresi yanlış yazan biri) adresin gerçek sahibini engellemesin.
        // Doğrulanmamış hesap hiç giriş yapamadığı için içinde veri yoktur.
        var eskiKayit = await _kullaniciYonetici.FindByEmailAsync(email);
        if (eskiKayit is not null && !eskiKayit.EmailConfirmed)
        {
            await _kullaniciYonetici.DeleteAsync(eskiKayit);
        }

        var kullanici = new Kullanici
        {
            UserName = email,
            Email = email,
            AdSoyad = model.AdSoyad.Trim(),
            KayitTarihi = DateTime.UtcNow,
            SonGirisTarihi = DateTime.UtcNow
        };

        var sonuc = await _kullaniciYonetici.CreateAsync(kullanici, model.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                // Aynı e-posta için hem e-posta hem kullanıcı adı hatası döner, biri yeterli
                if (hata.Code == nameof(IdentityErrorDescriber.DuplicateUserName)) continue;
                var alan = hata.Code.StartsWith("Password") ? nameof(model.Sifre) : nameof(model.Email);
                ModelState.AddModelError(alan, hata.Description);
            }
            return View(model);
        }

        // Yeni hesaplar her zaman Kullanıcı rolüyle başlar
        await _kullaniciYonetici.AddToRoleAsync(kullanici, Roller.Kullanici);

        // Giriş, e-postaya gelen kod girildikten sonra yapılır
        await DogrulamaKoduGonderAsync(kullanici);

        _logger.LogInformation("Yeni kullanıcı kaydı (doğrulama bekliyor): {Email}", email);
        return RedirectToAction(nameof(EpostaDogrula), new { email });
    }

    // ---------- E-posta doğrulama ----------

    [HttpGet]
    public IActionResult EpostaDogrula(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(Kayit));
        }

        ViewBag.KodTekrarGonderildi = TempData["KodTekrarGonderildi"] is true;
        return View(new EpostaDogrulaViewModel { Email = email });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizSinirlari.KodDenemesi)]
    public async Task<IActionResult> EpostaDogrula(EpostaDogrulaViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = await _kullaniciYonetici.FindByEmailAsync(model.Email.Trim());
        if (kullanici is null || !kullanici.AktifMi)
        {
            ModelState.AddModelError(nameof(model.Kod), "Kod hatalı ya da süresi dolmuş.");
            return View(model);
        }
        if (kullanici.EmailConfirmed)
        {
            // Daha önce doğrulanmış (ör. iki sekmeden aynı kod girildi): normal girişe yönlendir
            return RedirectToAction(nameof(Giris));
        }

        var sonuc = await _kullaniciYonetici.ConfirmEmailAsync(kullanici, model.Kod);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(nameof(model.Kod), "Kod hatalı ya da süresi dolmuş.");
            return View(model);
        }

        kullanici.SonGirisTarihi = DateTime.UtcNow;
        await _kullaniciYonetici.UpdateAsync(kullanici);
        await _girisYonetici.SignInAsync(kullanici, isPersistent: false);

        _logger.LogInformation("E-posta doğrulandı: {Email}", kullanici.Email);
        return AnaSayfayaYonlendir(adminMi: false);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizSinirlari.KodGonderme)]
    public async Task<IActionResult> DogrulamaKodunuTekrarGonder(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(Kayit));
        }

        var kullanici = await _kullaniciYonetici.FindByEmailAsync(email.Trim());
        if (kullanici is not null && kullanici.AktifMi && !kullanici.EmailConfirmed)
        {
            await DogrulamaKoduGonderAsync(kullanici);
        }

        TempData["KodTekrarGonderildi"] = true;
        return RedirectToAction(nameof(EpostaDogrula), new { email });
    }

    // ---------- Çıkış ----------

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _girisYonetici.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // ---------- Şifremi unuttum (3 adım) ----------

    [HttpGet]
    public IActionResult SifremiUnuttum()
    {
        return View(new SifremiUnuttumViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizSinirlari.KodGonderme)]
    public async Task<IActionResult> SifremiUnuttum(SifremiUnuttumViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        await SifirlamaKoduGonderAsync(email);

        // Hesap olsun ya da olmasın aynı ekrana geçilir; böylece kayıtlı e-postalar tahmin edilemez
        return RedirectToAction(nameof(SifreSifirla), new { email });
    }

    [HttpGet]
    public IActionResult SifreSifirla(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(SifremiUnuttum));
        }

        ViewBag.KodTekrarGonderildi = TempData["KodTekrarGonderildi"] is true;
        return View(new SifreSifirlaViewModel { Email = email });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizSinirlari.KodDenemesi)]
    public async Task<IActionResult> SifreSifirla(SifreSifirlaViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = await _kullaniciYonetici.FindByEmailAsync(model.Email.Trim());
        if (kullanici is null)
        {
            ModelState.AddModelError(nameof(model.Kod), "Kod hatalı ya da süresi dolmuş.");
            return View(model);
        }

        var sonuc = await _kullaniciYonetici.ResetPasswordAsync(kullanici, model.Kod, model.YeniSifre);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                var alan = hata.Code.StartsWith("Password") ? nameof(model.YeniSifre) : nameof(model.Kod);
                ModelState.AddModelError(alan, hata.Description);
            }
            return View(model);
        }

        // Çok sayıda hatalı denemeden sonra kilitlendiyse şifre yenilenince kilit kalkar
        await _kullaniciYonetici.SetLockoutEndDateAsync(kullanici, null);
        await _kullaniciYonetici.ResetAccessFailedCountAsync(kullanici);

        // Kodu e-postadan aldığı için adresin sahibi olduğu kanıtlandı
        if (!kullanici.EmailConfirmed)
        {
            kullanici.EmailConfirmed = true;
            await _kullaniciYonetici.UpdateAsync(kullanici);
        }

        return RedirectToAction(nameof(SifreYenilendi));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(HizSinirlari.KodGonderme)]
    public async Task<IActionResult> KoduTekrarGonder(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return RedirectToAction(nameof(SifremiUnuttum));
        }

        await SifirlamaKoduGonderAsync(email.Trim());
        TempData["KodTekrarGonderildi"] = true;
        return RedirectToAction(nameof(SifreSifirla), new { email });
    }

    [HttpGet]
    public IActionResult SifreYenilendi()
    {
        return View();
    }

    // ---------- Erişim engellendi ----------

    [HttpGet]
    public IActionResult ErisimEngellendi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // ---------- Yardımcılar ----------

    private async Task SifirlamaKoduGonderAsync(string email)
    {
        var kullanici = await _kullaniciYonetici.FindByEmailAsync(email);
        if (kullanici is null || !kullanici.AktifMi)
        {
            _logger.LogInformation("Şifre sıfırlama istendi ama {Email} için aktif hesap yok.", email);
            return;
        }

        // DefaultEmailProvider, güvenlik damgasından türetilen 6 haneli bir kod üretir
        var kod = await _kullaniciYonetici.GeneratePasswordResetTokenAsync(kullanici);
        await KodEpostasiGonderAsync(kullanici, kod, "Dijital Ajanda – şifre sıfırlama kodu",
            "Dijital Ajanda hesabının şifresini sıfırlamak için kodun:");
    }

    private async Task DogrulamaKoduGonderAsync(Kullanici kullanici)
    {
        var kod = await _kullaniciYonetici.GenerateEmailConfirmationTokenAsync(kullanici);
        await KodEpostasiGonderAsync(kullanici, kod, "Dijital Ajanda – e-posta doğrulama kodu",
            "Dijital Ajanda hesabını açmak için e-posta doğrulama kodun:");
    }

    private async Task KodEpostasiGonderAsync(Kullanici kullanici, string kod, string konu, string aciklama)
    {
        var ad = HtmlEncoder.Default.Encode(kullanici.AdSoyad);
        var icerik = $"""
            <p>Merhaba {ad},</p>
            <p>{aciklama}</p>
            <p style="font-size:28px;font-weight:700;letter-spacing:6px">{kod}</p>
            <p>Kod birkaç dakika içinde geçerliliğini yitirir. Bu isteği sen yapmadıysan bu e-postayı yok sayabilirsin.</p>
            """;

        try
        {
            await _eposta.GonderAsync(kullanici.Email!, konu, icerik);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "E-posta gönderilemedi ({Konu}): {Email}", konu, kullanici.Email);
        }
    }

    private static string HataliGirisMesaji(GirisViewModel model) =>
        model.YoneticiMi ? "Yönetici e-postası veya şifresi hatalı." : "E-posta veya şifre hatalı.";

    private IActionResult AnaSayfayaYonlendir(bool adminMi) =>
        adminMi ? RedirectToAction("Index", "Yonetim") : RedirectToAction("Index", "Bugun");
}
