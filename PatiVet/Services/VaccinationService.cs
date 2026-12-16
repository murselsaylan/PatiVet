using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary><see cref="IVaccinationService"/> uygulaması.</summary>
public class VaccinationService : IVaccinationService
{
    private static readonly StringComparer VaccineNameComparer =
        StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly ApplicationDbContext _db;

    public VaccinationService(ApplicationDbContext db)
    {
        _db = db;
    }

    public Task<VaccinationSchedule?> GetScheduleForOwnerAsync(int petId, string ownerId, CancellationToken ct = default) =>
        BuildScheduleAsync(_db.Pets.Where(p => p.OwnerId == ownerId), petId, ct);

    public Task<VaccinationSchedule?> GetScheduleForStaffAsync(int petId, AppointmentActor actor, CancellationToken ct = default)
    {
        IQueryable<Pet> scope = _db.Pets;
        if (!actor.IsAdmin)
        {
            var userId = actor.UserId;
            scope = scope.Where(p => p.Appointments.Any(a => a.Veterinarian!.UserId == userId));
        }

        return BuildScheduleAsync(scope, petId, ct);
    }

    private static async Task<VaccinationSchedule?> BuildScheduleAsync(IQueryable<Pet> scope, int petId, CancellationToken ct)
    {
        var pet = await scope
            .AsNoTracking()
            .Include(p => p.Vaccinations)
                .ThenInclude(v => v.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == petId, ct);
        if (pet is null)
            return null;

        var history = pet.Vaccinations
            .OrderByDescending(v => v.AdministeredDate)
            .ThenByDescending(v => v.Id)
            .ToList();

        // Her aşının yalnızca en son dozu dikkate alınır: yeni doz yapıldıysa eski hatırlatma geçersizdir.
        var today = DateOnly.FromDateTime(DateTime.Today);
        var upcoming = history
            .GroupBy(v => v.VaccineName.Trim(), VaccineNameComparer)
            .Select(g => g.First())
            .Where(v => v.NextDueDate is not null)
            .Select(v => new UpcomingVaccination(
                v.VaccineName,
                v.NextDueDate!.Value,
                v.AdministeredDate,
                v.NextDueDate.Value.DayNumber - today.DayNumber))
            .OrderBy(u => u.DueDate)
            .ToList();

        return new VaccinationSchedule(pet, history, upcoming);
    }
}
