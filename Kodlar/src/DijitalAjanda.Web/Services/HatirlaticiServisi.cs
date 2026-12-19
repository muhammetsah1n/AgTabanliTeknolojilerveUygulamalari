using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Hubs;
using DijitalAjanda.Web.Models.ViewModels.Bugun;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DijitalAjanda.Web.Services;

public class HatirlaticiAyarlari
{
    // Etkinlik saatleri bu saat dilimine göre girilir; sunucu başka bir dilimde çalışsa da hatırlatıcı doğru saatte gider
    public string SaatDilimi { get; set; } = "Europe/Istanbul";

    public int KontrolAraligiSaniye { get; set; } = 30;
}

// Arka planda çalışan hatırlatıcı: belirli aralıklarla hatırlatma zamanı gelen etkinlikleri bulur ve
// sahibinin açık bütün cihazlarına SignalR ile bildirim gönderir (tarayıcıda canli.js gösterir).
// Her hatırlatıcı bir kez gönderilir (Etkinlik.HatirlaticiGonderildi).
public class HatirlaticiServisi : BackgroundService
{
    private readonly IServiceScopeFactory _kapsamFabrikasi;
    private readonly IAnlikBildirimServisi _bildirim;
    private readonly TimeProvider _zaman;
    private readonly ILogger<HatirlaticiServisi> _logger;
    private readonly TimeSpan _aralik;
    private readonly TimeZoneInfo _saatDilimi;

    public HatirlaticiServisi(IServiceScopeFactory kapsamFabrikasi, IAnlikBildirimServisi bildirim,
        IOptions<HatirlaticiAyarlari> ayarlar, TimeProvider zaman, ILogger<HatirlaticiServisi> logger)
    {
        _kapsamFabrikasi = kapsamFabrikasi;
        _bildirim = bildirim;
        _zaman = zaman;
        _logger = logger;
        _aralik = TimeSpan.FromSeconds(Math.Max(5, ayarlar.Value.KontrolAraligiSaniye));
        _saatDilimi = SaatDilimiBul(ayarlar.Value.SaatDilimi, logger);
    }

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        using var zamanlayici = new PeriodicTimer(_aralik, _zaman);
        try
        {
            do
            {
                try
                {
                    await KontrolEtAsync(iptal);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Veritabanı geçici olarak ulaşılamazsa bir sonraki turda yeniden denenir
                    _logger.LogError(ex, "Hatırlatıcılar kontrol edilemedi.");
                }
            }
            while (await zamanlayici.WaitForNextTickAsync(iptal));
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            // Uygulama kapanıyor
        }
    }

    // Zamanı gelen hatırlatıcıları gönderir; gönderilen sayısını döndürür
    public async Task<int> KontrolEtAsync(CancellationToken iptal = default)
    {
        var simdi = YerelSimdi();
        var enEski = HatirlaticiKurali.EnEskiBaslangic(simdi);

        using var kapsam = _kapsamFabrikasi.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<AjandaDbContext>();

        var adaylar = await db.Etkinlikler
            .Where(e => e.HatirlaticiDk != null && !e.HatirlaticiGonderildi && e.Baslangic >= enEski)
            .ToListAsync(iptal);

        var gonderilecekler = adaylar
            .Where(e => HatirlaticiKurali.GonderilmeliMi(e.Baslangic, e.HatirlaticiDk, e.HatirlaticiGonderildi, simdi))
            .ToList();
        if (gonderilecekler.Count == 0) return 0;

        // Önce "gönderildi" olarak işaretlenir: bildirim yolda kaybolsa bile aynı hatırlatıcı tekrar tekrar gitmez
        foreach (var etkinlik in gonderilecekler)
        {
            etkinlik.HatirlaticiGonderildi = true;
        }
        await db.SaveChangesAsync(iptal);

        foreach (var etkinlik in gonderilecekler)
        {
            var bildirim = new HatirlaticiBildirimi(
                etkinlik.Id,
                etkinlik.Baslik,
                HatirlaticiKurali.ZamanMetni(etkinlik.Baslangic, simdi),
                $"/Bugun?tarih={TurkceTarih.Iso(DateOnly.FromDateTime(etkinlik.Baslangic))}");
            await _bildirim.HatirlaticiGonderAsync(etkinlik.KullaniciId, bildirim);
        }

        _logger.LogInformation("{Sayi} etkinlik hatırlatıcısı gönderildi.", gonderilecekler.Count);
        return gonderilecekler.Count;
    }

    private DateTime YerelSimdi() =>
        TimeZoneInfo.ConvertTimeFromUtc(_zaman.GetUtcNow().UtcDateTime, _saatDilimi);

    private static TimeZoneInfo SaatDilimiBul(string kimlik, ILogger logger)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(kimlik);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            logger.LogWarning("{SaatDilimi} saat dilimi bulunamadı; sunucunun yerel saati kullanılacak.", kimlik);
            return TimeZoneInfo.Local;
        }
    }
}
