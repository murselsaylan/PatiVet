using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary>Hekim listesi filtreleri; boş bırakılan alanlar uygulanmaz.</summary>
public sealed record VeterinarianFilter(
    int? ClinicId = null,
    int? ClinicServiceId = null,
    string? Specialization = null);

/// <summary>Bir hekimin belirli bir gündeki boş başlangıç saatleri.</summary>
public sealed record VeterinarianSlots(Veterinarian Veterinarian, IReadOnlyList<TimeOnly> Slots);

/// <summary>Bir hizmet için belirli bir günde müsait olan hekimler.</summary>
public sealed record ServiceAvailability(
    ClinicService Service,
    DateOnly Date,
    IReadOnlyList<VeterinarianSlots> Veterinarians);

/// <summary>Hekim sorguları (REST API ve MCP araçları tarafından ortak kullanılır).</summary>
public interface IVeterinarianQueryService
{
    /// <summary>Aktif hekimleri klinik ve aktif hizmet bilgileriyle birlikte listeler.</summary>
    Task<List<Veterinarian>> GetListAsync(VeterinarianFilter filter, CancellationToken ct = default);

    /// <summary>Tek bir aktif hekim; bulunamazsa <c>null</c>.</summary>
    Task<Veterinarian?> GetAsync(int veterinarianId, CancellationToken ct = default);

    /// <summary>
    /// Hizmeti verebilen ve o gün en az bir boş saati bulunan hekimler.
    /// Hizmet yoksa veya aktif değilse <c>null</c> döner.
    /// </summary>
    Task<ServiceAvailability?> GetAvailabilityAsync(int clinicServiceId, DateOnly date, CancellationToken ct = default);
}
