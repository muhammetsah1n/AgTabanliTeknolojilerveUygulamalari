using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace DijitalAjanda.Web.Services;

// Controller'a eklenince, kullanıcının bir şeyi değiştiren her başarılı isteğinden (POST, PUT, PATCH, DELETE)
// sonra açık olan diğer cihaz ve sekmelerine SignalR ile "Alan değişti" bildirimi gider.
// Örnek: [AnlikGuncelleme(CanliAlanlar.Bugun)] → başka cihazda açık Bugün sayfası kendini yeniler.
// Doğrulama hatası, 4xx/5xx yanıtı ve hata fırlatan istekler bildirilmez.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AnlikGuncellemeAttribute : Attribute, IAsyncActionFilter
{
    // Sayfadaki fetch istekleri kendi SignalR bağlantı numarasını bu başlıkla gönderir (canli.js);
    // böylece değişikliği yapan sekme kendine bildirim almaz
    public const string BaglantiBasligi = "X-Canli-Baglanti";

    public string Alan { get; }

    public AnlikGuncellemeAttribute(string alan)
    {
        Alan = alan;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var sonuc = await next();

        var http = context.HttpContext;
        var hataVar = sonuc.Exception is not null && !sonuc.ExceptionHandled;
        if (!BildirilmeliMi(http.Request.Method, sonuc.ModelState.IsValid, hataVar, DurumKodu(sonuc.Result))) return;

        var kullaniciId = http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (kullaniciId is null) return;

        var baglanti = http.Request.Headers[BaglantiBasligi].ToString();
        try
        {
            var bildirim = http.RequestServices.GetRequiredService<IAnlikBildirimServisi>();
            await bildirim.AjandaDegistiAsync(kullaniciId, Alan, baglanti.Length is > 0 and <= 100 ? baglanti : null);
        }
        catch (Exception ex)
        {
            // Bildirim gönderilemese de kullanıcının yaptığı değişiklik kaydedilmiştir; istek başarısız sayılmaz
            http.RequestServices.GetRequiredService<ILogger<AnlikGuncellemeAttribute>>()
                .LogWarning(ex, "Anlık güncelleme bildirimi gönderilemedi ({Alan}).", Alan);
        }
    }

    public static bool BildirilmeliMi(string yontem, bool modelGecerli, bool hataVar, int? durumKodu)
    {
        var degistirenIstek = HttpMethods.IsPost(yontem) || HttpMethods.IsPut(yontem)
                              || HttpMethods.IsPatch(yontem) || HttpMethods.IsDelete(yontem);
        return degistirenIstek && modelGecerli && !hataVar && (durumKodu is null || durumKodu < 400);
    }

    // View/Redirect gibi sonuçların kodu yoktur (null): 200 ya da 302 demektir
    private static int? DurumKodu(Microsoft.AspNetCore.Mvc.IActionResult? sonuc) =>
        sonuc is IStatusCodeActionResult kodlu ? kodlu.StatusCode : null;
}
