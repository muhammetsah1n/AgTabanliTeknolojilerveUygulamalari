using System.Text;
using DijitalAjanda.Web.Services;

namespace DijitalAjanda.Tests;

// Sticker yükleme güvenliği: dosya türü adından değil içeriğinin ilk baytlarından anlaşılır
public class GorselDogrulayiciTestleri
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D };
    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1 };
    private static readonly byte[] Gif = Encoding.ASCII.GetBytes("GIF89a\x01\0\x01\0\0\0");
    private static readonly byte[] WebP = Encoding.ASCII.GetBytes("RIFF\x24\0\0\0WEBP");

    private static byte[] Metin(string s) => Encoding.UTF8.GetBytes(s.PadRight(12));

    public static TheoryData<byte[], string> GecerliGorseller => new()
    {
        { Png, ".png" },
        { Jpeg, ".jpg" },
        { Gif, ".gif" },
        { WebP, ".webp" }
    };

    [Theory]
    [MemberData(nameof(GecerliGorseller))]
    public void Dogrula_GecerliGorselinUzantisiniImzadanBulur(byte[] baslangic, string uzanti)
    {
        var sonuc = GorselDogrulayici.Dogrula(50_000, baslangic);
        Assert.True(sonuc.Gecerli);
        Assert.Equal(uzanti, sonuc.Uzanti);
        Assert.Null(sonuc.Hata);
    }

    [Fact]
    public void Dogrula_GIF87aDaKabulEdilir()
    {
        Assert.Equal(".gif", GorselDogrulayici.UzantiBul(Encoding.ASCII.GetBytes("GIF87a\0\0\0\0\0\0")));
    }

    [Fact]
    public void Dogrula_SvgReddedilir()
    {
        // SVG içine tarayıcıda çalışan betik yazılabilir; adı .png olsa bile içeriği SVG ise kabul edilmez
        var sonuc = GorselDogrulayici.Dogrula(500, Metin("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>"));
        Assert.False(sonuc.Gecerli);
        Assert.Equal("Yalnızca PNG, JPEG, GIF ya da WebP görseli yüklenebilir.", sonuc.Hata);
    }

    [Theory]
    [InlineData("<html><body>")]
    [InlineData("MZ\x90\0\x03")]     // Windows çalıştırılabilir dosyası (.exe)
    [InlineData("%PDF-1.7")]
    [InlineData("PK\x03\x04")]       // zip
    [InlineData("RIFF\0\0\0\0WAVE")] // RIFF ama WebP değil (ses dosyası)
    public void Dogrula_GorselOlmayanIcerikReddedilir(string icerik)
    {
        Assert.False(GorselDogrulayici.Dogrula(1000, Metin(icerik)).Gecerli);
    }

    [Fact]
    public void Dogrula_IlkBaytlariEksikDosyaReddedilir()
    {
        // PNG imzasının yalnızca ilk 4 baytı
        Assert.False(GorselDogrulayici.Dogrula(4, Png[..4]).Gecerli);
    }

    [Fact]
    public void Dogrula_BosDosyaReddedilir()
    {
        var sonuc = GorselDogrulayici.Dogrula(0, ReadOnlySpan<byte>.Empty);
        Assert.False(sonuc.Gecerli);
        Assert.Equal("Dosya boş.", sonuc.Hata);
    }

    [Fact]
    public void Dogrula_TamSinirdakiBoyutKabulEdilir()
    {
        Assert.True(GorselDogrulayici.Dogrula(GorselDogrulayici.EnBuyukBoyut, Png).Gecerli);
    }

    [Fact]
    public void Dogrula_SinirdanBirBaytBuyukDosyaReddedilir()
    {
        var sonuc = GorselDogrulayici.Dogrula(GorselDogrulayici.EnBuyukBoyut + 1, Png);
        Assert.False(sonuc.Gecerli);
        Assert.Equal("Görsel en fazla 2 MB olabilir.", sonuc.Hata);
    }

    [Fact]
    public void IzinVerilenUzantilar_SvgIcermez()
    {
        Assert.DoesNotContain(".svg", GorselDogrulayici.IzinVerilenUzantilar);
        Assert.Equal(new[] { ".png", ".jpg", ".gif", ".webp" }, GorselDogrulayici.IzinVerilenUzantilar);
    }
}
