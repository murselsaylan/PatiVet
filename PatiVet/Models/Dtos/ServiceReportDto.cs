using PatiVet.Services;

namespace PatiVet.Models.Dtos;

/// <summary>Hizmet türüne göre randevu ve gelir raporu.</summary>
public sealed record ServiceReportDto(
    DateOnly? From,
    DateOnly? To,
    int TotalAppointments,
    decimal TotalRevenue,
    decimal TotalExpectedRevenue,
    IReadOnlyList<ServiceReportRow> Services)
{
    public static ServiceReportDto Create(ServiceReportFilter filter, IReadOnlyList<ServiceReportRow> rows) => new(
        filter.From,
        filter.To,
        rows.Sum(r => r.AppointmentCount),
        rows.Sum(r => r.Revenue),
        rows.Sum(r => r.ExpectedRevenue),
        rows);
}
