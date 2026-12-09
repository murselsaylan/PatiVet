using PatiVet.Models.Entities;

namespace PatiVet.Models.ViewModels;

public class HomeIndexViewModel
{
    public Clinic? Clinic { get; set; }
    public List<ClinicService> Services { get; set; } = new();
    public List<Veterinarian> Veterinarians { get; set; } = new();
}
