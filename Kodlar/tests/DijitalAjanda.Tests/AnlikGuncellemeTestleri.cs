using DijitalAjanda.Web.Hubs;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.SignalR;

namespace DijitalAjanda.Tests;

// SignalR ile anlık güncelleme: hangi istek diğer cihazlara bildirilir, hangi sayfa yenilenir, kime gider
public class AnlikGuncellemeTestleri
{
    // ---------- Hangi istekler bildirilir ----------

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public void BasariliDegisiklik_Bildirilir(string yontem)
    {
        Assert.True(AnlikGuncellemeAttribute.BildirilmeliMi(yontem, modelGecerli: true, hataVar: false, durumKodu: null));
        Assert.True(AnlikGuncellemeAttribute.BildirilmeliMi(yontem, true, false, 201));
    }

    [Fact]
    public void OkumaIstegi_Bildirilmez()
    {
        Assert.False(AnlikGuncellemeAttribute.BildirilmeliMi("GET", true, false, 200));
    }

    [Theory]
    [InlineData(false, false, null)] // form doğrulama hatası
    [InlineData(true, true, null)]   // işlem sırasında hata
    [InlineData(true, false, 400)]
    [InlineData(true, false, 404)]   // başkasının maddesi / bulunamadı
    public void BasarisizIstek_Bildirilmez(bool modelGecerli, bool hataVar, int? durumKodu)
    {
        Assert.False(AnlikGuncellemeAttribute.BildirilmeliMi("POST", modelGecerli, hataVar, durumKodu));
    }

    // ---------- Hangi sayfa yenilenir ----------

    [Theory]
    [InlineData("Bugun", "Index", CanliAlanlar.Bugun)]
    [InlineData("Aliskanliklar", "Index", CanliAlanlar.Aliskanliklar)]
    [InlineData("SuTakibi", "Index", CanliAlanlar.Su)]
    [InlineData("Kitaplik", "Index", CanliAlanlar.Kitaplik)]
    [InlineData("Yonetim", "Mesajlar", CanliAlanlar.Yonetim)]
    public void ListeSayfalari_KendiAlaniniDinler(string controller, string action, string alan)
    {
        Assert.Equal(alan, CanliAlanlar.SayfaAlani(controller, action));
    }

    [Theory]
    [InlineData("Kitaplik", "Duzenle")]   // form sayfası: yazılanlar kaybolmasın diye yenilenmez
    [InlineData("Yonetim", "SoruEkle")]
    [InlineData("Home", "Index")]
    [InlineData(null, null)]
    public void FormVeDigerSayfalar_Yenilenmez(string? controller, string? action)
    {
        Assert.Null(CanliAlanlar.SayfaAlani(controller, action));
    }

    // ---------- Kime gider ----------

    [Fact]
    public async Task Degisiklik_YapanSekmeHaricKullanicininGrubunaGider()
    {
        var hub = new SahteHub();
        var servis = new AnlikBildirimServisi(hub);

        await servis.AjandaDegistiAsync("k1", CanliAlanlar.Bugun, haricBaglantiId: "sekme-1");

        Assert.Equal("grup-haric:kullanici:k1:sekme-1", hub.Istemciler.SonAlici);
        Assert.Equal(new AjandaDegisikligi("bugun"), hub.Istemciler.SonIstemci.Degisiklikler.Single());
    }

    [Fact]
    public async Task BaglantiNumarasiYoksa_ButunCihazlaraGider()
    {
        var hub = new SahteHub();

        await new AnlikBildirimServisi(hub).AjandaDegistiAsync("k1", CanliAlanlar.Su);

        Assert.Equal("grup:kullanici:k1", hub.Istemciler.SonAlici);
    }

    [Fact]
    public async Task YeniMesaj_YalnizcaYoneticilereGider()
    {
        var hub = new SahteHub();

        await new AnlikBildirimServisi(hub).YeniMesajAsync(new YeniMesajBildirimi("Ayşe", "Öneri", 3));

        Assert.Equal("grup:" + AjandaHub.YoneticiGrubu, hub.Istemciler.SonAlici);
        Assert.Equal(3, hub.Istemciler.SonIstemci.Mesajlar.Single().Okunmamis);
    }

    // Gönderilen bildirimleri kaydeden sahte SignalR hub bağlamı (gerçek bağlantı açılmaz)
    private sealed class SahteHub : IHubContext<AjandaHub, IAjandaIstemcisi>
    {
        public SahteIstemciler Istemciler { get; } = new();
        IHubClients<IAjandaIstemcisi> IHubContext<AjandaHub, IAjandaIstemcisi>.Clients => Istemciler;
        public IGroupManager Groups => throw new NotSupportedException();
    }

    private sealed class SahteIstemciler : IHubClients<IAjandaIstemcisi>
    {
        public string? SonAlici { get; private set; }
        public SahteIstemci SonIstemci { get; private set; } = new();

        private IAjandaIstemcisi Kaydet(string alici)
        {
            SonAlici = alici;
            SonIstemci = new SahteIstemci();
            return SonIstemci;
        }

        public IAjandaIstemcisi Group(string groupName) => Kaydet("grup:" + groupName);
        public IAjandaIstemcisi GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) =>
            Kaydet($"grup-haric:{groupName}:{string.Join(",", excludedConnectionIds)}");

        public IAjandaIstemcisi All => throw new NotSupportedException();
        public IAjandaIstemcisi AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
        public IAjandaIstemcisi Client(string connectionId) => throw new NotSupportedException();
        public IAjandaIstemcisi Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
        public IAjandaIstemcisi Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
        public IAjandaIstemcisi User(string userId) => throw new NotSupportedException();
        public IAjandaIstemcisi Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
    }

    private sealed class SahteIstemci : IAjandaIstemcisi
    {
        public List<AjandaDegisikligi> Degisiklikler { get; } = new();
        public List<HatirlaticiBildirimi> Hatirlaticilar { get; } = new();
        public List<YeniMesajBildirimi> Mesajlar { get; } = new();

        public Task AjandaDegisti(AjandaDegisikligi degisiklik) { Degisiklikler.Add(degisiklik); return Task.CompletedTask; }
        public Task Hatirlatici(HatirlaticiBildirimi bildirim) { Hatirlaticilar.Add(bildirim); return Task.CompletedTask; }
        public Task YeniMesaj(YeniMesajBildirimi bildirim) { Mesajlar.Add(bildirim); return Task.CompletedTask; }
    }
}
