namespace DijitalAjanda.Web.Models.Api;

// Nager.Date API'sinin (https://date.nager.at/api/v3/PublicHolidays/{yil}/{ulke}) döndürdüğü bir tatil.
// Yalnızca kullanılan alanlar tanımlıdır; JSON alan adları büyük/küçük harf duyarsız eşleşir.
public class NagerTatil
{
    public DateOnly Date { get; set; }

    // Türkçe ad, ör. "Ramazan Bayramı 1. Gün (Tentative Date)"
    public string LocalName { get; set; } = string.Empty;

    // İngilizce ad, ör. "Eid al-Fitr First Day"
    public string Name { get; set; } = string.Empty;

    // false ise yalnızca bazı bölgelerde geçerli bir tatil
    public bool Global { get; set; }

    // Public, Bank, School, Optional...
    public string[]? Types { get; set; }
}

// appsettings.json → "NagerDate"
public class NagerDateAyarlari
{
    public string AdresTabani { get; set; } = "https://date.nager.at/api/v3/";
    public string Ulke { get; set; } = "TR";
    public int ZamanAsimiSaniye { get; set; } = 5;
}
