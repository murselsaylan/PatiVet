using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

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

    /// <summary>Üyenin kendi randevuları (en yeni tarih önce), isteğe bağlı durum filtresiyle.</summary>
    Task<List<Appointment>> GetListForOwnerAsync(string ownerId, AppointmentStatus? status = null, CancellationToken ct = default);

    /// <summary>Üyenin kendi randevusunu iptal eder (Bekliyor veya saati gelmemiş Onaylandı).</summary>
    Task<AppointmentResult> CancelByOwnerAsync(int appointmentId, string ownerId, CancellationToken ct = default);

    /// <summary>Personelin erişebildiği randevular: Admin hepsini, hekim yalnızca kendisininkileri görür.</summary>
    Task<List<StaffAppointment>> GetListForStaffAsync(AppointmentActor actor, AppointmentFilter filter, CancellationToken ct = default);

    /// <summary>Personelin erişebildiği randevuların durum bazında sayıları.</summary>
    Task<Dictionary<AppointmentStatus, int>> GetStatusCountsAsync(AppointmentActor actor, CancellationToken ct = default);

    /// <summary>Personelin erişebildiği tek randevu; kapsam dışındaysa <c>null</c>.</summary>
    Task<StaffAppointment?> GetForStaffAsync(int appointmentId, AppointmentActor actor, CancellationToken ct = default);

    /// <summary>Bekliyor → Onaylandı. Müsaitlik ve çakışma kuralları onay anında yeniden denetlenir.</summary>
    Task<AppointmentResult> ApproveAsync(int appointmentId, AppointmentActor actor, CancellationToken ct = default);

    /// <summary>Bekliyor → Reddedildi. Red nedeni zorunludur ve üyeye gösterilir.</summary>
    Task<AppointmentResult> RejectAsync(int appointmentId, AppointmentActor actor, string? reason, CancellationToken ct = default);

    /// <summary>
    /// Onaylandı → Tamamlandı (randevu gününden itibaren). Hekim için muayene notu zorunludur;
    /// Admin muayene notu yazamaz, yalnızca durumu günceller.
    /// </summary>
    Task<AppointmentResult> CompleteAsync(int appointmentId, AppointmentActor actor, string? examinationNotes = null, CancellationToken ct = default);

    /// <summary>Tamamlanmış randevunun muayene notunu günceller; yalnızca randevunun hekimi yapabilir.</summary>
    Task<AppointmentResult> UpdateExaminationNotesAsync(int appointmentId, AppointmentActor actor, string? examinationNotes, CancellationToken ct = default);
}
