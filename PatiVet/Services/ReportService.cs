using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Services;

/// <summary><see cref="IReportService"/> uygulaması.</summary>
public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ServiceReportRow>> GetServiceReportAsync(ServiceReportFilter filter, CancellationToken ct = default)
    {
        IQueryable<ClinicService> serviceQuery = _db.ClinicServices.AsNoTracking();
        IQueryable<Appointment> appointmentQuery = _db.Appointments.AsNoTracking();

        if (filter.ClinicId is int clinicId)
        {
            serviceQuery = serviceQuery.Where(s => s.ClinicId == clinicId);
            appointmentQuery = appointmentQuery.Where(a => a.ClinicService!.ClinicId == clinicId);
        }
        if (filter.From is DateOnly from)
            appointmentQuery = appointmentQuery.Where(a => a.AppointmentDate >= from);
        if (filter.To is DateOnly to)
            appointmentQuery = appointmentQuery.Where(a => a.AppointmentDate <= to);

        var services = await serviceQuery
            .Select(s => new { s.Id, s.Name, ClinicName = s.Clinic!.Name })
            .ToListAsync(ct);

        // SQLite'ta decimal sütun metin olarak saklandığından toplama veritabanında yapılmaz;
        // yalnızca gerekli sütunlar çekilip LINQ ile bellekte gruplanır.
        var appointments = await appointmentQuery
            .Select(a => new { a.ClinicServiceId, a.Status, a.Price })
            .ToListAsync(ct);

        return services
            .GroupJoin(appointments, s => s.Id, a => a.ClinicServiceId, (s, items) =>
            {
                var rows = items.ToList();
                return new ServiceReportRow(
                    s.Id,
                    s.Name,
                    s.ClinicName,
                    AppointmentCount: rows.Count,
                    PendingCount: rows.Count(a => a.Status == AppointmentStatus.Pending),
                    ApprovedCount: rows.Count(a => a.Status == AppointmentStatus.Approved),
                    CompletedCount: rows.Count(a => a.Status == AppointmentStatus.Completed),
                    RejectedCount: rows.Count(a => a.Status == AppointmentStatus.Rejected),
                    CancelledCount: rows.Count(a => a.Status == AppointmentStatus.Cancelled),
                    Revenue: rows.Where(a => a.Status == AppointmentStatus.Completed).Sum(a => a.Price),
                    ExpectedRevenue: rows.Where(a => a.Status == AppointmentStatus.Approved).Sum(a => a.Price));
            })
            .OrderByDescending(r => r.Revenue)
            .ThenByDescending(r => r.AppointmentCount)
            .ThenBy(r => r.ServiceName)
            .ToList();
    }
}
