using System.ComponentModel.DataAnnotations;

namespace DijitalAjanda.Web.Models.ViewModels.Hesap;

// Hesabım sayfası: profil, şifre değiştirme ve hesap silme formları tek sayfada.
// Her form kendi önekiyle (Profil., Sifre., Silme.) gönderilir; hatalar yalnızca ilgili kartta görünür.
public class HesabimSayfasi
{
    public string Email { get; set; } = string.Empty;
    public DateTime KayitTarihi { get; set; }
    public DateTime? SonGirisTarihi { get; set; }
    public bool AdminMi { get; set; }

    // Hesap silinirse kaybolacak kayıtların sayısı
    public HesapVerisiSayilari Sayilar { get; set; } = new();

    public ProfilFormu Profil { get; set; } = new();
    public SifreDegistirFormu Sifre { get; set; } = new();
    public HesapSilFormu Silme { get; set; } = new();
}

public class HesapVerisiSayilari
{
    public int Not { get; set; }
    public int Gorev { get; set; }
    public int Etkinlik { get; set; }
    public int Aliskanlik { get; set; }
    public int Kitap { get; set; }
    public int Sticker { get; set; }

    public int Toplam => Not + Gorev + Etkinlik + Aliskanlik + Kitap + Sticker;
}

public class ProfilFormu
{
    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2–100 karakter olmalı.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;
}

public class SifreDegistirFormu
{
    [Required(ErrorMessage = "Mevcut şifreni yaz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string MevcutSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre alanı zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Yeni şifre en az 6 karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string YeniSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifreyi tekrar yaz.")]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler aynı değil.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string YeniSifreTekrar { get; set; } = string.Empty;
}

public class HesapSilFormu
{
    [Required(ErrorMessage = "Hesabını silmek için şifreni yaz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    // Onay kutusu işaretlenmeden hesap silinmez
    [Range(typeof(bool), "true", "true", ErrorMessage = "Silmeyi onaylamak için kutuyu işaretle.")]
    [Display(Name = "Hesabımın ve bütün kayıtlarımın kalıcı olarak silineceğini anlıyorum.")]
    public bool Onay { get; set; }
}
