using System.ComponentModel.DataAnnotations;
using DijitalAjanda.Web.Models.Entities;

namespace DijitalAjanda.Web.Models.ViewModels.Yonetim;

// Yönetici paneli Özet sekmesindeki kartlar (sayılar tüm kullanıcılar içindir)
public class YonetimOzeti
{
    public int KullaniciSayisi { get; set; }
    public int AktifKullaniciSayisi { get; set; }
    public int GorevSayisi { get; set; }
    public int EtkinlikSayisi { get; set; }
    public int NotSayisi { get; set; }
    public int AliskanlikSayisi { get; set; }
    public int OkunmamisMesajSayisi { get; set; }
}

public enum KullaniciDurumFiltresi
{
    Tumu = 0,
    Aktif = 1,
    Pasif = 2,
    Admin = 3
}

public class KullaniciSatiri
{
    public string Id { get; set; } = string.Empty;
    public string AdSoyad { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime KayitTarihi { get; set; }
    public DateTime? SonGirisTarihi { get; set; }
    public bool AktifMi { get; set; }
    public bool AdminMi { get; set; }
    // Kayıt olup e-postasına gelen kodu henüz girmemiş hesaplar giriş yapamaz
    public bool EpostaDogrulandiMi { get; set; }
}

public enum MesajFiltresi
{
    Tumu = 0,
    Okunmamis = 1,
    Okunmus = 2
}

// Sayfalı liste: Sayfa 1'den başlar; istenen sayfa sınırların dışındaysa en yakın geçerli sayfaya çekilir
public class SayfaliListe<T>
{
    public IReadOnlyList<T> Ogeler { get; }
    public int Sayfa { get; }
    public int SayfaBoyutu { get; }
    public int ToplamKayit { get; }

    public int SayfaSayisi => Math.Max(1, (int)Math.Ceiling(ToplamKayit / (double)SayfaBoyutu));
    public bool OncekiVar => Sayfa > 1;
    public bool SonrakiVar => Sayfa < SayfaSayisi;

    public SayfaliListe(IReadOnlyList<T> ogeler, int sayfa, int sayfaBoyutu, int toplamKayit)
    {
        Ogeler = ogeler;
        Sayfa = sayfa;
        SayfaBoyutu = sayfaBoyutu;
        ToplamKayit = toplamKayit;
    }

    // Veritabanından kaç kayıt atlanacağını hesaplamak için geçerli sayfa numarası
    public static int GecerliSayfa(int istenen, int sayfaBoyutu, int toplamKayit)
    {
        var sayfaSayisi = Math.Max(1, (int)Math.Ceiling(toplamKayit / (double)sayfaBoyutu));
        return Math.Clamp(istenen, 1, sayfaSayisi);
    }
}

// Kullanıcı ve mesaj işlemlerinin sonucu; Mesaj panelde bilgi/uyarı satırı olarak gösterilir
public record IslemSonucu(bool Basarili, string Mesaj)
{
    public static IslemSonucu Tamam(string mesaj) => new(true, mesaj);
    public static IslemSonucu Hata(string mesaj) => new(false, mesaj);
}

// SSS yönetimi: yeni soru ve soru düzenleme formu
public class SoruFormu
{
    public const int SoruEnFazla = 250;
    public const int CevapEnFazla = 2000;

    [Display(Name = "Soru")]
    [Required(ErrorMessage = "Soruyu yazın.")]
    [StringLength(SoruEnFazla, MinimumLength = 5, ErrorMessage = "Soru {2}–{1} karakter olmalı.")]
    public string Soru { get; set; } = string.Empty;

    [Display(Name = "Cevap")]
    [Required(ErrorMessage = "Cevabı yazın.")]
    [StringLength(CevapEnFazla, MinimumLength = 5, ErrorMessage = "Cevap {2}–{1} karakter olmalı.")]
    public string Cevap { get; set; } = string.Empty;

    [Display(Name = "Sıra")]
    [Required(ErrorMessage = "Sırayı yazın.")]
    [Range(1, 999, ErrorMessage = "Sıra {1} ile {2} arasında olmalı.")]
    public int? Sira { get; set; }

    public static SoruFormu Olustur(SikcaSorulanSoru soru) => new()
    {
        Soru = soru.Soru,
        Cevap = soru.Cevap,
        Sira = soru.Sira
    };
}
