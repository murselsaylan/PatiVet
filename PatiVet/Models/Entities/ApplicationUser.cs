using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace PatiVet.Models.Entities;

public class ApplicationUser : IdentityUser
{
    [Required]
    [StringLength(60)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Ad Soyad")]
    public string FullName => $"{FirstName} {LastName}";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
