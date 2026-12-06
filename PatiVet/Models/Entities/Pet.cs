using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PatiVet.Models.Entities;

public class Pet
{
    public int Id { get; set; }

    [Required]
    [StringLength(450)]
    [Display(Name = "Hayvan Sahibi")]
    public string OwnerId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(60)]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 200, ErrorMessage = "Kilo 0.05 ile 200 kg arasında olmalıdır.")]
    [Column(TypeName = "decimal(6,2)")]
    [Display(Name = "Kilo (kg)")]
    public decimal WeightKg { get; set; }

    [StringLength(300)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoPath { get; set; }

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<VaccinationRecord> Vaccinations { get; set; } = new List<VaccinationRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
