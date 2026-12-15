using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Models.ViewModels;

/// <summary>Üyenin "Randevularım" listesi.</summary>
public class MemberAppointmentListViewModel
{
    public List<Appointment> Appointments { get; set; } = new();

    /// <summary>Seçili durum filtresi; <c>null</c> ise tümü.</summary>
    public AppointmentStatus? Status { get; set; }
}
