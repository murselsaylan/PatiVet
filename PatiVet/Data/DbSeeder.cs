using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var config = sp.GetRequiredService<IConfiguration>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await db.Database.MigrateAsync();

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Veterinarian, AppRoles.Member })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var adminEmail = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await EnsureUserAsync(userManager, logger, adminEmail, adminPassword, "Sistem", "Yöneticisi", AppRoles.Admin);
        }
        else
        {
            logger.LogWarning("Seed:AdminEmail / Seed:AdminPassword ayarlanmadığı için admin kullanıcısı oluşturulmadı.");
        }

        if (await db.Clinics.AnyAsync())
            return;

        var clinic = new Clinic
        {
            Name = "PatiVet Veteriner Kliniği",
            Address = "Sakarya Üniversitesi Esentepe Kampüsü, Serdivan / Sakarya",
            Phone = "0264 000 00 00",
            Email = "info@pativet.local",
            Description = "Kedi, köpek ve egzotik hayvanlar için muayene, aşı ve bakım hizmetleri.",
            OpeningTime = new TimeOnly(9, 0),
            ClosingTime = new TimeOnly(18, 0)
        };

        var services_ = new List<ClinicService>
        {
            new() { Clinic = clinic, Name = "Genel Muayene", DurationMinutes = 30, Price = 750, Description = "Rutin sağlık kontrolü." },
            new() { Clinic = clinic, Name = "Aşı Uygulaması", DurationMinutes = 20, Price = 500, Description = "Karma, kuduz ve iç-dış parazit aşıları." },
            new() { Clinic = clinic, Name = "Kısırlaştırma", DurationMinutes = 120, Price = 4500, Description = "Genel anestezi altında operasyon." },
            new() { Clinic = clinic, Name = "Diş Temizliği", DurationMinutes = 60, Price = 2000, Description = "Diş taşı temizliği ve ağız bakımı." },
            new() { Clinic = clinic, Name = "Tıraş ve Bakım", DurationMinutes = 45, Price = 900, Description = "Yıkama, tıraş, tırnak kesimi." }
        };

        var vet1 = new Veterinarian
        {
            Clinic = clinic,
            FullName = "Vet. Hek. Ayşe Yılmaz",
            Email = "ayse.yilmaz@pativet.local",
            Phone = "0555 000 00 01",
            Specialization = "İç Hastalıkları",
            Bio = "Kedi ve köpeklerde iç hastalıkları ve koruyucu hekimlik."
        };
        var vet2 = new Veterinarian
        {
            Clinic = clinic,
            FullName = "Vet. Hek. Mehmet Kaya",
            Email = "mehmet.kaya@pativet.local",
            Phone = "0555 000 00 02",
            Specialization = "Cerrahi",
            Bio = "Yumuşak doku cerrahisi ve diş tedavileri."
        };

        // Hekim - hizmet eşleştirmeleri
        foreach (var s in services_.Where(s => s.Name is "Genel Muayene" or "Aşı Uygulaması" or "Tıraş ve Bakım"))
            vet1.VeterinarianServices.Add(new VeterinarianService { ClinicService = s });
        foreach (var s in services_.Where(s => s.Name is "Genel Muayene" or "Kısırlaştırma" or "Diş Temizliği"))
            vet2.VeterinarianServices.Add(new VeterinarianService { ClinicService = s });

        // Hafta içi müsaitlik saatleri
        var weekdays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        foreach (var day in weekdays)
        {
            vet1.Availabilities.Add(new VeterinarianAvailability { DayOfWeek = day, StartTime = new(9, 0), EndTime = new(17, 0) });
            vet2.Availabilities.Add(new VeterinarianAvailability { DayOfWeek = day, StartTime = new(10, 0), EndTime = new(18, 0) });
        }
        vet1.Availabilities.Add(new VeterinarianAvailability { DayOfWeek = DayOfWeek.Saturday, StartTime = new(10, 0), EndTime = new(14, 0) });

        db.Clinics.Add(clinic);
        db.ClinicServices.AddRange(services_);
        db.Veterinarians.AddRange(vet1, vet2);
        await db.SaveChangesAsync();

        logger.LogInformation("Örnek klinik, hizmet ve hekim verileri eklendi.");
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, ILogger logger,
        string email, string password, string firstName, string lastName, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError("{Email} kullanıcısı oluşturulamadı: {Errors}", email,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                return null;
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }
}
