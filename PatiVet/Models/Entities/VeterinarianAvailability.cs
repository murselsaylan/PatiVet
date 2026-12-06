using System.ComponentModel.DataAnnotations;

namespace PatiVet.Models.Entities;

public class VeterinarianAvailability
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }

    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly StartTime { get; set; }

    [Required]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly EndTime { get; set; }

    [Display(Name = "Müsait")]
    public bool IsAvailable { get; set; } = true;
}
