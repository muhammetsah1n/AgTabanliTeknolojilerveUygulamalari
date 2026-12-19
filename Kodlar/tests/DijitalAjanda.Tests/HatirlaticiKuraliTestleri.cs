using DijitalAjanda.Web.Services;

namespace DijitalAjanda.Tests;

// Etkinlik hatırlatıcısının gönderilme zamanı ve bildirim metni
public class HatirlaticiKuraliTestleri
{
    private static readonly DateTime Toplanti = new(2026, 12, 14, 14, 30, 0);

    [Fact]
    public void HatirlatmaZamani_EtkinliktenDakikaOncesidir()
    {
        Assert.Equal(new DateTime(2026, 12, 14, 14, 15, 0), HatirlaticiKurali.Zamani(Toplanti, 15));
        Assert.Equal(new DateTime(2026, 12, 13, 14, 30, 0), HatirlaticiKurali.Zamani(Toplanti, 1440));
    }

    [Theory]
    [InlineData("14:14:59", false)] // henüz zamanı gelmedi
    [InlineData("14:15:00", true)]  // tam zamanında
    [InlineData("14:29:00", true)]  // gecikme payı içinde (sunucu kısa süre kapalı kaldıysa)
    [InlineData("14:30:00", false)] // 15 dakikalık pay doldu; geç kalmış hatırlatıcı gönderilmez
    public void OnBesDakikaOnceHatirlatici(string saat, bool beklenen)
    {
        var simdi = new DateTime(2026, 12, 14).Add(TimeSpan.Parse(saat));

        Assert.Equal(beklenen, HatirlaticiKurali.GonderilmeliMi(Toplanti, 15, gonderildi: false, simdi));
    }

    [Fact]
    public void HatirlaticisiOlmayanVeyaGonderilmisEtkinlik_Gonderilmez()
    {
        var simdi = new DateTime(2026, 12, 14, 14, 20, 0);

        Assert.False(HatirlaticiKurali.GonderilmeliMi(Toplanti, null, false, simdi));
        Assert.False(HatirlaticiKurali.GonderilmeliMi(Toplanti, 15, gonderildi: true, simdi));
    }

    [Fact]
    public void EnEskiBaslangic_GecikmePayiKadarOncesidir()
    {
        var simdi = new DateTime(2026, 12, 14, 14, 30, 0);

        Assert.Equal(new DateTime(2026, 12, 14, 14, 15, 0), HatirlaticiKurali.EnEskiBaslangic(simdi));
    }

    [Theory]
    [InlineData("2026-12-14 14:15", "15 dakika sonra · 14:30")]
    [InlineData("2026-12-14 14:29:30", "1 dakika sonra · 14:30")]
    [InlineData("2026-12-14 14:30", "şimdi · 14:30")]
    [InlineData("2026-12-14 13:30", "1 saat sonra · 14:30")]
    [InlineData("2026-12-14 09:00", "5 saat 30 dakika sonra · 14:30")]
    [InlineData("2026-12-13 14:30", "yarın · 14:30")]
    [InlineData("2026-12-13 23:50", "yarın · 14:30")]
    [InlineData("2026-12-07 14:30", "7 gün sonra · 14 Aralık 14:30")]
    public void ZamanMetni(string simdi, string beklenen)
    {
        Assert.Equal(beklenen, HatirlaticiKurali.ZamanMetni(Toplanti, DateTime.Parse(simdi)));
    }
}
