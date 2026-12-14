using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary>
/// Randevu iş kurallarını barındıran ortak servis. MVC denetleyicileri, REST API ve MCP araçları
/// aynı kuralları (hekim müsaitliği, hizmet süresi, çakışma kontrolü) bu servis üzerinden kullanır.
/// </summary>
public interface IAppointmentService
{
    /// <summary>Randevu alınabilecek aktif hizmetler (en az bir aktif hekime atanmış olanlar).</summary>
    Task<List<ClinicService>> GetBookableServicesAsync(CancellationToken ct = default);

    /// <summary>Belirtilen hizmeti verebilen aktif veteriner hekimler.</summary>
    Task<List<Veterinarian>> GetVeterinariansForServiceAsync(int clinicServiceId, CancellationToken ct = default);

    /// <summary>
    /// Hekimin ilgili gündeki müsaitlik aralıkları, klinik çalışma saatleri, mevcut randevuları ve
    /// hizmet süresi dikkate alınarak boş başlangıç saatlerini döndürür.
    /// </summary>
    Task<List<TimeOnly>> GetAvailableSlotsAsync(int veterinarianId, int clinicServiceId, DateOnly date, CancellationToken ct = default);

    /// <summary>
    /// Verilen saat aralığında randevu alınıp alınamayacağını kontrol eder. Uygunsa <c>null</c>,
    /// değilse kullanıcıya gösterilecek Türkçe açıklamayı döndürür.
    /// </summary>
    Task<string?> CheckConflictAsync(int veterinarianId, DateOnly date, TimeOnly startTime, int durationMinutes,
        int? excludeAppointmentId = null, CancellationToken ct = default);

    /// <summary>
    /// Sahiplik, hizmet/hekim eşleşmesi ve çakışma kontrollerinden sonra <c>Bekliyor</c> durumunda randevu oluşturur.
    /// </summary>
    Task<AppointmentResult> CreateAsync(AppointmentRequest request, CancellationToken ct = default);

    /// <summary>Yalnızca ilgili üyeye ait randevuyu (ilişkili verileriyle) döndürür; aksi halde <c>null</c>.</summary>
    Task<Appointment?> GetForOwnerAsync(int appointmentId, string ownerId, CancellationToken ct = default);
}
