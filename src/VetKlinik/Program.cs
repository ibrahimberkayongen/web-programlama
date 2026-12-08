using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using VetKlinik.Auth;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<Kullanici, IdentityRole>(o =>
    {
        // Ödev şartı: admin parolası "sau". Üye kayıtlarında en az 6 karakter
        // KayitViewModel tarafından ayrıca zorunlu tutulur.
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequiredUniqueChars = 1;
        o.User.RequireUniqueEmail = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.LogoutPath = "/Hesap/Cikis";
    o.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    ApiCookieOlaylari.Uygula(o.Events);
});

// Spec §5: varsayılan şema bir policy scheme. /api'de Bearer varsa MCP anahtarı, diğer her durumda
// Identity cookie'si. /mcp ise YalnizcaMcpAnahtari politikasıyla yalnızca anahtar şemasını kabul eder.
builder.Services.AddAuthentication(o =>
    {
        o.DefaultScheme = McpAnahtarSemasi.CookieVeyaAnahtar;
        o.DefaultAuthenticateScheme = McpAnahtarSemasi.CookieVeyaAnahtar;
        o.DefaultChallengeScheme = McpAnahtarSemasi.CookieVeyaAnahtar;
        o.DefaultForbidScheme = McpAnahtarSemasi.CookieVeyaAnahtar;
    })
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarHandler>(McpAnahtarSemasi.Ad, null)
    .AddPolicyScheme(McpAnahtarSemasi.CookieVeyaAnahtar, "Cookie ya da MCP anahtarı",
        o => o.ForwardDefaultSelector = McpAnahtarSemasi.Sec);

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(McpAnahtarSemasi.Politika, p => p
        .AddAuthenticationSchemes(McpAnahtarSemasi.Ad)
        .RequireAuthenticatedUser());

builder.Services.AddControllersWithViews(o =>
{
    // Model bağlama hataları (ör. sayı alanına harf yazılması) varsayılan olarak İngilizce gelir.
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(alan => $"{alan} alanı zorunludur.");
    m.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
    m.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"\"{deger}\" değeri {alan} için geçerli değil.");
    m.SetValueIsInvalidAccessor(deger => $"\"{deger}\" değeri geçerli değil.");
    m.SetUnknownValueIsInvalidAccessor(alan => $"{alan} için girilen değer geçerli değil.");
    m.SetValueMustBeANumberAccessor(alan => $"{alan} alanı bir sayı olmalıdır.");
}).AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// API hataları ProblemDetails (RFC 9457). Başlıklar Türkçe; ayrıntı servisin mesajıdır.
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = c =>
    c.ProblemDetails.Title = c.ProblemDetails.Status switch
    {
        400 => "Geçersiz istek",
        401 => "Giriş yapılmamış",
        403 => "Yetkisiz",
        404 => "Bulunamadı",
        409 => "Çakışma",
        _ => c.ProblemDetails.Title
    });

// .NET 10 yerleşik OpenAPI belgesi; yalnızca /api uçları girer (MVC sayfaları hariç).
builder.Services.AddOpenApi(o =>
{
    o.ShouldInclude = d => d.RelativePath?.StartsWith("api/") == true;
    // Scalar'da "Bearer" kutusu: MCP Anahtarlarım sayfasındaki vk_… anahtarı girilir.
    // Cookie ile gelen /api POST'ları antiforgery başlığı ister, Bearer istemez (bkz. ApiAntiforgery).
    o.AddDocumentTransformer((doc, _, _) =>
    {
        doc.AddComponent("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "MCP Anahtarlarım sayfasında oluşturulan vk_… anahtarı."
        });
        doc.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] }];
        return Task.CompletedTask;
    });
});

builder.Services.AddScoped<KullaniciBaglamiSaglayici>();
builder.Services.AddScoped<HizmetService>();
builder.Services.AddScoped<UzmanlikService>();
builder.Services.AddScoped<CalismaSaatiService>();
builder.Services.AddScoped<VeterinerService>();
builder.Services.AddScoped<MusaitlikService>();
builder.Services.AddScoped<FotografService>();
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<AsiService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<RaporService>();
builder.Services.AddScoped<McpAnahtariService>();

// Spec §7: MCP sunucusu aynı uygulamada, Streamable HTTP taşımasıyla /mcp'de.
// Araçlar Mcp/ altındaki [McpServerToolType] sınıflarından bulunur.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<McpKullanici>();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

var app = builder.Build();

await SeedData.CalistirAsync(app.Services);

// Sunum için örnek veri; yalnızca Development'ta ve yalnızca bir kez (bkz. DemoVerisi).
if (app.Environment.IsDevelopment())
    await DemoVerisi.CalistirAsync(app.Services);

var tr = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(tr),
    SupportedCultures = [tr],
    SupportedUICultures = [tr]
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// NotFound()/Forbid() gibi gövdesiz durum kodları için Türkçe durum sayfası.
// /api ve /mcp: gövdesiz 4xx (401, 404...) → ProblemDetails JSON. Diğer yollar: Türkçe durum sayfası.
static bool JsonYolu(HttpContext c) =>
    c.Request.Path.StartsWithSegments("/api") || c.Request.Path.StartsWithSegments("/mcp");
app.UseWhen(JsonYolu, api => api.UseStatusCodePages());
app.UseWhen(c => !JsonYolu(c), mvc => mvc.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}"));

app.UseHttpsRedirection();
// MapStaticAssets yalnızca derleme anında bilinen dosyaları sunar;
// çalışma anında yüklenen fotoğraflar (wwwroot/uploads) için UseStaticFiles gerekir.
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.Use(ApiAntiforgery.Denetle);
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();               // /openapi/v1.json
    app.MapScalarApiReference();    // /scalar
}

app.MapMcp("/mcp").RequireAuthorization(McpAnahtarSemasi.Politika);

app.MapStaticAssets();
app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
