using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Bugun;

namespace DijitalAjanda.Tests;

// Stickerın hangi sayfaya ait olduğu (gün / hafta / ay) ve konum sınırları
public class StickerAyarlariTestleri
{
    [Theory]
    [InlineData("2026-11-23")] // pazartesi
    [InlineData("2026-11-26")] // perşembe
    [InlineData("2026-11-29")] // pazar
    public void SayfaTarihi_HaftaninHerGunuAyniHaftaSayfasini_Verir(string gun)
    {
        Assert.Equal(new DateOnly(2026, 11, 23), StickerAyarlari.SayfaTarihi(Gorunum.Hafta, DateOnly.Parse(gun)));
    }

    [Fact]
    public void SayfaTarihi_AyGecisindekiHaftaPazartesiyeGider()
    {
        // 1 Ocak 2027 cuma; haftası 28 Aralık 2026 pazartesi başlar
        Assert.Equal(new DateOnly(2026, 12, 28), StickerAyarlari.SayfaTarihi(Gorunum.Hafta, new DateOnly(2027, 1, 1)));
    }

    [Theory]
    [InlineData("2026-11-01")]
    [InlineData("2026-11-17")]
    [InlineData("2026-11-30")]
    public void SayfaTarihi_AyinHerGunuAyin1ini_Verir(string gun)
    {
        Assert.Equal(new DateOnly(2026, 11, 1), StickerAyarlari.SayfaTarihi(Gorunum.Ay, DateOnly.Parse(gun)));
    }

    [Fact]
    public void SayfaTarihi_GunGorunumundeTarihDegismez()
    {
        var tarih = new DateOnly(2026, 11, 26);
        Assert.Equal(tarih, StickerAyarlari.SayfaTarihi(Gorunum.Gun, tarih));
    }

    [Theory]
    [InlineData(Gorunum.Gun, StickerGorunumu.Gun)]
    [InlineData(Gorunum.Hafta, StickerGorunumu.Hafta)]
    [InlineData(Gorunum.Ay, StickerGorunumu.Ay)]
    public void Veritabani_GorunumuDogruEslestirir(Gorunum gorunum, StickerGorunumu beklenen)
    {
        Assert.Equal(beklenen, StickerAyarlari.Veritabani(gorunum));
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(42.5, 42.5)]
    [InlineData(250, 100)]
    [InlineData(double.NaN, 0)]
    [InlineData(double.PositiveInfinity, 0)]
    public void XSinirla_YuzdeyiSifirIleYuzArasindaTutar(double x, double beklenen)
    {
        Assert.Equal(beklenen, StickerAyarlari.XSinirla(x));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(320, 320)]
    [InlineData(99999, 5000)]
    public void YSinirla_PikseliSifirIle5000ArasindaTutar(double y, double beklenen)
    {
        Assert.Equal(beklenen, StickerAyarlari.YSinirla(y));
    }
}
