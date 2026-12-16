namespace PatiVet.Services;

/// <summary>Rapor filtreleri; tarih sınırları dahildir, boş bırakılan alanlar uygulanmaz.</summary>
public sealed record ServiceReportFilter(DateOnly? From = null, DateOnly? To = null, int? ClinicId = null);

/// <summary>Bir hizmet türünün randevu sayıları ve geliri.</summary>
public sealed record ServiceReportRow(
    int ClinicServiceId,
    string ServiceName,
    string ClinicName,
    int AppointmentCount,
    int PendingCount,
    int ApprovedCount,
    int CompletedCount,
    int RejectedCount,
    int CancelledCount,
    decimal Revenue,
    decimal ExpectedRevenue);

/// <summary>Yönetim raporları.</summary>
public interface IReportService
{
    /// <summary>
    /// Hizmet türüne göre randevu sayısı ve gelir. Gelir yalnızca tamamlanan, beklenen gelir ise onaylanmış
    /// ama henüz tamamlanmamış randevulardan hesaplanır. Randevusu olmayan hizmetler sıfır değerlerle listelenir.
    /// </summary>
    Task<List<ServiceReportRow>> GetServiceReportAsync(ServiceReportFilter filter, CancellationToken ct = default);
}
