using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using VetKlinik.Web.Data;
using VetKlinik.Web.Guvenlik;
using VetKlinik.Web.Mcp;
using VetKlinik.Web.Services;

// Formlardaki ondalık sayılar (4.2 gibi) tarayıcıdan nokta ile gelir.
// Sunucunun bunları doğru okuması için sabit (invariant) kültür kullanılır.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews()
    // API'de enum'lar sayi yerine metin olarak doner: "Durum": "Bekliyor"
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<KlinikDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Varsayilan") ?? "Data Source=vetklinik.db"));

// Is kurallari servis katmani (web ve ileride MCP ayni servisi kullanir)
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IAsiServisi, AsiServisi>();

// Identity: kullanici, sifre ve rol yonetimi. Odevdeki admin sifresi "sau" oldugu icin sifre kurallari gevsetildi.
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<KlinikDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // API istekleri giris sayfasina yonlendirilmez, dogru HTTP kodu doner:
    // giris yapilmamis -> 401, yetki yok -> 403
    options.Events.OnRedirectToLogin = context =>
    {
        if (ApiIstegiMi(context.Request)) context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (ApiIstegiMi(context.Request)) context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

static bool ApiIstegiMi(HttpRequest istek) =>
    istek.Path.StartsWithSegments("/api") || istek.Path.StartsWithSegments("/mcp");

// Kimlik dogrulama: tarayici cerez ile, API/MCP istemcileri "Authorization: Bearer vk_..." ile gelir.
// Karma sema, istekte Bearer basligi varsa API anahtarina, yoksa Identity cerezine yonlendirir.
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = ApiAnahtariYardimci.KarmaSema;
        options.DefaultChallengeScheme = ApiAnahtariYardimci.KarmaSema;
        options.DefaultForbidScheme = ApiAnahtariYardimci.KarmaSema;
    })
    .AddScheme<AuthenticationSchemeOptions, ApiAnahtariHandler>(ApiAnahtariYardimci.Sema, null)
    .AddPolicyScheme(ApiAnahtariYardimci.KarmaSema, "Çerez veya API anahtarı", options =>
    {
        options.ForwardDefaultSelector = context =>
            context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? ApiAnahtariYardimci.Sema
                : IdentityConstants.ApplicationScheme;
    });

// MCP sunucusu (Model Context Protocol): /mcp adresinde HTTP uzerinden calisir.
// Araclar Mcp/VetKlinikAraclari.cs icindedir ve web ile ayni servis katmanini kullanir.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .AddAuthorizationFilters()
    .WithTools<VetKlinikAraclari>(new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
    {
        Converters = { new JsonStringEnumConverter() }
    });

var app = builder.Build();

// Uygulama acilirken once bekleyen migration'lar uygulanir (veritabani yoksa olusturulur, seed verisi eklenir),
// sonra roller ve admin hesabi olusturulur (zaten varsa dokunmaz). Boylece repo temiz indirilip
// "dotnet run" ile calistirilabilir.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<KlinikDbContext>().Database.MigrateAsync();
    await IdentitySeed.BaslatAsync(scope.ServiceProvider);
}

// Hata sayfalari yalnizca tarayici (MVC) istekleri icindir; /api ve /mcp istemcileri
// HTML yerine kendi JSON/durum kodu cevabini almaya devam eder.
// Gelistirme ortaminda ayrintili hata sayfasi (DeveloperExceptionPage) gorunur.
if (!app.Environment.IsDevelopment())
{
    app.UseWhen(ctx => !ApiIstegiMi(ctx.Request), dal => dal.UseExceptionHandler("/Home/Hata"));
}
app.UseWhen(ctx => !ApiIstegiMi(ctx.Request), dal => dal.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// MCP ucu yalnizca giris yapmis (cerez ya da API anahtari) kullanicilara aciktir
app.MapMcp("/mcp").RequireAuthorization();

app.Run();                              