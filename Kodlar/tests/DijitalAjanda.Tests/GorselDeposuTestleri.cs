using System.Text;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace DijitalAjanda.Tests;

// Görsellerin diske kaydedilmesi ve silinmesi. Her test kendi geçici wwwroot klasörünü kullanır ve sonunda siler.
public sealed class GorselDeposuTestleri : IDisposable
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52 };

    private readonly string _wwwroot = Path.Combine(Path.GetTempPath(), "ajanda-test-" + Guid.NewGuid().ToString("N"));
    private readonly GorselDeposu _depo;

    public GorselDeposuTestleri()
    {
        Directory.CreateDirectory(_wwwroot);
        _depo = new GorselDeposu(new SahteOrtam(_wwwroot), NullLogger<GorselDeposu>.Instance);
    }

    public void Dispose() => Directory.Delete(_wwwroot, recursive: true);

    private string StickerKlasoru => Path.Combine(_wwwroot, "uploads", "stickerlar");

    private static FormFile Dosya(byte[] icerik, string ad) =>
        new(new MemoryStream(icerik), 0, icerik.Length, "gorsel", ad);

    [Fact]
    public async Task Kaydet_DosyayiRastgeleAdlaVeImzadakiUzantiylaKaydeder()
    {
        // Kullanıcının verdiği ad (ve sahte .svg uzantısı) kullanılmaz; içerik PNG olduğu için .png kaydedilir
        var sonuc = await _depo.KaydetAsync(Dosya(Png, "..\\..\\kotu-niyetli.svg"));

        Assert.True(sonuc.Basarili);
        Assert.Matches(@"^/uploads/stickerlar/[0-9a-f]{32}\.png$", sonuc.Yol);
        var dosyalar = Directory.GetFiles(StickerKlasoru);
        Assert.Single(dosyalar);
        Assert.Equal(Png, File.ReadAllBytes(dosyalar[0]));
    }

    [Fact]
    public async Task Kaydet_GorselOlmayanDosyayiDiskeYazmaz()
    {
        var sonuc = await _depo.KaydetAsync(Dosya(Encoding.UTF8.GetBytes("<svg onload=\"alert(1)\"></svg>"), "resim.png"));

        Assert.False(sonuc.Basarili);
        Assert.NotNull(sonuc.Hata);
        Assert.False(Directory.Exists(StickerKlasoru) && Directory.GetFiles(StickerKlasoru).Length > 0);
    }

    [Fact]
    public async Task Sil_KaydedilenDosyayiSiler()
    {
        var yol = (await _depo.KaydetAsync(Dosya(Png, "a.png"))).Yol!;

        _depo.Sil(yol);

        Assert.Empty(Directory.GetFiles(StickerKlasoru));
    }

    [Theory]
    [InlineData("/uploads/stickerlar/../gizli.txt")]
    [InlineData("/uploads/stickerlar/..\\gizli.txt")]
    [InlineData("/gizli.txt")]
    [InlineData("/uploads/stickerlar/gizli.txt")]
    public void Sil_DepoDisindakiYadaBicimiYanlisYolaDokunmaz(string yol)
    {
        // wwwroot'ta ve sticker klasöründe silinmemesi gereken dosyalar
        Directory.CreateDirectory(StickerKlasoru);
        var korunan1 = Path.Combine(_wwwroot, "uploads", "gizli.txt");
        var korunan2 = Path.Combine(_wwwroot, "gizli.txt");
        var korunan3 = Path.Combine(StickerKlasoru, "gizli.txt");
        foreach (var f in new[] { korunan1, korunan2, korunan3 }) File.WriteAllText(f, "silinmemeli");

        _depo.Sil(yol);

        Assert.True(File.Exists(korunan1));
        Assert.True(File.Exists(korunan2));
        Assert.True(File.Exists(korunan3));
    }

    private sealed class SahteOrtam : IWebHostEnvironment
    {
        public SahteOrtam(string wwwroot)
        {
            WebRootPath = wwwroot;
            ContentRootPath = wwwroot;
        }

        public string WebRootPath { get; set; }
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "Test";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Development";
    }
}
