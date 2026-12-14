using PatiVet.Models.Entities;

namespace PatiVet.Services;

/// <summary>Randevu oluşturma isteği. <see cref="OwnerId"/> her zaman oturumdaki kullanıcıdan atanmalıdır.</summary>
public sealed record AppointmentRequest(
    string OwnerId,
    int PetId,
    int ClinicServiceId,
    int VeterinarianId,
    DateOnly Date,
    TimeOnly StartTime,
    string? OwnerNotes = null);

/// <summary>Randevu oluşturma sonucu.</summary>
public sealed class AppointmentResult
{
    public bool Succeeded { get; private init; }

    /// <summary>Başarısızlık durumunda kullanıcıya gösterilecek Türkçe mesaj.</summary>
    public string? ErrorMessage { get; private init; }

    /// <summary>Hata randevu çakışmasından kaynaklanıyorsa <c>true</c>.</summary>
    public bool IsConflict { get; private init; }

    /// <summary>Çakışma durumunda aynı gün için önerilen boş saatler.</summary>
    public IReadOnlyList<TimeOnly> SuggestedSlots { get; private init; } = Array.Empty<TimeOnly>();

    public Appointment? Appointment { get; private init; }

    public static AppointmentResult Success(Appointment appointment) =>
        new() { Succeeded = true, Appointment = appointment };

    public static AppointmentResult Fail(string message) =>
        new() { Succeeded = false, ErrorMessage = message };

    public static AppointmentResult Conflict(string message, IReadOnlyList<TimeOnly> suggestions) =>
        new() { Succeeded = false, IsConflict = true, ErrorMessage = message, SuggestedSlots = suggestions };
}
