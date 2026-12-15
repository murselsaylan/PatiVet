using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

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

/// <summary>
/// Randevuyu yöneten personel. Admin tüm randevulara, veteriner hekim yalnızca kendi hesabına bağlı
/// hekim kaydının randevularına erişebilir. <see cref="UserId"/> her zaman oturumdaki kullanıcıdan atanmalıdır.
/// </summary>
public sealed record AppointmentActor
{
    private AppointmentActor(string userId, bool isAdmin)
    {
        UserId = userId;
        IsAdmin = isAdmin;
    }

    public string UserId { get; }
    public bool IsAdmin { get; }

    public static AppointmentActor ForAdmin(string userId) => new(userId, isAdmin: true);

    public static AppointmentActor ForVeterinarian(string userId) => new(userId, isAdmin: false);
}

/// <summary>Personel randevu listesi filtreleri; boş bırakılan alanlar uygulanmaz.</summary>
public sealed record AppointmentFilter(
    AppointmentStatus? Status = null,
    int? VeterinarianId = null,
    DateOnly? Date = null);

/// <summary>Randevu ve hayvan sahibinin iletişim bilgileri (personel ekranları için).</summary>
public sealed record StaffAppointment(
    Appointment Appointment,
    string OwnerName,
    string? OwnerEmail,
    string? OwnerPhone);

/// <summary>Randevu oluşturma veya durum değiştirme sonucu.</summary>
public sealed class AppointmentResult
{
    public bool Succeeded { get; private init; }

    /// <summary>Başarısızlık durumunda kullanıcıya gösterilecek Türkçe mesaj.</summary>
    public string? ErrorMessage { get; private init; }

    /// <summary>Hata randevu çakışmasından kaynaklanıyorsa <c>true</c>.</summary>
    public bool IsConflict { get; private init; }

    /// <summary>Randevu yoksa veya kullanıcının erişim kapsamı dışındaysa <c>true</c> (404 döndürülmelidir).</summary>
    public bool IsNotFound { get; private init; }

    /// <summary>Çakışma durumunda aynı gün için önerilen boş saatler.</summary>
    public IReadOnlyList<TimeOnly> SuggestedSlots { get; private init; } = Array.Empty<TimeOnly>();

    public Appointment? Appointment { get; private init; }

    public static AppointmentResult Success(Appointment appointment) =>
        new() { Succeeded = true, Appointment = appointment };

    public static AppointmentResult Fail(string message) =>
        new() { Succeeded = false, ErrorMessage = message };

    public static AppointmentResult NotFound() =>
        new() { Succeeded = false, IsNotFound = true, ErrorMessage = "Randevu bulunamadı." };

    public static AppointmentResult Conflict(string message, IReadOnlyList<TimeOnly> suggestions) =>
        new() { Succeeded = false, IsConflict = true, ErrorMessage = message, SuggestedSlots = suggestions };
}
