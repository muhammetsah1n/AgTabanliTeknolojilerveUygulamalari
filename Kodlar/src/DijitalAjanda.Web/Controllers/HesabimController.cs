using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Hesap;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DijitalAjanda.Web.Controllers;

// Hesabım: ad soyadı değiştirme, şifre değiştirme ve hesabı silme (giriş yapan her kullanıcı)
[Authorize]
[AutoValidateAntiforgeryToken]
public class HesabimController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYonetici;
    private readonly SignInManager<Kullanici> _girisYonetici;
    private readonly AjandaDbContext _db;
    private readonly IGorselDeposu _gorselDeposu;
    private readonly ILogger<HesabimController> _logger;

    public HesabimController(
        UserManager<Kullanici> kullaniciYonetici,
        SignInManager<Kullanici> girisYonetici,
        AjandaDbContext db,
        IGorselDeposu gorselDeposu,
        ILogger<HesabimController> logger)
    {
        _kullaniciYonetici = kullaniciYonetici;
        _girisYonetici = girisYonetici;
        _db = db;
        _gorselDeposu = gorselDeposu;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kullanici = await _kullaniciYonetici.GetUserAsync(User);
        if (kullanici is null) return Challenge();

        var sayfa = await SayfaOlusturAsync(kullanici);
        sayfa.Profil.AdSoyad = kullanici.AdSoyad;
        return View(sayfa);
    }

    // ---------- Profil ----------

    [HttpPost]
    public async Task<IActionResult> Profil([Bind(Prefix = "Profil")] ProfilFormu form)
    {
        var kullanici = await _kullaniciYonetici.GetUserAsync(User);
        if (kullanici is null) return Challenge();

        if (!ModelState.IsValid)
        {
            var sayfa = await SayfaOlusturAsync(kullanici);
            sayfa.Profil = form;
            return View(nameof(Index), sayfa);
        }

        kullanici.AdSoyad = form.AdSoyad.Trim();
        await _kullaniciYonetici.UpdateAsync(kullanici);

        TempData["HesabimMesaj"] = "Ad soyadın güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Şifre ----------

    [HttpPost]
    public async Task<IActionResult> Sifre([Bind(Prefix = "Sifre")] SifreDegistirFormu form)
    {
        var kullanici = await _kullaniciYonetici.GetUserAsync(User);
        if (kullanici is null) return Challenge();

        if (ModelState.IsValid)
        {
            var sonuc = await _kullaniciYonetici.ChangePasswordAsync(kullanici, form.MevcutSifre, form.YeniSifre);
            if (sonuc.Succeeded)
            {
                // Şifre değişince güvenlik damgası yenilenir: bu cihazın oturumu tazelenir,
                // diğer cihazlardaki oturumlar en geç 1 dakika içinde kapanır (Program.cs, ValidationInterval)
                await _girisYonetici.RefreshSignInAsync(kullanici);
                _logger.LogInformation("Şifre değiştirildi: {Email}", kullanici.Email);

                TempData["HesabimMesaj"] = "Şifren değiştirildi. Diğer cihazlardaki oturumların bir dakika içinde kapanacak.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var hata in sonuc.Errors)
            {
                var alan = hata.Code == nameof(IdentityErrorDescriber.PasswordMismatch)
                    ? "Sifre.MevcutSifre"
                    : "Sifre.YeniSifre";
                var mesaj = hata.Code == nameof(IdentityErrorDescriber.PasswordMismatch)
                    ? "Mevcut şifren hatalı."
                    : hata.Description;
                ModelState.AddModelError(alan, mesaj);
            }
        }

        var sayfa = await SayfaOlusturAsync(kullanici);
        sayfa.Profil.AdSoyad = kullanici.AdSoyad;
        return View(nameof(Index), sayfa);
    }

    // ---------- Hesabı sil ----------

    [HttpPost]
    public async Task<IActionResult> Sil([Bind(Prefix = "Silme")] HesapSilFormu form)
    {
        var kullanici = await _kullaniciYonetici.GetUserAsync(User);
        if (kullanici is null) return Challenge();

        // Yönetici hesabı silinirse panele kimse giremeyebilir
        if (await _kullaniciYonetici.IsInRoleAsync(kullanici, Roller.Admin))
        {
            ModelState.AddModelError(string.Empty, "Yönetici hesabı buradan silinemez.");
        }
        else if (ModelState.IsValid && !await _kullaniciYonetici.CheckPasswordAsync(kullanici, form.Sifre))
        {
            ModelState.AddModelError("Silme.Sifre", "Şifren hatalı.");
        }

        if (!ModelState.IsValid)
        {
            var sayfa = await SayfaOlusturAsync(kullanici);
            sayfa.Profil.AdSoyad = kullanici.AdSoyad;
            sayfa.Silme.Onay = form.Onay;
            return View(nameof(Index), sayfa);
        }

        // Sticker görselleri diskte durur; kayıtlar silinmeden önce yolları alınır
        var gorselYollari = await _db.Stickerlar
            .Where(s => s.KullaniciId == kullanici.Id)
            .Select(s => s.GorselYolu)
            .ToListAsync();

        // Notlar, yapılacaklar, etkinlikler, alışkanlıklar, su kayıtları, kitaplar ve stickerlar
        // veritabanında kullanıcıya bağlı (cascade) olduğu için hesapla birlikte silinir
        var sonuc = await _kullaniciYonetici.DeleteAsync(kullanici);
        if (!sonuc.Succeeded)
        {
            _logger.LogError("Hesap silinemedi: {Email} {Hatalar}", kullanici.Email,
                string.Join(", ", sonuc.Errors.Select(h => h.Description)));
            TempData["HesabimHata"] = "Hesabın silinemedi. Daha sonra tekrar dene.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var yol in gorselYollari)
        {
            _gorselDeposu.Sil(yol);
        }

        await _girisYonetici.SignOutAsync();
        _logger.LogInformation("Hesap silindi: {Email}", kullanici.Email);
        return RedirectToAction(nameof(Silindi));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Silindi()
    {
        return View();
    }

    // ---------- Yardımcılar ----------

    private async Task<HesabimSayfasi> SayfaOlusturAsync(Kullanici kullanici)
    {
        var id = kullanici.Id;
        return new HesabimSayfasi
        {
            Email = kullanici.Email ?? string.Empty,
            KayitTarihi = kullanici.KayitTarihi,
            SonGirisTarihi = kullanici.SonGirisTarihi,
            AdminMi = await _kullaniciYonetici.IsInRoleAsync(kullanici, Roller.Admin),
            Sayilar = new HesapVerisiSayilari
            {
                Not = await _db.Notlar.CountAsync(x => x.KullaniciId == id),
                Gorev = await _db.Gorevler.CountAsync(x => x.KullaniciId == id),
                Etkinlik = await _db.Etkinlikler.CountAsync(x => x.KullaniciId == id),
                Aliskanlik = await _db.Aliskanliklar.CountAsync(x => x.KullaniciId == id),
                Kitap = await _db.Kitaplar.CountAsync(x => x.KullaniciId == id),
                Sticker = await _db.Stickerlar.CountAsync(x => x.KullaniciId == id)
            }
        };
    }
}
