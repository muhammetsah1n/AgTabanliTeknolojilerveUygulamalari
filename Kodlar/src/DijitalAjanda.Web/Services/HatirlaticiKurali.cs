using DijitalAjanda.Web.Models.ViewModels.Bugun;

namespace DijitalAjanda.Web.Services;

// Etkinlik hatırlatıcısının ne zaman gönderileceği ve bildirim metni (birim testleri: HatirlaticiKuraliTestleri).
// Zamanlar etkinliğin girildiği yerel saattir (Etkinlik.Baslangic, "timestamp without time zone").
public static class HatirlaticiKurali
{
    // Sunucu kapalıyken kaçan hatırlatıcı en fazla bu kadar gecikmeyle gönderilir; daha eskisi atlanır
    public static readonly TimeSpan GecikmePayi = TimeSpan.FromMinutes(15);

    public static DateTime Zamani(DateTime baslangic, int dakikaOnce) => baslangic.AddMinutes(-dakikaOnce);

    public static bool GonderilmeliMi(DateTime baslangic, int? dakikaOnce, bool gonderildi, DateTime simdi)
    {
        if (dakikaOnce is not int dk || gonderildi) return false;

        var zamani = Zamani(baslangic, dk);
        return zamani <= simdi && simdi < zamani + GecikmePayi;
    }

    // Veritabanından çekilecek adayların en eski başlangıcı: bundan önce başlayan etkinliğin hatırlatma zamanı
    // da gecikme payının dışında kalır
    public static DateTime EnEskiBaslangic(DateTime simdi) => simdi - GecikmePayi;

    // "15 dakika sonra · 14:30", "yarın · 09:00", "3 gün sonra · 17 Aralık 09:00", "şimdi · 14:30"
    public static string ZamanMetni(DateTime baslangic, DateTime simdi)
    {
        var saat = baslangic.ToString("HH:mm");
        var gunFarki = DateOnly.FromDateTime(baslangic).DayNumber - DateOnly.FromDateTime(simdi).DayNumber;

        if (gunFarki >= 2)
        {
            return $"{gunFarki} gün sonra · {baslangic.Day} {TurkceTarih.Aylar[baslangic.Month - 1]} {saat}";
        }

        var dakika = (int)Math.Ceiling((baslangic - simdi).TotalMinutes);
        if (dakika <= 0) return $"şimdi · {saat}";
        if (dakika < 60) return $"{dakika} dakika sonra · {saat}";
        if (gunFarki == 1) return $"yarın · {saat}";

        var (saatSayisi, kalanDakika) = (dakika / 60, dakika % 60);
        return kalanDakika == 0
            ? $"{saatSayisi} saat sonra · {saat}"
            : $"{saatSayisi} saat {kalanDakika} dakika sonra · {saat}";
    }
}
