using System.Threading.RateLimiting;
using DijitalAjanda.Web.Data;
using DijitalAjanda.Web.Hubs;
using DijitalAjanda.Web.Models.Api;
using DijitalAjanda.Web.Models.Entities;
using DijitalAjanda.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Yayında (Render) uygulamanın dinleyeceği port PORT ortam değişkeniyle verilir
if (builder.Configuration["PORT"] is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Bağlantı dizesi depoda değil, user-secrets / ortam değişkeninde tutulur (yayında DATABASE_URL)
var baglanti = BaglantiDizesi.Bul(builder.Configuration)
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection ya da DATABASE_URL ayarlanmadı. README.md'deki kurulum adımlarına bakın.");

builder.Services.AddDbContext<AjandaDbContext>(options => options.UseNpgsql(baglanti));

// Oturum çerezlerini ve form belirteçlerini imzalayan anahtarlar veritabanında tutulur. Diskte tutulsaydı
// sunucu her yeniden başladığında (Render'da her yayında) bütün kullanıcıların oturumu kapanırdı.
builder.Services.AddDataProtection()
    .SetApplicationName("DijitalAjanda")
    .PersistKeysToDbContext<AjandaDbContext>();

// Render, HTTPS bağlantısını kendi vekil sunucusunda karşılayıp isteği uygulamaya HTTP ile iletir. Asıl protokol
// ve ziyaretçinin IP adresi X-Forwarded-* başlıklarından okunur (güvenli çerezler, yönlendirmeler ve IP başına hız sınırı için).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Vekil sunucunun adresi önceden bilinmez; yalnızca son vekilin eklediği değer kullanılır (ForwardLimit = 1)
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services
    .AddIdentity<Kullanici, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

        // Şifre sıfırlama ve e-posta doğrulama için e-postaya 6 haneli kod üreten sağlayıcı
        options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultEmailProvider;
        options.Tokens.EmailConfirmationTokenProvider = TokenOptions.DefaultEmailProvider;

        // E-posta adresi doğrulanmayan hesap giriş yapamaz (var olmayan adreslerle hesap açılmasın)
        options.SignIn.RequireConfirmedEmail = true;
    })
    .AddEntityFrameworkStores<AjandaDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;

    // Web API isteklerinde giriş sayfasına yönlendirmek yerine 401 / 403 döner
    options.Events.OnRedirectToLogin = context => ApiYanitiVeyaYonlendir(context, StatusCodes.Status401Unauthorized);
    options.Events.OnRedirectToAccessDenied = context => ApiYanitiVeyaYonlendir(context, StatusCodes.Status403Forbidden);
});

// Form koruma (CSRF) çerezi, giriş çerezi gibi HTTPS üzerinden gelen isteklerde yalnızca HTTPS ile gönderilir
builder.Services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

builder.Services.AddScoped<IEpostaGonderici, SmtpEpostaGonderici>();
builder.Services.AddScoped<IBugunServisi, BugunServisi>();
builder.Services.AddScoped<IMaddeServisi, MaddeServisi>();
builder.Services.AddScoped<IYapilacakServisi, YapilacakServisi>();
builder.Services.AddScoped<IAliskanlikServisi, AliskanlikServisi>();
builder.Services.AddScoped<ISuServisi, SuServisi>();
builder.Services.AddScoped<IKitapServisi, KitapServisi>();
builder.Services.AddSingleton<IGorselDeposu, GorselDeposu>();
builder.Services.AddScoped<IStickerServisi, StickerServisi>();
builder.Services.AddScoped<IDestekServisi, DestekServisi>();
builder.Services.AddScoped<IYonetimServisi, YonetimServisi>();

// Açık oturumlar hesabı dakikada bir yeniden doğrular (varsayılan 30 dakika): yönetici bir kullanıcıyı
// pasifleştirince oturumu kapanır, rolünü değiştirince oturum yeni rolü alır
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));

// SignalR: aynı hesabın açık olduğu cihazlara anlık güncelleme ve etkinlik hatırlatıcıları (Hubs/AjandaHub.cs)
builder.Services.AddSignalR();
builder.Services.AddSingleton<IAnlikBildirimServisi, AnlikBildirimServisi>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<HatirlaticiAyarlari>(builder.Configuration.GetSection("Hatirlatici"));
builder.Services.AddHostedService<HatirlaticiServisi>();

// Resmi tatiller: Nager.Date harici API'si (yıllık liste önbellekte tutulur)
builder.Services.AddMemoryCache();
builder.Services.Configure<NagerDateAyarlari>(builder.Configuration.GetSection("NagerDate"));
builder.Services.AddHttpClient<ITatilServisi, NagerTatilServisi>((sp, istemci) =>
{
    var ayarlar = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<NagerDateAyarlari>>().Value;
    istemci.BaseAddress = new Uri(ayarlar.AdresTabani);
    // API yavaşsa Bugün sayfası beklemez; yedek tatil listesi gösterilir
    istemci.Timeout = TimeSpan.FromSeconds(ayarlar.ZamanAsimiSaniye);
});

// Bize ulaşın formu: aynı IP adresinden 10 dakikada en fazla 5 mesaj (fazlası 429 sayfasına düşer)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(HizSinirlari.Iletisim, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(10),
            QueueLimit = 0
        }));
    // E-postaya kod gönderme ve kod deneme sınırları (spam ve kod tahmini için)
    options.AddPolicy(HizSinirlari.KodGonderme, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    options.AddPolicy(HizSinirlari.KodDenemesi, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
});

builder.Services.AddControllersWithViews(options => TurkceDogrulamaMesajlari(options.ModelBindingMessageProvider))
    // Hatalı JSON'da iç hata metni yerine yukarıdaki Türkçe mesajlar gösterilir
    .AddJsonOptions(options => options.AllowInputFormatterExceptionMessages = false)
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ApiDogrulamaYaniti);

// Yapılacaklar Web API'sinin belgesi: /swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Dijital Ajanda API",
        Version = "v1",
        Description = "Bugün sayfasındaki yapılacak maddeleri için REST API. " +
                      "İstekler oturum çerezi ile yetkilendirilir: önce uygulamada giriş yapın, sonra bu sayfadan deneyin."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{typeof(Program).Assembly.GetName().Name}.xml"));
});

var app = builder.Build();

app.UseForwardedHeaders();

await VeriTohumlayici.CalistirAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "Dijital Ajanda API");
}

// 404, 403 gibi durum kodlarında da tasarımdaki hata sayfası gösterilir (API istekleri JSON almaya devam eder)
app.UseWhen(
    context => !ApiIstegi(context.Request),
    sayfalar => sayfalar.UseStatusCodePagesWithReExecute("/Home/Error", "?kod={0}"));

app.UseHttpsRedirection();

// Kullanıcıların yüklediği sticker görselleri (wwwroot/uploads). MapStaticAssets yalnızca derleme anında var olan
// dosyaları sunduğu için bu klasör ayrıca sunulur. "nosniff": tarayıcı dosyayı uzantısından başka bir türde yorumlamaz.
var yuklemeKlasoru = Path.Combine(app.Environment.WebRootPath, "uploads");
Directory.CreateDirectory(yuklemeKlasoru);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(yuklemeKlasoru),
    RequestPath = "/uploads",
    OnPrepareResponse = context => context.Context.Response.Headers.XContentTypeOptions = "nosniff"
});

app.UseRouting();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<AjandaHub>(AjandaHub.Adres);

app.Run();

// Web API ve SignalR istekleri: oturum yoksa giriş sayfasına yönlendirilmez, 401 döner; hata sayfası gösterilmez
static bool ApiIstegi(HttpRequest istek) => istek.Path.StartsWithSegments("/api") || istek.Path.StartsWithSegments("/hub");

static Task ApiYanitiVeyaYonlendir(Microsoft.AspNetCore.Authentication.RedirectContext<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions> context, int durumKodu)
{
    if (ApiIstegi(context.Request))
    {
        context.Response.StatusCode = durumKodu;
    }
    else
    {
        context.Response.Redirect(context.RedirectUri);
    }
    return Task.CompletedTask;
}

// Web API doğrulama hatası yanıtı (400, application/problem+json).
// Okunamayan JSON alanları ("$.tarih") alan adıyla ve Türkçe mesajla bildirilir; JSON okunamadığı için
// gövdenin "boş" sayılmasından doğan ikinci hata gösterilmez.
static Microsoft.AspNetCore.Mvc.IActionResult ApiDogrulamaYaniti(Microsoft.AspNetCore.Mvc.ActionContext context)
{
    const string OkunamadiMesaji = "Değer okunamadı; JSON biçimini ve alanın türünü kontrol edin.";
    var parametreler = context.ActionDescriptor.Parameters.Select(p => p.Name).ToHashSet();
    var jsonHatasiVar = context.ModelState.Keys.Any(k => k.StartsWith('$'));
    var hatalar = new Dictionary<string, string[]>();

    foreach (var (anahtar, kayit) in context.ModelState)
    {
        if (kayit.Errors.Count == 0) continue;

        if (anahtar.StartsWith('$'))
        {
            var alan = anahtar.TrimStart('$', '.');
            hatalar[alan.Length == 0 ? "govde" : alan] = new[] { OkunamadiMesaji };
        }
        else if (!(jsonHatasiVar && parametreler.Contains(anahtar)))
        {
            hatalar[anahtar] = kayit.Errors
                .Select(h => string.IsNullOrEmpty(h.ErrorMessage) ? OkunamadiMesaji : h.ErrorMessage)
                .ToArray();
        }
    }

    var sorun = new Microsoft.AspNetCore.Mvc.ValidationProblemDetails(hatalar)
    {
        Title = "Gönderilen bilgiler geçersiz.",
        Status = StatusCodes.Status400BadRequest,
        Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1"
    };
    sorun.Extensions["traceId"] = System.Diagnostics.Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;
    return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(sorun) { ContentTypes = { "application/problem+json" } };
}

// Model bağlama hatalarının (ör. geçersiz tarih ya da sayı) Türkçe mesajları
static void TurkceDogrulamaMesajlari(Microsoft.AspNetCore.Mvc.ModelBinding.Metadata.DefaultModelBindingMessageProvider m)
{
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçerli değil.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçerli değil.");
    m.SetValueIsInvalidAccessor(deger => $"'{deger}' geçerli bir değer değil.");
    m.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalı.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Değer bir sayı olmalı.");
    m.SetValueMustNotBeNullAccessor(deger => $"'{deger}' değeri boş olamaz.");
    m.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı gerekli.");
    m.SetMissingKeyOrValueAccessor(() => "Değer gerekli.");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
}
