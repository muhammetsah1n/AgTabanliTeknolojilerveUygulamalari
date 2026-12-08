using System.Net.Http.Json;
using System.Text.Json;
using DijitalAjanda.Web.Models.Api;
using DijitalAjanda.Web.Models.ViewModels.Bugun;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DijitalAjanda.Web.Services;

// Resmi tatilleri (dini bayramlar dahil) Nager.Date harici API'sinden alır.
// Her yıl bir kez istenir ve önbellekte tutulur. API'ye ulaşılamazsa sayfa yine açılır:
// sabit tarihli tatiller gösterilir ve kısa bir süre sonra API yeniden denenir.
public class NagerTatilServisi : ITatilServisi
{
    // Tatil listesi yıl içinde neredeyse hiç değişmez
    internal static readonly TimeSpan BasariliOnbellekSuresi = TimeSpan.FromHours(12);

    // API hatasında her sayfa açılışında yeniden beklememek için yedek liste de bir süre tutulur
    internal static readonly TimeSpan YedekOnbellekSuresi = TimeSpan.FromMinutes(10);

    private readonly HttpClient _http;
    private readonly IMemoryCache _onbellek;
    private readonly ILogger<NagerTatilServisi> _logger;
    private readonly string _ulke;

    public NagerTatilServisi(HttpClient http, IMemoryCache onbellek, IOptions<NagerDateAyarlari> ayarlar,
        ILogger<NagerTatilServisi> logger)
    {
        _http = http;
        _onbellek = onbellek;
        _logger = logger;
        _ulke = ayarlar.Value.Ulke;
    }

    public async Task<IReadOnlyDictionary<DateOnly, string>> TatilleriGetirAsync(DateOnly ilk, DateOnly son)
    {
        var sonuc = new Dictionary<DateOnly, string>();
        for (var yil = ilk.Year; yil <= son.Year; yil++)
        {
            foreach (var (tarih, ad) in await YilinTatilleriAsync(yil))
            {
                if (tarih >= ilk && tarih <= son)
                {
                    sonuc[tarih] = ad;
                }
            }
        }
        return sonuc;
    }

    private async Task<IReadOnlyDictionary<DateOnly, string>> YilinTatilleriAsync(int yil)
    {
        var anahtar = $"tatiller:{_ulke}:{yil}";
        if (_onbellek.TryGetValue(anahtar, out IReadOnlyDictionary<DateOnly, string>? kayitli) && kayitli is not null)
        {
            return kayitli;
        }

        IReadOnlyDictionary<DateOnly, string> tatiller;
        TimeSpan sure;
        try
        {
            var liste = await _http.GetFromJsonAsync<List<NagerTatil>>($"PublicHolidays/{yil}/{_ulke}");
            tatiller = TatilDonusturucu.Donustur(liste ?? new());
            if (tatiller.Count == 0)
            {
                throw new InvalidDataException("API boş tatil listesi döndürdü.");
            }
            sure = BasariliOnbellekSuresi;
        }
        catch (Exception hata) when (hata is HttpRequestException or TaskCanceledException or JsonException
                                         or NotSupportedException or InvalidDataException)
        {
            _logger.LogWarning(hata, "Nager.Date API'sinden {Yil} tatilleri alınamadı; sabit tarihli tatiller gösteriliyor.", yil);
            tatiller = TurkceTarih.SabitTatiller(yil);
            sure = YedekOnbellekSuresi;
        }

        _onbellek.Set(anahtar, tatiller, sure);
        return tatiller;
    }
}

// API yanıtını takvimde gösterilecek tarih → ad sözlüğüne çevirir
public static class TatilDonusturucu
{
    // Nager.Date, henüz kesinleşmemiş dini bayram günlerinin adına bu eki koyar
    private const string TahminiEki = "(Tentative Date)";

    public static IReadOnlyDictionary<DateOnly, string> Donustur(IEnumerable<NagerTatil> liste)
    {
        return liste
            // Yalnızca bütün ülkede geçerli resmi tatiller (banka / okul tatilleri ve bölgesel tatiller değil)
            .Where(t => t.Global && (t.Types is null || t.Types.Contains("Public")))
            .Select(t => (t.Date, Ad: AdiTemizle(t)))
            .Where(t => t.Ad.Length > 0)
            // Aynı güne iki tatil düşebilir (ör. 19 Mayıs 2027: Gençlik ve Spor Bayramı ve Kurban Bayramı 4. Gün)
            .GroupBy(t => t.Date)
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => string.Join(" · ", g.Select(t => t.Ad).Distinct()));
    }

    private static string AdiTemizle(NagerTatil tatil)
    {
        var ad = string.IsNullOrWhiteSpace(tatil.LocalName) ? tatil.Name : tatil.LocalName;
        return (ad ?? string.Empty).Replace(TahminiEki, string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
    }
}
