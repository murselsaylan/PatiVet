using System.ComponentModel.DataAnnotations;
using System.Globalization;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Models.Dtos;

/// <summary>Randevu oluşturma isteği. Hayvan sahibi gövdeden alınmaz, oturumdaki kullanıcıdan belirlenir.</summary>
public class CreateAppointmentDto
{
    public const string TimePattern = "^([01][0-9]|2[0-3]):[0-5][0-9]$";

    [Required(ErrorMessage = "petId zorunludur.")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "serviceId zorunludur.")]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "veterinarianId zorunludur.")]
    public int? VeterinarianId { get; set; }

    /// <summary>yyyy-MM-dd</summary>
    [Required(ErrorMessage = "date zorunludur (yyyy-MM-dd).")]
    public DateOnly? Date { get; set; }

    /// <summary>HH:mm</summary>
    [Required(ErrorMessage = "startTime zorunludur (HH:mm).")]
    [RegularExpression(TimePattern, ErrorMessage = "startTime HH:mm biçiminde olmalıdır (ör. 14:30).")]
    public string? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? Notes { get; set; }
}

public sealed record AppointmentDto(
    int Id,
    int PetId,
    string? PetName,
    int ServiceId,
    string? ServiceName,
    int VeterinarianId,
    string? VeterinarianName,
    DateOnly Date,
    string StartTime,
    string EndTime,
    int DurationMinutes,
    decimal Price,
    string Status,
    string? Notes)
{
    public static AppointmentDto From(Appointment appointment) => new(
        appointment.Id,
        appointment.PetId,
        appointment.Pet?.Name,
        appointment.ClinicServiceId,
        appointment.ClinicService?.Name,
        appointment.VeterinarianId,
        appointment.Veterinarian?.FullName,
        appointment.AppointmentDate,
        appointment.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture),
        appointment.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture),
        appointment.DurationMinutes,
        appointment.Price,
        appointment.Status.ToTurkish(),
        appointment.OwnerNotes);
}
