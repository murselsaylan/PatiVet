using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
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
});

// Ortak servis katmanı: MVC, REST API ve MCP araçları aynı iş kurallarını kullanır.
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama (sayı/boş değer) hata mesajlarını Türkçeleştir.
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => $"{field} alanı sayısal bir değer olmalıdır.");
    messages.SetValueMustNotBeNullAccessor(value => "Bu alan zorunludur.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} alanı için geçersiz.");
    messages.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
    messages.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
    messages.SetUnknownValueIsInvalidAccessor(field => $"{field} alanı için girilen değer geçersiz.");
    messages.SetValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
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

app.Run();
