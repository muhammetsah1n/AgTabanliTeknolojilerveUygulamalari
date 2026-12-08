using System.Net;
using System.Text;
using DijitalAjanda.Web.Models.Api;
using DijitalAjanda.Web.Models.ViewModels.Bugun;
using DijitalAjanda.Web.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DijitalAjanda.Tests;

// Nager.Date yanıtının takvime çevrilmesi, yıl geçişi, önbellek ve API'ye ulaşılamadığında yedek liste
public class TatilServisiTestleri
{
    private static NagerTatil Tatil(string tarih, string ad, bool global = true, params string[] turler) => new()
    {
        Date = DateOnly.Parse(tarih),
        LocalName = ad,
        Name = "English name",
        Global = global,
        Types = turler.Length == 0 ? new[] { "Public" } : turler
    };

    // ---------- TatilDonusturucu ----------

    [Fact]
    public void Donustur_TahminiTarihEkiniKaldirir()
    {
        var sonuc = TatilDonusturucu.Donustur(new[] { Tatil("2027-03-10", "Ramazan Bayramı 1. Gün (Tentative Date)") });

        Assert.Equal("Ramazan Bayramı 1. Gün", sonuc[new DateOnly(2027, 3, 10)]);
    }

    [Fact]
    public void Donustur_AyniGuneDusenTatilleriBirlestirir()
    {
        var sonuc = TatilDonusturucu.Donustur(new[]
        {
            Tatil("2027-05-19", "Atatürk'ü Anma, Gençlik ve Spor Bayramı"),
            Tatil("2027-05-19", "Kurban Bayramı 4. Gün (Tentative Date)")
        });

        Assert.Single(sonuc);
        Assert.Equal("Atatürk'ü Anma, Gençlik ve Spor Bayramı · Kurban Bayramı 4. Gün", sonuc[new DateOnly(2027, 5, 19)]);
    }

    [Fact]
    public void Donustur_BolgeselVeResmiOlmayanTatilleriAtlar()
    {
        var sonuc = TatilDonusturucu.Donustur(new[]
        {
            Tatil("2027-01-01", "Yılbaşı"),
            Tatil("2027-02-02", "Bölgesel tatil", global: false),
            Tatil("2027-03-03", "Banka tatili", true, "Bank"),
            Tatil("2027-04-04", "Okul tatili", true, "School", "Optional")
        });

        Assert.Equal(new[] { new DateOnly(2027, 1, 1) }, sonuc.Keys);
    }

    [Fact]
    public void Donustur_TurkceAdYoksaIngilizceAdKullanilir()
    {
        var tatil = Tatil("2027-08-30", "");
        tatil.Name = "Victory Day";

        Assert.Equal("Victory Day", TatilDonusturucu.Donustur(new[] { tatil })[new DateOnly(2027, 8, 30)]);
    }

    [Fact]
    public void SabitTatiller_IstenenYilinTarihleriniVerir()
    {
        var tatiller = TurkceTarih.SabitTatiller(2026);

        Assert.Equal(7, tatiller.Count);
        Assert.Equal("Cumhuriyet Bayramı", tatiller[new DateOnly(2026, 10, 29)]);
        Assert.All(tatiller.Keys, t => Assert.Equal(2026, t.Year));
    }

    // ---------- NagerTatilServisi ----------

    private const string Yanit2026 = """
        [{"date":"2026-10-29","localName":"Cumhuriyet Bayramı","name":"Republic Day","global":true,"types":["Public"]},
         {"date":"2026-03-20","localName":"Ramazan Bayramı 1. Gün","name":"Eid al-Fitr","global":true,"types":["Public"]}]
        """;

    private const string Yanit2027 = """
        [{"date":"2027-01-01","localName":"Yılbaşı","name":"New Year's Day","global":true,"types":["Public"]},
         {"date":"2027-04-23","localName":"Ulusal Egemenlik ve Çocuk Bayramı","name":"Children's Day","global":true,"types":["Public"]}]
        """;

    private static (NagerTatilServisi Servis, SahteApi Api) ServisOlustur(Func<HttpRequestMessage, HttpResponseMessage> yanitla)
    {
        var api = new SahteApi(yanitla);
        var http = new HttpClient(api) { BaseAddress = new Uri("https://date.nager.at/api/v3/") };
        var servis = new NagerTatilServisi(http, new MemoryCache(new MemoryCacheOptions()),
            Options.Create(new NagerDateAyarlari()), NullLogger<NagerTatilServisi>.Instance);
        return (servis, api);
    }

    private static HttpResponseMessage Json(string icerik) =>
        new(HttpStatusCode.OK) { Content = new StringContent(icerik, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task ApidenGelenDiniBayramlarTakvimeEklenir()
    {
        var (servis, api) = ServisOlustur(_ => Json(Yanit2026));

        var tatiller = await servis.TatilleriGetirAsync(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31));

        Assert.Equal("Ramazan Bayramı 1. Gün", tatiller[new DateOnly(2026, 3, 20)]);
        Assert.Single(tatiller); // 29 Ekim aralığın dışında
        Assert.Equal("/api/v3/PublicHolidays/2026/TR", api.Istekler.Single().AbsolutePath);
    }

    [Fact]
    public async Task YilGecisindeIkiYilinTatilleriBirlesir()
    {
        var (servis, api) = ServisOlustur(istek =>
            Json(istek.RequestUri!.AbsolutePath.EndsWith("/2027/TR") ? Yanit2027 : Yanit2026));

        // Ocak 2027 ay ızgarası 28 Aralık 2026 pazartesi başlar
        var tatiller = await servis.TatilleriGetirAsync(new DateOnly(2026, 12, 28), new DateOnly(2027, 1, 31));

        Assert.Equal(new[] { new DateOnly(2027, 1, 1) }, tatiller.Keys);
        Assert.Equal(2, api.Istekler.Count);
    }

    [Fact]
    public async Task AyniYilIkinciKezIstenince_ApiyeGidilmez()
    {
        var (servis, api) = ServisOlustur(_ => Json(Yanit2026));

        await servis.TatilleriGetirAsync(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 31));
        await servis.TatilleriGetirAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31));

        Assert.Single(api.Istekler);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task ApiHataDondurunce_SabitTatillerGosterilir(HttpStatusCode durum)
    {
        var (servis, _) = ServisOlustur(_ => new HttpResponseMessage(durum));

        var tatiller = await servis.TatilleriGetirAsync(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        Assert.Equal(TurkceTarih.SabitTatiller(2026), tatiller);
    }

    [Fact]
    public async Task ApiyeUlasilamayinca_SabitTatillerGosterilir()
    {
        var (servis, _) = ServisOlustur(_ => throw new HttpRequestException("Ağ hatası"));

        var tatiller = await servis.TatilleriGetirAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31));

        Assert.Equal("Cumhuriyet Bayramı", tatiller[new DateOnly(2026, 10, 29)]);
    }

    [Fact]
    public async Task ZamanAsimindaSabitTatillerGosterilir()
    {
        var (servis, _) = ServisOlustur(_ => throw new TaskCanceledException("Zaman aşımı"));

        var tatiller = await servis.TatilleriGetirAsync(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30));

        Assert.Equal("Ulusal Egemenlik ve Çocuk Bayramı", tatiller[new DateOnly(2026, 4, 23)]);
    }

    [Theory]
    [InlineData("bu json değil")]
    [InlineData("[]")]
    public async Task BozukYaDaBosYanittaSabitTatillerGosterilir(string icerik)
    {
        var (servis, _) = ServisOlustur(_ => Json(icerik));

        var tatiller = await servis.TatilleriGetirAsync(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31));

        Assert.Equal(TurkceTarih.SabitTatiller(2026), tatiller);
    }

    // İstekleri kaydeden ve verilen yanıtı döndüren sahte HTTP katmanı (gerçek API'ye gidilmez)
    private sealed class SahteApi : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _yanitla;
        public List<Uri> Istekler { get; } = new();

        public SahteApi(Func<HttpRequestMessage, HttpResponseMessage> yanitla) => _yanitla = yanitla;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istekler.Add(istek.RequestUri!);
            return Task.FromResult(_yanitla(istek));
        }
    }
}
