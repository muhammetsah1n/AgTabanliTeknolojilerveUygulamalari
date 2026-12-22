using System.ComponentModel.DataAnnotations;
using DijitalAjanda.Web.Models.ViewModels.Hesap;
using DijitalAjanda.Web.Services;

namespace DijitalAjanda.Tests;

// Kayıttaki e-posta doğrulama kodu formu ve e-postanın gönderen adresi
public class EpostaDogrulamaTestleri
{
    private static List<string> HataliAlanlar(EpostaDogrulaViewModel model)
    {
        var sonuclar = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), sonuclar, validateAllProperties: true);
        return sonuclar.SelectMany(s => s.MemberNames).ToList();
    }

    [Fact]
    public void AltiHaneliKod_Gecerli()
    {
        var model = new EpostaDogrulaViewModel { Email = "ayse@ornek.com", Kod = "048213" };

        Assert.Empty(HataliAlanlar(model));
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    [InlineData("123 45")]
    public void KodAltiRakamDegilse_Hata(string kod)
    {
        var model = new EpostaDogrulaViewModel { Email = "ayse@ornek.com", Kod = kod };

        Assert.Equal(new[] { nameof(EpostaDogrulaViewModel.Kod) }, HataliAlanlar(model));
    }

    [Fact]
    public void GecersizEposta_Hata()
    {
        var model = new EpostaDogrulaViewModel { Email = "ayse", Kod = "123456" };

        Assert.Equal(new[] { nameof(EpostaDogrulaViewModel.Email) }, HataliAlanlar(model));
    }

    [Fact]
    public void GonderenBossa_SmtpKullanicisininAdresiKullanilir()
    {
        var ayarlar = new SmtpAyarlari { Kullanici = "dijitalajanda@gmail.com", Gonderen = "" };

        var adres = SmtpAyarlari.GonderenAdresi(ayarlar);

        Assert.Equal("dijitalajanda@gmail.com", adres.Address);
        Assert.Equal("Dijital Ajanda", adres.DisplayName);
    }

    [Fact]
    public void GonderenVarsa_OKullanilir()
    {
        var ayarlar = new SmtpAyarlari { Kullanici = "hesap@gmail.com", Gonderen = "Ajanda <bilgi@ornek.com>" };

        var adres = SmtpAyarlari.GonderenAdresi(ayarlar);

        Assert.Equal("bilgi@ornek.com", adres.Address);
        Assert.Equal("Ajanda", adres.DisplayName);
    }
}
