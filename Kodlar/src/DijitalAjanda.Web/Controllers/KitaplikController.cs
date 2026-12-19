using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Aliskanliklar;
using DijitalAjanda.Web.Models.ViewModels.Kitaplik;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DijitalAjanda.Web.Controllers;

// Alışkanlıklar sayfasının "Kitaplık" sekmesi: kitap ve film rafları
[Authorize]
[AnlikGuncelleme(CanliAlanlar.Kitaplik)]
public class KitaplikController : Controller
{
    private readonly IKitapServisi _kitapServisi;
    private readonly UserManager<Kullanici> _kullaniciYonetici;

    public KitaplikController(IKitapServisi kitapServisi, UserManager<Kullanici> kullaniciYonetici)
    {
        _kitapServisi = kitapServisi;
        _kullaniciYonetici = kullaniciYonetici;
    }

    private string KullaniciId => _kullaniciYonetici.GetUserId(User)!;

    public async Task<IActionResult> Index()
    {
        return View(await _kitapServisi.RaflariGetirAsync(KullaniciId));
    }

    // /Kitaplik/Ekle?tur=Film — "Kitap ekle" ve "Film ekle" düğmeleri formu ilgili türle açar
    [HttpGet]
    public IActionResult Ekle(KitapTuru tur = KitapTuru.Kitap)
    {
        return View("Form", new KitapFormu { Tur = tur });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KitapFormu form)
    {
        form.Id = null;
        if (!ModelState.IsValid) return View("Form", form);

        await _kitapServisi.EkleAsync(KullaniciId, form);
        TempData["KitaplikMesaj"] = $"“{form.Baslik.Trim()}” rafa kondu.";
        return RedirectToAction(nameof(Index));
    }

    // Raftaki sırta tıklanınca açılır
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var kitap = await _kitapServisi.GetirAsync(KullaniciId, id);
        if (kitap is null) return NotFound();

        return View("Form", new KitapFormu
        {
            Id = kitap.Id,
            Baslik = kitap.Baslik,
            YazarYonetmen = kitap.YazarYonetmen,
            Tur = kitap.Tur,
            Puan = kitap.Puan,
            SirtRengi = AliskanlikRenkleri.Bul(kitap.SirtRengi).Kod
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KitapFormu form)
    {
        form.Id = id;
        if (!ModelState.IsValid) return View("Form", form);

        if (!await _kitapServisi.GuncelleAsync(KullaniciId, id, form)) return NotFound();

        TempData["KitaplikMesaj"] = $"“{form.Baslik.Trim()}” güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // "Raftan kaldır"
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var kitap = await _kitapServisi.GetirAsync(KullaniciId, id);
        if (kitap is null || !await _kitapServisi.SilAsync(KullaniciId, id)) return NotFound();

        TempData["KitaplikMesaj"] = $"“{kitap.Baslik}” raftan kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }
}
