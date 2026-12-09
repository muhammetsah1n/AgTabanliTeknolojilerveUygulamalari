using System.ComponentModel.DataAnnotations;
using DijitalAjanda.Web.Models.Entities;

namespace DijitalAjanda.Web.Models.ViewModels.Destek;

// Bize ulaşın formu; kaydedilen mesajlar 8. haftada Yönetim panelinde okunur
public class IletisimFormu
{
    public const int MesajEnAz = 10;
    public const int MesajEnFazla = 2000;

    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Ad soyad 2–100 karakter olmalı.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    [StringLength(256, ErrorMessage = "E-posta en fazla 256 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [EnumDataType(typeof(MesajKonusu), ErrorMessage = "Bir konu seç.")]
    [Display(Name = "Konu")]
    public MesajKonusu Konu { get; set; } = MesajKonusu.Oneri;

    [Required(ErrorMessage = "Mesaj alanı zorunludur.")]
    [StringLength(MesajEnFazla, MinimumLength = MesajEnAz, ErrorMessage = "Mesaj 10–2000 karakter olmalı.")]
    [Display(Name = "Mesaj")]
    public string Mesaj { get; set; } = string.Empty;

    // Bot tuzağı: kullanıcıya görünmeyen bu alanı yalnızca otomatik form dolduran botlar doldurur
    public string? WebSitesi { get; set; }

    public bool BotMu => !string.IsNullOrWhiteSpace(WebSitesi);

    public static readonly (MesajKonusu Konu, string Ad, string Ikon)[] Konular =
    {
        (MesajKonusu.Oneri, "Öneri", "bi-lightbulb"),
        (MesajKonusu.Hata, "Hata bildirimi", "bi-bug"),
        (MesajKonusu.Diger, "Diğer", "bi-chat-dots")
    };
}
