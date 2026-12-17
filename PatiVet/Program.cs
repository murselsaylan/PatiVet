using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using PatiVet.Data;
using PatiVet.Mcp;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("'DefaultConnection' bağlantı dizesi bulunamadı.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödev gereği admin şifresi "sau" olduğundan parola kuralları gevşetildi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";

    // /api altındaki uçlar HTML giriş sayfasına yönlendirmek yerine 401/403 durum kodu döndürür.
    var redirectToLogin = options.Events.OnRedirectToLogin;
    options.Events.OnRedirectToLogin = context => IsApiRequest(context.Request)
        ? WriteApiProblemAsync(context, StatusCodes.Status401Unauthorized, "Bu işlem için oturum açmalısınız.")
        : redirectToLogin(context);

    var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;
    options.Events.OnRedirectToAccessDenied = context => IsApiRequest(context.Request)
        ? WriteApiProblemAsync(context, StatusCodes.Status403Forbidden, "Bu işlem için yetkiniz bulunmuyor.")
        : redirectToAccessDenied(context);
});

// MCP istemcileri çerez kullanamadığı için /mcp ucu süreli Bearer anahtarıyla korunur (POST /api/auth/token).
// Varsayılan şema Identity çerezi olarak kalır.
builder.Services
    .AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme, options =>
        options.BearerTokenExpiration = TimeSpan.FromHours(8));

// Ortak servis katmanı: MVC, REST API ve MCP araçları aynı iş kurallarını kullanır.
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IVeterinarianQueryService, VeterinarianQueryService>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IPetQueryService, PetQueryService>();

// MCP sunucusu: durumsuz (stateless) modda her istek kendi kimlik doğrulaması ve DI kapsamıyla işlenir.
builder.Services.AddHttpContextAccessor();
builder.Services
    .AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithTools<PatiVetTools>(new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
    {
        // Araç yanıtlarında Türkçe karakterler okunur biçimde yazılır.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    });

builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama (sayı/boş değer) hata mesajlarını Türkçeleştir.
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => $"{field} alanı sayısal bir değer olmalıdır.");
    messages.SetValueMustNotBeNullAccessor(value => "Bu alan zorunludur.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} alanı için geçersiz.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
    messages.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
    messages.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"{field} alanı için girilen değer geçersiz.");
    messages.SetValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
})
.AddJsonOptions(options =>
{
    // Türkçe karakterler JSON yanıtlarında \u0131 gibi kaçış dizileri yerine okunur biçimde yazılır.
    options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
});

var app = builder.Build();

await DbSeeder.SeedAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Sunucu makinesinin kültüründen bağımsız olarak tr-TR kullan (ondalık ayırıcı virgül, ör. 750,50).
var turkishCulture = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkishCulture),
    SupportedCultures = new List<CultureInfo> { turkishCulture },
    SupportedUICultures = new List<CultureInfo> { turkishCulture }
});

app.UseHttpsRedirection();

// Çalışma zamanında yüklenen dosyalar (wwwroot/uploads) derleme anında bilinmediği için
// MapStaticAssets tarafından sunulmaz; bunlar için klasik statik dosya ara katmanı kullanılır.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Araçlar yalnızca üyenin kendi verileriyle çalıştığı için uç, Uye rolündeki Bearer anahtarı sahiplerine açıktır.
app.MapMcp("/mcp").RequireAuthorization(new AuthorizeAttribute
{
    AuthenticationSchemes = IdentityConstants.BearerScheme,
    Roles = AppRoles.Member
});

app.Run();

static bool IsApiRequest(HttpRequest request) => request.Path.StartsWithSegments("/api");

static Task WriteApiProblemAsync(RedirectContext<CookieAuthenticationOptions> context, int statusCode, string detail)
{
    context.Response.StatusCode = statusCode;
    return context.Response.WriteAsJsonAsync(
        new ProblemDetails
        {
            Status = statusCode,
            Title = statusCode == StatusCodes.Status401Unauthorized ? "Oturum gerekli" : "Erişim reddedildi",
            Detail = detail
        },
        options: null,
        contentType: "application/problem+json");
}
