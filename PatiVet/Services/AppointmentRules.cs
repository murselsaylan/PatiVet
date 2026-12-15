using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Services;

/// <summary>
/// Randevu durum geçiş kuralları. Hem servis katmanı (zorunlu denetim) hem de görünümler
/// (uygun düğmeleri gösterme) aynı kuralları kullanır.
/// </summary>
public static class AppointmentRules
{
    public const int MaxRejectionReasonLength = 300;
    public const int MaxExaminationNotesLength = 1000;

    /// <summary>Onay veya red yalnızca bekleyen randevular için verilebilir.</summary>
    public static bool CanDecide(Appointment appointment) =>
        appointment.Status == AppointmentStatus.Pending;

    /// <summary>Onaylı randevu, randevu gününden itibaren tamamlandı olarak işaretlenebilir.</summary>
    public static bool CanComplete(Appointment appointment) =>
        appointment.Status == AppointmentStatus.Approved
        && appointment.AppointmentDate <= DateOnly.FromDateTime(DateTime.Now);

    /// <summary>Üye, bekleyen randevusunu her zaman; onaylı randevusunu ise saati gelene kadar iptal edebilir.</summary>
    public static bool CanOwnerCancel(Appointment appointment) =>
        appointment.Status == AppointmentStatus.Pending
        || (appointment.Status == AppointmentStatus.Approved
            && appointment.AppointmentDate.ToDateTime(appointment.StartTime) > DateTime.Now);
}
