using System.Text.RegularExpressions;

namespace DijitalAjanda.Web.Services;

public partial class GorselDeposu : IGorselDeposu
{
    public const string WebYolu = "/uploads/stickerlar/";

    private readonly string _klasor;
    private readonly ILogger<GorselDeposu> _gunluk;

    public GorselDeposu(IWebHostEnvironment ortam, ILogger<GorselDeposu> gunluk)
    {
        _klasor = Path.GetFullPath(Path.Combine(ortam.WebRootPath, "uploads", "stickerlar"));
        _gunluk = gunluk;
    }

    public async Task<GorselKayitSonucu> KaydetAsync(IFormFile dosya, CancellationToken iptal = default)
    {
        // İmza için dosyanın yalnızca ilk baytları okunur
        var baslangic = new byte[GorselDogrulayici.ImzaUzunlugu];
        int okunan;
        await using (var akis = dosya.OpenReadStream())
        {
            okunan = await akis.ReadAtLeastAsync(baslangic, baslangic.Length, throwOnEndOfStream: false, iptal);
        }

        var sonuc = GorselDogrulayici.Dogrula(dosya.Length, baslangic.AsSpan(0, okunan));
        if (!sonuc.Gecerli) return new GorselKayitSonucu(null, sonuc.Hata);

        // Kullanıcının verdiği dosya adı hiç kullanılmaz: ad rastgele, uzantı imzadan gelir
        var ad = Guid.NewGuid().ToString("N") + sonuc.Uzanti;
        Directory.CreateDirectory(_klasor);
        var hedef = Path.Combine(_klasor, ad);

        await using (var yazilan = new FileStream(hedef, FileMode.CreateNew, FileAccess.Write))
        {
            await dosya.CopyToAsync(yazilan, iptal);
        }
        return new GorselKayitSonucu(WebYolu + ad, null);
    }

    public void Sil(string yol)
    {
        if (!yol.StartsWith(WebYolu, StringComparison.Ordinal)) return;

        var ad = yol[WebYolu.Length..];
        // Yalnızca KaydetAsync'in ürettiği adlar ("32 onaltılık karakter" + izin verilen uzantı)
        if (!DosyaAdi().IsMatch(ad)) return;

        var tamYol = Path.GetFullPath(Path.Combine(_klasor, ad));
        if (!tamYol.StartsWith(_klasor + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return;

        try
        {
            File.Delete(tamYol);
        }
        catch (IOException hata)
        {
            // Dosya silinemese de kayıt silinmiş olur; yalnızca günlüğe yazılır
            _gunluk.LogWarning(hata, "Sticker dosyası silinemedi: {Yol}", tamYol);
        }
    }

    [GeneratedRegex(@"^[0-9a-f]{32}\.(png|jpg|gif|webp)$")]
    private static partial Regex DosyaAdi();
}
