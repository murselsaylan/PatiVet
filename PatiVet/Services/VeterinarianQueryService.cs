using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary><see cref="IVeterinarianQueryService"/> uygulaması.</summary>
public class VeterinarianQueryService : IVeterinarianQueryService
{
    private static readonly CompareInfo TurkishCompare = CultureInfo.GetCultureInfo("tr-TR").CompareInfo;

    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointments;

    public VeterinarianQueryService(ApplicationDbContext db, IAppointmentService appointments)
    {
        _db = db;
        _appointments = appointments;
    }

    public async Task<List<Veterinarian>> GetListAsync(VeterinarianFilter filter, CancellationToken ct = default)
    {
        var query = ActiveVeterinarians();

        if (filter.ClinicId is int clinicId)
            query = query.Where(v => v.ClinicId == clinicId);
        if (filter.ClinicServiceId is int serviceId)
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceId && vs.ClinicService!.IsActive));

        var vets = await query.OrderBy(v => v.FullName).ToListAsync(ct);

        // SQLite büyük/küçük harf karşılaştırmasını yalnızca ASCII için yapar ("İç" ≠ "iç");
        // bu nedenle metin filtresi Türkçe kurallarla bellekte uygulanır.
        if (!string.IsNullOrWhiteSpace(filter.Specialization))
        {
            var text = filter.Specialization.Trim();
            vets = vets
                .Where(v => TurkishCompare.IndexOf(v.Specialization, text, CompareOptions.IgnoreCase) >= 0)
                .ToList();
        }

        return vets;
    }

    public Task<Veterinarian?> GetAsync(int veterinarianId, CancellationToken ct = default) =>
        ActiveVeterinarians().FirstOrDefaultAsync(v => v.Id == veterinarianId, ct);

    public async Task<ServiceAvailability?> GetAvailabilityAsync(int clinicServiceId, DateOnly date, CancellationToken ct = default)
    {
        var service = await _db.ClinicServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == clinicServiceId && s.IsActive, ct);
        if (service is null)
            return null;

        var vets = await _appointments.GetVeterinariansForServiceAsync(clinicServiceId, ct);

        // DbContext eşzamanlı sorguyu desteklemediği için hekimler sırayla sorgulanır.
        var available = new List<VeterinarianSlots>();
        foreach (var vet in vets)
        {
            var slots = await _appointments.GetAvailableSlotsAsync(vet.Id, clinicServiceId, date, ct);
            if (slots.Count > 0)
                available.Add(new VeterinarianSlots(vet, slots));
        }

        return new ServiceAvailability(service, date, available);
    }

    private IQueryable<Veterinarian> ActiveVeterinarians() =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
            .Where(v => v.IsActive);
}
