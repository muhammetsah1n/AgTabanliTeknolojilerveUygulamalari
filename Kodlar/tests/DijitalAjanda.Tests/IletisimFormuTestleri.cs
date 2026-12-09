using System.ComponentModel.DataAnnotations;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Destek;

namespace DijitalAjanda.Tests;

// Bize ulaşın formunun doğrulama kuralları ve bot tuzağı
public class IletisimFormuTestleri
{
    private static IletisimFormu GecerliForm() => new()
    {
        AdSoyad = "Ayşe Yılmaz",
        Email = "ayse@ornek.com",
        Konu = MesajKonusu.Hata,
        Mesaj = "Hafta görünümünde etkinlik silinmiyor."
    };

    private static List<string> HataliAlanlar(IletisimFormu form)
    {
        var sonuclar = new List<ValidationResult>();
        Validator.TryValidateObject(form, new ValidationContext(form), sonuclar, validateAllProperties: true);
        return sonuclar.SelectMany(s => s.MemberNames).ToList();
    }

    [Fact]
    public void GecerliForm_HatasizDogrulanir()
    {
        Assert.Empty(HataliAlanlar(GecerliForm()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    public void AdSoyadBosYaDaCokKisaysa_Hata(string adSoyad)
    {
        var form = GecerliForm();
        form.AdSoyad = adSoyad;

        Assert.Equal(new[] { nameof(IletisimFormu.AdSoyad) }, HataliAlanlar(form));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ayse")]
    [InlineData("ayse@")]
    public void EpostaGecersizse_Hata(string eposta)
    {
        var form = GecerliForm();
        form.Email = eposta;

        Assert.Equal(new[] { nameof(IletisimFormu.Email) }, HataliAlanlar(form));
    }

    [Fact]
    public void MesajCokKisaysa_Hata()
    {
        var form = GecerliForm();
        form.Mesaj = "Merhaba";

        Assert.Equal(new[] { nameof(IletisimFormu.Mesaj) }, HataliAlanlar(form));
    }

    [Fact]
    public void Mesaj2000KarakteriAsarsa_Hata()
    {
        var form = GecerliForm();
        form.Mesaj = new string('a', IletisimFormu.MesajEnFazla + 1);

        Assert.Equal(new[] { nameof(IletisimFormu.Mesaj) }, HataliAlanlar(form));
    }

    [Fact]
    public void TanimsizKonu_Hata()
    {
        var form = GecerliForm();
        form.Konu = (MesajKonusu)99;

        Assert.Equal(new[] { nameof(IletisimFormu.Konu) }, HataliAlanlar(form));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("https://spam.example", true)]
    public void BotTuzagiDoluysaBotSayilir(string? webSitesi, bool botMu)
    {
        var form = GecerliForm();
        form.WebSitesi = webSitesi;

        Assert.Equal(botMu, form.BotMu);
    }
}
