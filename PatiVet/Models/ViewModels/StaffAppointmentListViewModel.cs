using Microsoft.AspNetCore.Mvc.Rendering;
using PatiVet.Models.Enums;
using PatiVet.Services;

namespace PatiVet.Models.ViewModels;

/// <summary>Admin ve veteriner hekim randevu listesi (ortak görünüm).</summary>
public class StaffAppointmentListViewModel
{
    public List<StaffAppointment> Items { get; set; } = new();
    public Dictionary<AppointmentStatus, int> StatusCounts { get; set; } = new();

    // Seçili filtreler
    public AppointmentStatus? Status { get; set; }
    public int? VeterinarianId { get; set; }
    public DateOnly? Date { get; set; }

    /// <summary>Hekim filtresi seçenekleri; yalnızca Admin ekranında doldurulur.</summary>
    public SelectList? Veterinarians { get; set; }

    /// <summary>Hekim kullanıcısına bağlı hekim kaydı yoksa gösterilecek uyarı.</summary>
    public string? Warning { get; set; }
}
