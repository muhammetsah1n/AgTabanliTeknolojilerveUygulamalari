using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Bugun;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DijitalAjanda.Web.Controllers;

// Bugün sayfasına (gün, hafta ya da ay görünümüne) sticker yapıştırma, taşıma ve kaldırma.
// Konumlar kültürden bağımsız olsun diye tam sayı gelir: x = yüzde × 100 (0–10000), y = piksel.
[Authorize]
[AnlikGuncelleme(CanliAlanlar.Bugun)]
public class StickerlarController : Controller
{
    // Görsel en fazla 2 MB; form alanlarıyla birlikte isteğin tamamına biraz pay bırakılır
    private const long IstekSiniri = 3 * 1024 * 1024;

    private readonly IStickerServisi _stickerServisi;
    private readonly UserManager<Kullanici> _kullaniciYonetici;

    public StickerlarController(IStickerServisi stickerServisi, UserManager<Kullanici> kullaniciYonetici)
    {
        _stickerServisi = stickerServisi;
        _kullaniciYonetici = kullaniciYonetici;
    }

    private string KullaniciId => _kullaniciYonetici.GetUserId(User)!;

    private bool ArkaPlanIstegi => Request.Headers.XRequestedWith == "XMLHttpRequest";

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(IstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = IstekSiniri)]
    public async Task<IActionResult> Ekle(IFormFile? gorsel, DateOnly tarih, Gorunum gorunum = Gorunum.Gun, int x = 0, int y = 0)
    {
        string? hata;
        StickerOge? sticker = null;
        if (gorsel is null || tarih == default)
        {
            hata = "Bir görsel seçin.";
        }
        else
        {
            var sonuc = await _stickerServisi.EkleAsync(KullaniciId, gorunum, tarih, gorsel, x / 100.0, y);
            sticker = sonuc.Sticker;
            hata = sonuc.Hata;
        }

        if (ArkaPlanIstegi)
        {
            if (hata is not null) return BadRequest(new { hata });
            return Ok(new { sticker!.Id, sticker.Src, x = (int)Math.Round(sticker.X * 100), y = (int)Math.Round(sticker.Y) });
        }

        if (hata is not null) TempData["BugunHata"] = hata;
        return BugunSayfasina(gorunum, tarih);
    }

    // Sürükleme bitince yeni konum
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tasi(int id, int x, int y)
    {
        return await _stickerServisi.TasiAsync(KullaniciId, id, x / 100.0, y) ? Ok(new { }) : NotFound();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, DateOnly tarih, Gorunum gorunum = Gorunum.Gun)
    {
        var bulundu = await _stickerServisi.SilAsync(KullaniciId, id);
        if (ArkaPlanIstegi) return bulundu ? Ok(new { }) : NotFound();
        return BugunSayfasina(gorunum, tarih);
    }

    // JavaScript kapalıyken işlemden sonra aynı görünüme ve tarihe dönülür
    private IActionResult BugunSayfasina(Gorunum gorunum, DateOnly tarih) =>
        RedirectToAction("Index", "Bugun", new
        {
            gorunum,
            tarih = TurkceTarih.Iso(tarih == default ? DateOnly.FromDateTime(DateTime.Now) : tarih)
        });
}
