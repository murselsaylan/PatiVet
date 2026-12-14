namespace PatiVet.Models.Enums;

/// <summary>Randevu durumları için Türkçe etiket ve Bootstrap rozet sınıfları.</summary>
public static class AppointmentStatusExtensions
{
    public static string ToTurkish(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        AppointmentStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string BadgeClass(this AppointmentStatus status) => status switch
    {
        AppointmentStatus.Pending => "bg-warning text-dark",
        AppointmentStatus.Approved => "bg-success",
        AppointmentStatus.Rejected => "bg-danger",
        AppointmentStatus.Completed => "bg-primary",
        AppointmentStatus.Cancelled => "bg-secondary",
        _ => "bg-light text-dark"
    };
}
