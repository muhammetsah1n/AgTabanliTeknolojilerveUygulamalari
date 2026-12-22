using System.ComponentModel.DataAnnotations;

namespace DijitalAjanda.Web.Models.ViewModels.Hesap;

// Kayıttan sonra e-postaya gelen 6 haneli doğrulama kodu
public class EpostaDogrulaViewModel
{
    [Required(ErrorMessage = "E-posta alanı zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yaz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğrulama kodunu yaz.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod 6 haneli olmalı.")]
    [Display(Name = "Doğrulama kodu")]
    public string Kod { get; set; } = string.Empty;
}
