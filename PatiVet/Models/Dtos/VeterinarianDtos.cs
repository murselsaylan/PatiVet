using System.Globalization;
using PatiVet.Models.Entities;
using PatiVet.Services;

namespace PatiVet.Models.Dtos;

public sealed record ServiceDto(int Id, string Name, int DurationMinutes, decimal Price)
{
    public static ServiceDto From(ClinicService service) =>
        new(service.Id, service.Name, service.DurationMinutes, service.Price);
}

/// <summary>Hekimin herkese açık bilgileri (e-posta, telefon ve hesap bilgisi bilerek dahil edilmez).</summary>
public sealed record VeterinarianDto(
    int Id,
    string FullName,
    string Specialization,
    string? Bio,
    int ClinicId,
    string? ClinicName,
    IReadOnlyList<ServiceDto> Services)
{
    public static VeterinarianDto From(Veterinarian vet) => new(
        vet.Id,
        vet.FullName,
        vet.Specialization,
        vet.Bio,
        vet.ClinicId,
        vet.Clinic?.Name,
        vet.VeterinarianServices
            .Select(vs => vs.ClinicService)
            .OfType<ClinicService>()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(ServiceDto.From)
            .ToList());
}

/// <summary>Müsait hekim ve randevu alınabilecek başlangıç saatleri (HH:mm).</summary>
public sealed record AvailableVeterinarianDto(
    int Id,
    string FullName,
    string Specialization,
    string? ClinicName,
    IReadOnlyList<string> AvailableSlots);

public sealed record ServiceAvailabilityDto(
    ServiceDto Service,
    DateOnly Date,
    IReadOnlyList<AvailableVeterinarianDto> Veterinarians)
{
    public static ServiceAvailabilityDto From(ServiceAvailability availability) => new(
        ServiceDto.From(availability.Service),
        availability.Date,
        availability.Veterinarians
            .Select(v => new AvailableVeterinarianDto(
                v.Veterinarian.Id,
                v.Veterinarian.FullName,
                v.Veterinarian.Specialization,
                v.Veterinarian.Clinic?.Name,
                v.Slots.Select(s => s.ToString("HH:mm", CultureInfo.InvariantCulture)).ToList()))
            .ToList());
}
