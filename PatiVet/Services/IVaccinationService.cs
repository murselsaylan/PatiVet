using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary>Evcil hayvanın aşı geçmişi ve sıradaki dozları.</summary>
public sealed record VaccinationSchedule(
    Pet Pet,
    IReadOnlyList<VaccinationRecord> History,
    IReadOnlyList<UpcomingVaccination> Upcoming);

/// <summary>Sıradaki doz; <see cref="DaysRemaining"/> negatifse doz gecikmiştir.</summary>
public sealed record UpcomingVaccination(string VaccineName, DateOnly DueDate, DateOnly LastAdministeredDate, int DaysRemaining)
{
    public bool IsOverdue => DaysRemaining < 0;
}

/// <summary>Aşı takvimi sorguları (REST API ve MCP araçları tarafından ortak kullanılır).</summary>
public interface IVaccinationService
{
    /// <summary>Yalnızca ilgili üyeye ait evcil hayvanın aşı takvimi; aksi hâlde <c>null</c>.</summary>
    Task<VaccinationSchedule?> GetScheduleForOwnerAsync(int petId, string ownerId, CancellationToken ct = default);

    /// <summary>
    /// Personel için aşı takvimi: Admin tüm hayvanları, hekim yalnızca kendisinden randevu almış
    /// hayvanları görebilir; kapsam dışındaysa <c>null</c>.
    /// </summary>
    Task<VaccinationSchedule?> GetScheduleForStaffAsync(int petId, AppointmentActor actor, CancellationToken ct = default);
}
