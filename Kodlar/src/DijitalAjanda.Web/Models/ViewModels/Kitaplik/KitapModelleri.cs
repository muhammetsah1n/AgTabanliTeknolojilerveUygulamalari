using System.ComponentModel.DataAnnotations;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Models.ViewModels.Aliskanliklar;

namespace DijitalAjanda.Web.Models.ViewModels.Kitaplik;

// Kitap / film ekleme ve düzenleme formu. Sırt rengi alışkanlıklarla aynı 7 renkten seçilir
// (veritabanında açık temadaki renk kodu saklanır, sayfada temaya uyan CSS sınıfı kullanılır).
public class KitapFormu : IValidatableObject
{
    // Boşsa yeni kayıt
    public int? Id { get; set; }

    [Display(Name = "Kitap / film adı")]
    [Required(ErrorMessage = "Kitap ya da film adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Ad en fazla {1} karakter olabilir.")]
    public string Baslik { get; set; } = string.Empty;

    [Display(Name = "Yazar / yönetmen")]
    [StringLength(100, ErrorMessage = "Yazar / yönetmen en fazla {1} karakter olabilir.")]
    public string? YazarYonetmen { get; set; }

    [Display(Name = "Tür")]
    [EnumDataType(typeof(KitapTuru), ErrorMessage = "Kitap ya da film seçin.")]
    public KitapTuru Tur { get; set; } = KitapTuru.Kitap;

    [Display(Name = "Puan (0-5)")]
    [Range(0, 5, ErrorMessage = "Puan 0 ile 5 arasında olmalı.")]
    public int Puan { get; set; }

    [Display(Name = "Sırt rengi")]
    public string SirtRengi { get; set; } = AliskanlikRenkleri.Liste[0].Kod;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!AliskanlikRenkleri.GecerliMi(SirtRengi))
        {
            yield return new ValidationResult("Listeden bir sırt rengi seçin.", new[] { nameof(SirtRengi) });
        }
    }
}

// Raftaki bir kitap ya da film sırtı
public class RafOgesi
{
    public int Id { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string? YazarYonetmen { get; set; }
    public KitapTuru Tur { get; set; }
    public int Puan { get; set; }
    public string RenkSinifi { get; set; } = "renk-is";

    // Üzerine gelince görünen bilgi: "Simyacı – Paulo Coelho · ★★★★"
    public string Ipucu =>
        Baslik + (string.IsNullOrWhiteSpace(YazarYonetmen) ? "" : " – " + YazarYonetmen)
               + (Puan > 0 ? " · " + new string('★', Puan) : "");
}

public class KitaplikViewModel
{
    public List<RafOgesi> Kitaplar { get; set; } = new();
    public List<RafOgesi> Filmler { get; set; } = new();
}
