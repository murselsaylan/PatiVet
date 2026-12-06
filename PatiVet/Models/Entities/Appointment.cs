using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using PatiVet.Models.Enums;

namespace PatiVet.Models.Entities;

public class Appointment
{
    public int Id { get; set; }

    [Required]
    [StringLength(450)]
    [Display(Name = "Hayvan Sahibi")]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int PetId { get; set; }
    public Pet? Pet { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int ClinicServiceId { get; set; }
    public ClinicService? ClinicService { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly AppointmentDate { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    [Display(Name = "Süre (Dakika)")]
    public int DurationMinutes { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Ücret (TL)")]
    public decimal Price { get; set; }

    [Display(Name = "Durum")]
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    [StringLength(500)]
    [Display(Name = "Hasta Sahibi Notu")]
    public string? OwnerNotes { get; set; }

    [StringLength(1000)]
    [Display(Name = "Hekim Muayene Notu")]
    public string? ExaminationNotes { get; set; }

    [StringLength(300)]
    [Display(Name = "Red Nedeni")]
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
