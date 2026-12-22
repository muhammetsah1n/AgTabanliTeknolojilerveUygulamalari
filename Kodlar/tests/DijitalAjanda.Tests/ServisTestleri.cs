using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Aliskanliklar;
using DijitalAjanda.Web.Models.ViewModels.Kitaplik;
using DijitalAjanda.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace DijitalAjanda.Tests;

// Veritabanı kullanan servislerin testleri (bellekte SQLite). Her sınıf için ortak kural:
// kullanıcı yalnızca kendi kayıtlarını görebilir ve değiştirebilir.

public class YapilacakServisiTestleri : IDisposable
{
    private readonly TestVeritabani _vt = new();
    private static readonly DateOnly Gun = new(2026, 12, 21);
    private YapilacakServisi Servis() => new(_vt.YeniBaglam());
    public void Dispose() => _vt.Dispose();

    [Fact]
    public async Task Ekle_BasligiKirpar_VeGununSonunaEkler()
    {
        var ilk = await Servis().EkleAsync(TestVeritabani.Ali, Gun, "  Rapor yaz  ");
        var ikinci = await Servis().EkleAsync(TestVeritabani.Ali, Gun, "Sunum");

        Assert.Equal("Rapor yaz", ilk.Baslik);
        Assert.Equal(1, ilk.Sira);
        Assert.Equal(2, ikinci.Sira);
        Assert.False(ilk.TamamlandiMi);
    }

    [Fact]
    public async Task Listele_GuneGoreFiltreler_VeSirayaGoreDizer()
    {
        await Servis().EkleAsync(TestVeritabani.Ali, Gun, "B");
        await Servis().EkleAsync(TestVeritabani.Ali, Gun.AddDays(1), "Yarın");
        await Servis().EkleAsync(TestVeritabani.Ali, Gun, "C");

        var bugun = await Servis().ListeleAsync(TestVeritabani.Ali, Gun);
        var hepsi = await Servis().ListeleAsync(TestVeritabani.Ali, null);

        Assert.Equal(new[] { "B", "C" }, bugun.Select(g => g.Baslik));
        Assert.Equal(3, hepsi.Count);
        Assert.Equal("Yarın", hepsi.Last().Baslik);
    }

    [Fact]
    public async Task BaskaKullanicininKaydi_GorulemezDegistirilemezSilinemez()
    {
        var gorev = await Servis().EkleAsync(TestVeritabani.Ali, Gun, "Ali'nin işi");

        Assert.Empty(await Servis().ListeleAsync(TestVeritabani.Ayse, Gun));
        Assert.Null(await Servis().GetirAsync(TestVeritabani.Ayse, gorev.Id));
        Assert.Null(await Servis().GuncelleAsync(TestVeritabani.Ayse, gorev.Id, "Değişti", Gun, true));
        Assert.Null(await Servis().DurumAyarlaAsync(TestVeritabani.Ayse, gorev.Id, true));
        Assert.False(await Servis().SilAsync(TestVeritabani.Ayse, gorev.Id));

        var kayit = await Servis().GetirAsync(TestVeritabani.Ali, gorev.Id);
        Assert.Equal("Ali'nin işi", kayit!.Baslik);
        Assert.False(kayit.TamamlandiMi);
    }

    [Fact]
    public async Task DurumAyarla_DegerVerilmezseTersineCevirir()
    {
        var gorev = await Servis().EkleAsync(TestVeritabani.Ali, Gun, "İş");

        Assert.True((await Servis().DurumAyarlaAsync(TestVeritabani.Ali, gorev.Id, null))!.TamamlandiMi);
        Assert.False((await Servis().DurumAyarlaAsync(TestVeritabani.Ali, gorev.Id, null))!.TamamlandiMi);
        Assert.True((await Servis().DurumAyarlaAsync(TestVeritabani.Ali, gorev.Id, true))!.TamamlandiMi);
        Assert.True((await Servis().DurumAyarlaAsync(TestVeritabani.Ali, gorev.Id, true))!.TamamlandiMi);
    }

    [Fact]
    public async Task Guncelle_BaskaGuneTasinincaOGununSonunaGecer()
    {
        await Servis().EkleAsync(TestVeritabani.Ali, Gun.AddDays(1), "Yarının işi");
        var gorev = await Servis().EkleAsync(TestVeritabani.Ali, Gun, "Taşınacak");

        var guncel = await Servis().GuncelleAsync(TestVeritabani.Ali, gorev.Id, "Taşındı", Gun.AddDays(1), false);

        Assert.Equal(Gun.AddDays(1), guncel!.SonTarih);
        Assert.Equal(2, guncel.Sira);
        Assert.Equal("Taşındı", guncel.Baslik);
    }

    [Fact]
    public async Task Sil_KaydiKaldirir_IkinciSilmeFalseDoner()
    {
        var gorev = await Servis().EkleAsync(TestVeritabani.Ali, Gun, "Silinecek");

        Assert.True(await Servis().SilAsync(TestVeritabani.Ali, gorev.Id));
        Assert.False(await Servis().SilAsync(TestVeritabani.Ali, gorev.Id));
        Assert.Null(await Servis().GetirAsync(TestVeritabani.Ali, gorev.Id));
    }
}

public class SuServisiTestleri : IDisposable
{
    private readonly TestVeritabani _vt = new();
    private static readonly DateOnly Bugun = new(2026, 12, 21);
    private SuServisi Servis() => new(_vt.YeniBaglam());
    public void Dispose() => _vt.Dispose();

    [Fact]
    public async Task BardakEkle_VeGeriAl_SayiyiDegistirir()
    {
        await Servis().BardakEkleAsync(TestVeritabani.Ali, Bugun);
        var durum = await Servis().BardakEkleAsync(TestVeritabani.Ali, Bugun);
        Assert.Equal(2, durum.Bardak);
        Assert.Equal(500, durum.BugunMl);

        durum = await Servis().GeriAlAsync(TestVeritabani.Ali, Bugun);
        Assert.Equal(1, durum.Bardak);
    }

    [Fact]
    public async Task GeriAl_BardakYokkenSifirdaKalir()
    {
        var durum = await Servis().GeriAlAsync(TestVeritabani.Ali, Bugun);
        Assert.Equal(0, durum.Bardak);
    }

    [Fact]
    public async Task BardakEkle_GunlukUstSinirdaDurur()
    {
        SuDurumu durum = new();
        for (var i = 0; i < SuAyarlari.GunlukEnFazlaBardak + 3; i++)
        {
            durum = await Servis().BardakEkleAsync(TestVeritabani.Ali, Bugun);
        }
        Assert.Equal(SuAyarlari.GunlukEnFazlaBardak, durum.Bardak);
    }

    [Fact]
    public async Task Bardaklar_KullaniciyaVeGuneOzeldir()
    {
        await Servis().BardakEkleAsync(TestVeritabani.Ali, Bugun);
        await Servis().BardakEkleAsync(TestVeritabani.Ali, Bugun.AddDays(-1));

        var ayse = await Servis().SayfaGetirAsync(TestVeritabani.Ayse, Bugun);
        var ali = await Servis().SayfaGetirAsync(TestVeritabani.Ali, Bugun);

        Assert.Equal(0, ayse.Durum.Bardak);
        Assert.Equal(1, ali.Durum.Bardak);
        Assert.Equal(7, ali.SonYediGun.Count);
        Assert.Equal(250, ali.SonYediGun[5].Ml); // dün
        Assert.Equal(Bugun, ali.SonYediGun[6].Tarih);
    }

    [Theory]
    [InlineData(1500, true)]
    [InlineData(3000, true)]
    [InlineData(1750, false)]
    [InlineData(0, false)]
    public async Task HedefKaydet_YalnizcaListedekiDegerleriKabulEder(int hedef, bool beklenen)
    {
        Assert.Equal(beklenen, await Servis().HedefKaydetAsync(TestVeritabani.Ali, hedef));

        var durum = (await Servis().SayfaGetirAsync(TestVeritabani.Ali, Bugun)).Durum;
        Assert.Equal(beklenen ? hedef : 2000, durum.HedefMl);
    }
}

public class KitapServisiTestleri : IDisposable
{
    private readonly TestVeritabani _vt = new();
    private KitapServisi Servis() => new(_vt.YeniBaglam());
    public void Dispose() => _vt.Dispose();

    private static KitapFormu Form(string baslik, KitapTuru tur = KitapTuru.Kitap, int puan = 4) =>
        new() { Baslik = baslik, Tur = tur, Puan = puan, YazarYonetmen = "Yazar" };

    [Fact]
    public async Task Raflar_KitapVeFilmiAyirir()
    {
        await Servis().EkleAsync(TestVeritabani.Ali, Form("Simyacı"));
        await Servis().EkleAsync(TestVeritabani.Ali, Form("Inception", KitapTuru.Film));
        await Servis().EkleAsync(TestVeritabani.Ali, Form("Dune"));

        var raflar = await Servis().RaflariGetirAsync(TestVeritabani.Ali);

        Assert.Equal(new[] { "Simyacı", "Dune" }, raflar.Kitaplar.Select(k => k.Baslik));
        Assert.Equal("Inception", Assert.Single(raflar.Filmler).Baslik);
    }

    [Fact]
    public async Task BaskaKullanicininKitabi_GorulemezDegistirilemezSilinemez()
    {
        var id = await Servis().EkleAsync(TestVeritabani.Ali, Form("Simyacı"));

        Assert.Empty((await Servis().RaflariGetirAsync(TestVeritabani.Ayse)).Kitaplar);
        Assert.Null(await Servis().GetirAsync(TestVeritabani.Ayse, id));
        Assert.False(await Servis().GuncelleAsync(TestVeritabani.Ayse, id, Form("Değişti")));
        Assert.False(await Servis().SilAsync(TestVeritabani.Ayse, id));
        Assert.Equal("Simyacı", (await Servis().GetirAsync(TestVeritabani.Ali, id))!.Baslik);
    }

    [Fact]
    public async Task Guncelle_VeSil_KendiKitabindaCalisir()
    {
        var id = await Servis().EkleAsync(TestVeritabani.Ali, Form("Simyacı"));

        Assert.True(await Servis().GuncelleAsync(TestVeritabani.Ali, id, Form("Simyacı (2. okuma)", puan: 5)));
        var kitap = await Servis().GetirAsync(TestVeritabani.Ali, id);
        Assert.Equal("Simyacı (2. okuma)", kitap!.Baslik);
        Assert.Equal(5, kitap.Puan);

        Assert.True(await Servis().SilAsync(TestVeritabani.Ali, id));
        Assert.Null(await Servis().GetirAsync(TestVeritabani.Ali, id));
    }
}

public class AliskanlikServisiTestleri : IDisposable
{
    private readonly TestVeritabani _vt = new();
    private static readonly DateOnly Bugun = new(2026, 12, 21); // pazartesi
    private static readonly string Renk = AliskanlikRenkleri.Liste[0].Kod;
    private AliskanlikServisi Servis() => new(_vt.YeniBaglam());
    public void Dispose() => _vt.Dispose();

    [Fact]
    public async Task Isaret_IkinciTiklamadaKalkar()
    {
        var id = await Servis().EkleAsync(TestVeritabani.Ali, "Kitap oku", 5, Renk, Bugun.AddDays(-7));

        var isaretli = await Servis().IsaretDegistirAsync(TestVeritabani.Ali, id, Bugun, Bugun);
        var kalkti = await Servis().IsaretDegistirAsync(TestVeritabani.Ali, id, Bugun, Bugun);

        Assert.True(isaretli!.Isaretli);
        Assert.Equal(1, isaretli.Seri);
        Assert.Equal(5, isaretli.HaftalikHedef);
        Assert.False(kalkti!.Isaretli);
        Assert.Equal(0, kalkti.Seri);
    }

    [Fact]
    public async Task Isaret_ArdisikGunlerSeriOlusturur()
    {
        var id = await Servis().EkleAsync(TestVeritabani.Ali, "Spor", 3, Renk, Bugun.AddDays(-7));

        await Servis().IsaretDegistirAsync(TestVeritabani.Ali, id, Bugun.AddDays(-2), Bugun);
        await Servis().IsaretDegistirAsync(TestVeritabani.Ali, id, Bugun.AddDays(-1), Bugun);
        var durum = await Servis().IsaretDegistirAsync(TestVeritabani.Ali, id, Bugun, Bugun);

        Assert.Equal(3, durum!.Seri);
        Assert.Equal(3, durum.EnUzunSeri);
    }

    [Fact]
    public async Task Isaret_GelecekGunIcinYapilamaz()
    {
        var id = await Servis().EkleAsync(TestVeritabani.Ali, "Spor", 3, Renk, Bugun);
        Assert.Null(await Servis().IsaretDegistirAsync(TestVeritabani.Ali, id, Bugun.AddDays(1), Bugun));
    }

    [Fact]
    public async Task BaskaKullanicininAliskanligi_IsaretlenemezDegistirilemezSilinemez()
    {
        var id = await Servis().EkleAsync(TestVeritabani.Ali, "Spor", 3, Renk, Bugun);

        Assert.Null(await Servis().GetirAsync(TestVeritabani.Ayse, id));
        Assert.Null(await Servis().IsaretDegistirAsync(TestVeritabani.Ayse, id, Bugun, Bugun));
        Assert.False(await Servis().GuncelleAsync(TestVeritabani.Ayse, id, "Değişti", 7, Renk));
        Assert.False(await Servis().SilAsync(TestVeritabani.Ayse, id));
        Assert.Equal("Spor", (await Servis().GetirAsync(TestVeritabani.Ali, id))!.Ad);
    }

    [Fact]
    public async Task Sil_IsaretleriyleBirlikteSiler()
    {
        var id = await Servis().EkleAsync(TestVeritabani.Ali, "Spor", 3, Renk, Bugun);
        await Servis().IsaretDegistirAsync(TestVeritabani.Ali, id, Bugun, Bugun);

        Assert.True(await Servis().SilAsync(TestVeritabani.Ali, id));
        using var db = _vt.YeniBaglam();
        Assert.Equal(0, await db.AliskanlikKayitlari.CountAsync());
    }
}

// Hesabım sayfasında hesabı silince bütün kayıtların gittiğini veritabanı düzeyinde doğrular
public class HesapSilmeTestleri : IDisposable
{
    private readonly TestVeritabani _vt = new();
    public void Dispose() => _vt.Dispose();

    [Fact]
    public async Task KullaniciSilinince_KayitlariDaSilinir_BaskasininkilerKalir()
    {
        var gun = new DateOnly(2026, 12, 21);
        await new YapilacakServisi(_vt.YeniBaglam()).EkleAsync(TestVeritabani.Ali, gun, "Ali'nin işi");
        await new YapilacakServisi(_vt.YeniBaglam()).EkleAsync(TestVeritabani.Ayse, gun, "Ayşe'nin işi");
        await new SuServisi(_vt.YeniBaglam()).BardakEkleAsync(TestVeritabani.Ali, gun);
        await new KitapServisi(_vt.YeniBaglam()).EkleAsync(TestVeritabani.Ali,
            new KitapFormu { Baslik = "Simyacı", SirtRengi = AliskanlikRenkleri.Liste[0].Kod });

        using (var db = _vt.YeniBaglam())
        {
            db.Users.Remove(await db.Users.SingleAsync(u => u.Id == TestVeritabani.Ali));
            await db.SaveChangesAsync();
        }

        using var kontrol = _vt.YeniBaglam();
        Assert.Equal("Ayşe'nin işi", (await kontrol.Gorevler.SingleAsync()).Baslik);
        Assert.Equal(0, await kontrol.SuKayitlari.CountAsync());
        Assert.Equal(0, await kontrol.Kitaplar.CountAsync());
    }
}
