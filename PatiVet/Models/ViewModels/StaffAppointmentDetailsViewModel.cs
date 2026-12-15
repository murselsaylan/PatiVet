using System.ComponentModel.DataAnnotations;
using PatiVet.Services;

namespace PatiVet.Models.ViewModels;

/// <summary>
/// Admin ve veteriner hekim randevu detayı. Buradaki doğrulama öznitelikleri istemci tarafı içindir;
/// aynı kurallar sunucuda <see cref="IAppointmentService"/> tarafından denetlenir.
/// </summary>
public class StaffAppointmentDetailsViewModel
{
    public StaffAppointmentDetailsViewModel(StaffAppointment item, bool isAdmin)
    {
        Item = item;
        IsAdmin = isAdmin;
        ExaminationNotes = item.Appointment.ExaminationNotes;
    }

    public StaffAppointment Item { get; }
    public bool IsAdmin { get; }

    [Required(ErrorMessage = "Red nedeni zorunludur.")]
    [StringLength(AppointmentRules.MaxRejectionReasonLength, ErrorMessage = "Red nedeni en fazla {1} karakter olabilir.")]
    [Display(Name = "Red Nedeni")]
    public string? RejectionReason { get; set; }

    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(AppointmentRules.MaxExaminationNotesLength, ErrorMessage = "Muayene notu en fazla {1} karakter olabilir.")]
    [Display(Name = "Hekim Muayene Notu")]
    public string? ExaminationNotes { get; set; }
}
