using System.ComponentModel.DataAnnotations;
using DijitalAjanda.Web.Models.ViewModels.Hesap;

namespace DijitalAjanda.Tests;

// Hesabım sayfasındaki üç formun (profil, şifre değiştirme, hesabı silme) doğrulama kuralları
public class HesabimFormuTestleri
{
    private static List<string> HataliAlanlar(object model)
    {
        var sonuclar = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), sonuclar, validateAllProperties: true);
        return sonuclar.SelectMany(s => s.MemberNames).Order().ToList();
    }

    [Theory]
    [InlineData("Ayşe Kaya", true)]
    [InlineData("Al", true)]
    [InlineData("A", false)]
    [InlineData("", false)]
    public void Profil_AdSoyadUzunlugu(string ad, bool gecerli)
    {
        Assert.Equal(gecerli, HataliAlanlar(new ProfilFormu { AdSoyad = ad }).Count == 0);
    }

    [Fact]
    public void Profil_100KarakterdenUzunAdReddedilir()
    {
        Assert.Contains(nameof(ProfilFormu.AdSoyad), HataliAlanlar(new ProfilFormu { AdSoyad = new string('a', 101) }));
    }

    [Fact]
    public void Sifre_GecerliForm()
    {
        var form = new SifreDegistirFormu { MevcutSifre = "eski123", YeniSifre = "yeni123", YeniSifreTekrar = "yeni123" };
        Assert.Empty(HataliAlanlar(form));
    }

    [Fact]
    public void Sifre_TekrarUyusmazsaReddedilir()
    {
        var form = new SifreDegistirFormu { MevcutSifre = "eski123", YeniSifre = "yeni123", YeniSifreTekrar = "yeni124" };
        Assert.Equal(new[] { nameof(SifreDegistirFormu.YeniSifreTekrar) }, HataliAlanlar(form));
    }

    [Fact]
    public void Sifre_KisaYeniSifreVeBosMevcutSifreReddedilir()
    {
        var form = new SifreDegistirFormu { MevcutSifre = "", YeniSifre = "123", YeniSifreTekrar = "123" };
        var hatalar = HataliAlanlar(form);
        Assert.Contains(nameof(SifreDegistirFormu.MevcutSifre), hatalar);
        Assert.Contains(nameof(SifreDegistirFormu.YeniSifre), hatalar);
    }

    [Fact]
    public void Silme_OnayKutusuVeSifreGerekir()
    {
        Assert.Empty(HataliAlanlar(new HesapSilFormu { Sifre = "sifre123", Onay = true }));
        Assert.Equal(new[] { nameof(HesapSilFormu.Onay) }, HataliAlanlar(new HesapSilFormu { Sifre = "sifre123", Onay = false }));
        Assert.Equal(new[] { nameof(HesapSilFormu.Sifre) }, HataliAlanlar(new HesapSilFormu { Sifre = "", Onay = true }));
    }

    [Fact]
    public void Sayilar_ToplamHepsiniKapsar()
    {
        var sayilar = new HesapVerisiSayilari { Not = 1, Gorev = 2, Etkinlik = 3, Aliskanlik = 4, Kitap = 5, Sticker = 6 };
        Assert.Equal(21, sayilar.Toplam);
    }
}
