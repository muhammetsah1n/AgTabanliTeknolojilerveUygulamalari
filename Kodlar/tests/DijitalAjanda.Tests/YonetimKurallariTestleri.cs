using System.ComponentModel.DataAnnotations;
using DijitalAjanda.Web.Models.ViewModels.Yonetim;
using DijitalAjanda.Web.Services;

namespace DijitalAjanda.Tests;

// Yönetici panelinin kuralları: yönetici kendini dışarıda bırakamaz, sayfalama, arama ve SSS formu
public class YonetimKurallariTestleri
{
    // ---------- Kullanıcı işlemleri ----------

    [Fact]
    public void Yonetici_KendiHesabiniPasiflestiremez()
    {
        Assert.NotNull(YonetimKurallari.AktiflikHatasi("admin", "admin", aktif: false));
    }

    [Theory]
    [InlineData("admin", "kullanici", false)]
    [InlineData("admin", "kullanici", true)]
    [InlineData("admin", "admin", true)]
    public void BaskasiniPasiflestirmek_VeyaAktifEtmek_Serbest(string yapan, string hedef, bool aktif)
    {
        Assert.Null(YonetimKurallari.AktiflikHatasi(yapan, hedef, aktif));
    }

    [Fact]
    public void Yonetici_KendiYetkisiniAlamaz()
    {
        Assert.NotNull(YonetimKurallari.RolHatasi("admin", "admin", admin: false));
    }

    [Theory]
    [InlineData("admin", "kullanici", true)]
    [InlineData("admin", "baskaAdmin", false)]
    public void BaskasininRolunuDegistirmek_Serbest(string yapan, string hedef, bool admin)
    {
        Assert.Null(YonetimKurallari.RolHatasi(yapan, hedef, admin));
    }

    // ---------- Arama ve kısaltma ----------

    [Fact]
    public void AramaDeseni_JokerKarakterleriKacirir()
    {
        Assert.Equal(@"%100\%\_a\\b%", YonetimKurallari.AramaDeseni(@"  100%_a\b "));
    }

    [Fact]
    public void Kisalt_UzunMetniUcNoktaIleBitirir()
    {
        Assert.Equal("Bir iki…", YonetimKurallari.Kisalt("Bir iki üç dört", 8));
        Assert.Equal("Kısa metin", YonetimKurallari.Kisalt("Kısa\n  metin", 50));
    }

    // ---------- Sayfalama ----------

    [Theory]
    [InlineData(1, 0, 1)]   // kayıt yokken de 1. sayfa
    [InlineData(0, 45, 1)]  // sıfır ve eksi sayfa 1'e çekilir
    [InlineData(-3, 45, 1)]
    [InlineData(3, 45, 3)]
    [InlineData(9, 45, 3)]  // 45 kayıt / 20 = 3 sayfa; fazlası son sayfaya çekilir
    public void GecerliSayfa_SinirlarIcindeKalir(int istenen, int toplam, int beklenen)
    {
        Assert.Equal(beklenen, SayfaliListe<int>.GecerliSayfa(istenen, 20, toplam));
    }

    [Fact]
    public void SayfaliListe_OncekiSonrakiBilgisi()
    {
        var orta = new SayfaliListe<int>(new[] { 1 }, sayfa: 2, sayfaBoyutu: 10, toplamKayit: 25);

        Assert.Equal(3, orta.SayfaSayisi);
        Assert.True(orta.OncekiVar);
        Assert.True(orta.SonrakiVar);
        Assert.False(new SayfaliListe<int>(Array.Empty<int>(), 1, 10, 0).SonrakiVar);
    }

    // ---------- SSS formu ----------

    private static List<string> HataliAlanlar(SoruFormu form)
    {
        var sonuclar = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), sonuclar, validateAllProperties: true);
        return sonuclar.SelectMany(s => s.MemberNames).ToList();
    }

    private static SoruFormu GecerliSoru() => new()
    {
        Soru = "Şifremi nasıl değiştiririm?",
        Cevap = "Giriş sayfasındaki Şifremi unuttum bağlantısını kullan.",
        Sira = 3
    };

    [Fact]
    public void GecerliSoruFormu_HatasizDogrulanir()
    {
        Assert.Empty(HataliAlanlar(GecerliSoru()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(1000)]
    public void SiraBosYaDaAralikDisindaysa_Hata(int? sira)
    {
        var form = GecerliSoru();
        form.Sira = sira;

        Assert.Equal(new[] { nameof(SoruFormu.Sira) }, HataliAlanlar(form));
    }

    [Fact]
    public void SoruVeCevapBossa_Hata()
    {
        var form = GecerliSoru();
        form.Soru = "";
        form.Cevap = new string('a', SoruFormu.CevapEnFazla + 1);

        Assert.Equal(new[] { nameof(SoruFormu.Soru), nameof(SoruFormu.Cevap) }, HataliAlanlar(form));
    }
}
