using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Auth;
using VetKlinik.Data;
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
});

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

var app = builder.Build();

await SeedData.CalistirAsync(app.Services);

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
app.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}");

app.UseHttpsRedirection();
// MapStaticAssets yalnızca derleme anında bilinen dosyaları sunar;
// çalışma anında yüklenen fotoğraflar (wwwroot/uploads) için UseStaticFiles gerekir.
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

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
