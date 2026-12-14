using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Services;

/// <summary>
/// <see cref="IAppointmentService"/> uygulaması. Saat hesapları gece yarısından itibaren dakika cinsinden
/// yapılır; böylece <see cref="TimeOnly"/> aritmetiğindeki gün taşması (23:30 + 60 dk = 00:30) sorun olmaz.
/// </summary>
public class AppointmentService : IAppointmentService
{
    /// <summary>Boş saat önerilerinde kullanılan adım (dakika).</summary>
    public const int SlotStepMinutes = 15;

    private const int MinutesPerDay = 24 * 60;

    private readonly ApplicationDbContext _db;
    private readonly ILogger<AppointmentService> _logger;

    public AppointmentService(ApplicationDbContext db, ILogger<AppointmentService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public Task<List<ClinicService>> GetBookableServicesAsync(CancellationToken ct = default) =>
        _db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Where(s => s.IsActive && s.VeterinarianServices.Any(vs => vs.Veterinarian!.IsActive))
            .OrderBy(s => s.Name)
            .ToListAsync(ct);

    public Task<List<Veterinarian>> GetVeterinariansForServiceAsync(int clinicServiceId, CancellationToken ct = default) =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Where(v => v.IsActive && v.VeterinarianServices.Any(vs => vs.ClinicServiceId == clinicServiceId))
            .OrderBy(v => v.FullName)
            .ToListAsync(ct);

    public async Task<List<TimeOnly>> GetAvailableSlotsAsync(int veterinarianId, int clinicServiceId, DateOnly date,
        CancellationToken ct = default)
    {
        var service = await _db.ClinicServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == clinicServiceId && s.IsActive, ct);
        if (service is null)
            return new List<TimeOnly>();

        var vet = await FindBookableVeterinarianAsync(veterinarianId, clinicServiceId, ct);
        if (vet is null)
            return new List<TimeOnly>();

        return await ComputeSlotsAsync(vet, service.DurationMinutes, date, excludeAppointmentId: null, ct);
    }

    public async Task<string?> CheckConflictAsync(int veterinarianId, DateOnly date, TimeOnly startTime, int durationMinutes,
        int? excludeAppointmentId = null, CancellationToken ct = default)
    {
        var vet = await _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId && v.IsActive, ct);
        if (vet is null)
            return "Seçilen veteriner hekim bulunamadı veya aktif değil.";

        return await CheckVeterinarianConflictAsync(vet, date, startTime, durationMinutes, excludeAppointmentId, ct);
    }

    public async Task<AppointmentResult> CreateAsync(AppointmentRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.OwnerId))
            return AppointmentResult.Fail("Randevu oluşturmak için oturum açmalısınız.");

        // Sahiplik: evcil hayvan yalnızca isteği yapan üyeye aitse kabul edilir.
        var pet = await _db.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.PetId && p.OwnerId == request.OwnerId, ct);
        if (pet is null)
            return AppointmentResult.Fail("Seçilen evcil hayvan bulunamadı.");

        var service = await _db.ClinicServices
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == request.ClinicServiceId && s.IsActive, ct);
        if (service is null)
            return AppointmentResult.Fail("Seçilen hizmet bulunamadı veya şu anda aktif değil.");

        var vet = await FindBookableVeterinarianAsync(request.VeterinarianId, service.Id, ct);
        if (vet is null)
            return AppointmentResult.Fail("Seçilen veteriner hekim bu hizmeti vermemektedir veya aktif değil.");

        var notes = string.IsNullOrWhiteSpace(request.OwnerNotes) ? null : request.OwnerNotes.Trim();
        if (notes is { Length: > 500 })
            return AppointmentResult.Fail("Not en fazla 500 karakter olabilir.");

        var conflict = await CheckVeterinarianConflictAsync(vet, request.Date, request.StartTime, service.DurationMinutes, null, ct)
                       ?? await CheckPetConflictAsync(pet, request.Date, request.StartTime, service.DurationMinutes, ct);
        if (conflict is not null)
        {
            var suggestions = await ComputeSlotsAsync(vet, service.DurationMinutes, request.Date, null, ct);
            return AppointmentResult.Conflict(conflict, suggestions);
        }

        var startMinutes = ToMinutes(request.StartTime);
        var appointment = new Appointment
        {
            OwnerId = request.OwnerId,
            PetId = pet.Id,
            VeterinarianId = vet.Id,
            ClinicServiceId = service.Id,
            AppointmentDate = request.Date,
            StartTime = request.StartTime,
            EndTime = FromMinutes(startMinutes + service.DurationMinutes),
            // Süre ve ücret randevu anındaki hizmet tanımından kopyalanır; hizmet sonradan değişse de randevu etkilenmez.
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            OwnerNotes = notes,
            CreatedAt = DateTime.UtcNow
        };

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Randevu oluşturuldu: #{Id} hekim {VetId}, {Date} {Start}", appointment.Id, vet.Id,
            appointment.AppointmentDate, appointment.StartTime);

        return AppointmentResult.Success(appointment);
    }

    public Task<Appointment?> GetForOwnerAsync(int appointmentId, string ownerId, CancellationToken ct = default) =>
        _db.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.ClinicService)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.OwnerId == ownerId, ct);

    // ---------------------------------------------------------------------
    // Yardımcılar
    // ---------------------------------------------------------------------

    private Task<Veterinarian?> FindBookableVeterinarianAsync(int veterinarianId, int clinicServiceId, CancellationToken ct) =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId
                                      && v.IsActive
                                      && v.VeterinarianServices.Any(vs => vs.ClinicServiceId == clinicServiceId), ct);

    private async Task<string?> CheckVeterinarianConflictAsync(Veterinarian vet, DateOnly date, TimeOnly startTime,
        int durationMinutes, int? excludeAppointmentId, CancellationToken ct)
    {
        if (durationMinutes <= 0)
            return "Hizmet süresi geçersiz.";

        var start = ToMinutes(startTime);
        var end = start + durationMinutes;
        if (end > MinutesPerDay)
            return "Randevu aynı gün içinde bitmelidir; lütfen daha erken bir saat seçiniz.";

        if (date.ToDateTime(startTime) <= DateTime.Now)
            return "Geçmiş bir tarih veya saat için randevu alınamaz.";

        var windows = await GetWorkingWindowsAsync(vet, date, ct);
        if (windows.Count == 0)
            return $"{vet.FullName}, {date:dd.MM.yyyy} {TurkishDays.Name(date.DayOfWeek)} günü randevu kabul etmemektedir. Lütfen başka bir gün veya hekim seçiniz.";

        if (!windows.Any(w => start >= w.Start && end <= w.End))
        {
            var ranges = string.Join(", ", windows.Select(w => $"{FromMinutes(w.Start):HH:mm}–{FromMinutes(w.End):HH:mm}"));
            return $"Seçilen saat aralığı ({FromMinutes(start):HH:mm}–{FormatEnd(end)}) hekimin müsaitlik saatleri dışında kalıyor. " +
                   $"Bu gün için çalışma aralıkları: {ranges}.";
        }

        var busy = await GetBusyIntervalsAsync(vet.Id, date, excludeAppointmentId, ct);
        var clashes = busy.Where(b => Overlaps(start, end, b.Start, b.End)).OrderBy(b => b.Start).ToList();
        if (clashes.Count > 0)
        {
            var clash = clashes[0];
            return $"Seçilen saat aralığı ({FromMinutes(start):HH:mm}–{FormatEnd(end)}) {vet.FullName} adlı hekimin " +
                   $"{FromMinutes(clash.Start):HH:mm}–{FormatEnd(clash.End)} arasındaki başka bir randevusuyla çakışıyor.";
        }

        return null;
    }

    /// <summary>Aynı evcil hayvanın aynı saatte başka bir hekimde aktif randevusu olmamalıdır.</summary>
    private async Task<string?> CheckPetConflictAsync(Pet pet, DateOnly date, TimeOnly startTime, int durationMinutes,
        CancellationToken ct)
    {
        var start = ToMinutes(startTime);
        var end = start + durationMinutes;

        var petAppointments = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.PetId == pet.Id
                        && a.AppointmentDate == date
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync(ct);

        var clash = petAppointments.FirstOrDefault(a => Overlaps(start, end, ToMinutes(a.StartTime), ToEndMinutes(a.EndTime)));
        return clash is null
            ? null
            : $"{pet.Name} için {clash.StartTime:HH:mm}–{clash.EndTime:HH:mm} arasında zaten aktif bir randevu bulunuyor.";
    }

    private async Task<List<TimeOnly>> ComputeSlotsAsync(Veterinarian vet, int durationMinutes, DateOnly date,
        int? excludeAppointmentId, CancellationToken ct)
    {
        var slots = new List<TimeOnly>();
        if (durationMinutes <= 0)
            return slots;

        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        if (date < today)
            return slots;

        // Bugün için geçmiş saatler önerilmez (bir sonraki adıma yuvarlanır).
        var earliest = 0;
        if (date == today)
        {
            var nowMinutes = now.Hour * 60 + now.Minute + 1;
            earliest = (nowMinutes + SlotStepMinutes - 1) / SlotStepMinutes * SlotStepMinutes;
        }

        var windows = await GetWorkingWindowsAsync(vet, date, ct);
        if (windows.Count == 0)
            return slots;

        var busy = await GetBusyIntervalsAsync(vet.Id, date, excludeAppointmentId, ct);

        foreach (var window in windows)
        {
            for (var start = window.Start; start + durationMinutes <= window.End; start += SlotStepMinutes)
            {
                if (start < earliest)
                    continue;

                var end = start + durationMinutes;
                if (busy.Any(b => Overlaps(start, end, b.Start, b.End)))
                    continue;

                slots.Add(FromMinutes(start));
            }
        }

        return slots.Distinct().OrderBy(t => t).ToList();
    }

    /// <summary>
    /// Hekimin ilgili gündeki müsait aralıkları; klinik çalışma saatleriyle kesiştirilir.
    /// </summary>
    private async Task<List<(int Start, int End)>> GetWorkingWindowsAsync(Veterinarian vet, DateOnly date, CancellationToken ct)
    {
        var day = date.DayOfWeek;
        var availabilities = await _db.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == vet.Id && a.DayOfWeek == day && a.IsAvailable)
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync(ct);

        var clinicOpen = vet.Clinic is null ? 0 : ToMinutes(vet.Clinic.OpeningTime);
        var clinicClose = vet.Clinic is null ? MinutesPerDay : ToEndMinutes(vet.Clinic.ClosingTime);

        return availabilities
            .Select(a => (Start: Math.Max(ToMinutes(a.StartTime), clinicOpen),
                          End: Math.Min(ToEndMinutes(a.EndTime), clinicClose)))
            .Where(w => w.End > w.Start)
            .OrderBy(w => w.Start)
            .ToList();
    }

    /// <summary>Hekimin o gün dolu olduğu aralıklar (yalnızca Bekliyor ve Onaylandı randevular yer tutar).</summary>
    private async Task<List<(int Start, int End)>> GetBusyIntervalsAsync(int veterinarianId, DateOnly date,
        int? excludeAppointmentId, CancellationToken ct)
    {
        var query = _db.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId
                        && a.AppointmentDate == date
                        && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));

        if (excludeAppointmentId is int excludeId)
            query = query.Where(a => a.Id != excludeId);

        var rows = await query
            .Select(a => new { a.StartTime, a.EndTime })
            .ToListAsync(ct);

        return rows
            .Select(a => (Start: ToMinutes(a.StartTime), End: ToEndMinutes(a.EndTime)))
            .ToList();
    }

    private static bool Overlaps(int startA, int endA, int startB, int endB) => startA < endB && startB < endA;

    private static int ToMinutes(TimeOnly time) => time.Hour * 60 + time.Minute;

    /// <summary>Bitiş saati olarak 00:00 gün sonunu (24:00) ifade eder.</summary>
    private static int ToEndMinutes(TimeOnly time)
    {
        var minutes = ToMinutes(time);
        return minutes == 0 ? MinutesPerDay : minutes;
    }

    private static TimeOnly FromMinutes(int minutes) =>
        minutes >= MinutesPerDay ? new TimeOnly(0, 0) : new TimeOnly(minutes / 60, minutes % 60);

    private static string FormatEnd(int minutes) => minutes >= MinutesPerDay ? "24:00" : $"{FromMinutes(minutes):HH:mm}";
}
