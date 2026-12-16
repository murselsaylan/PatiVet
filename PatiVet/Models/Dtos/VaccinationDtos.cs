using PatiVet.Models.Entities;
using PatiVet.Services;

namespace PatiVet.Models.Dtos;

public sealed record VaccinationRecordDto(
    int Id,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDueDate,
    string? VeterinarianName,
    string? Notes)
{
    public static VaccinationRecordDto From(VaccinationRecord record) => new(
        record.Id,
        record.VaccineName,
        record.AdministeredDate,
        record.NextDueDate,
        record.Veterinarian?.FullName,
        record.Notes);
}

/// <summary>Evcil hayvanın aşı geçmişi ve sıradaki dozları.</summary>
public sealed record VaccinationScheduleDto(
    int PetId,
    string PetName,
    string Species,
    IReadOnlyList<VaccinationRecordDto> History,
    IReadOnlyList<UpcomingVaccination> Upcoming)
{
    public static VaccinationScheduleDto From(VaccinationSchedule schedule) => new(
        schedule.Pet.Id,
        schedule.Pet.Name,
        schedule.Pet.Species,
        schedule.History.Select(VaccinationRecordDto.From).ToList(),
        schedule.Upcoming);
}
