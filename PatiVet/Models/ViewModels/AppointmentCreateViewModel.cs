using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using PatiVet.Models.Entities;

namespace PatiVet.Models.ViewModels;

/// <summary>
/// Üyenin randevu alma formu (evcil hayvan → hizmet → hekim → tarih/saat). Sahip, süre, ücret ve durum
/// formdan alınmaz; servis katmanında hizmet tanımından ve oturumdaki kullanıcıdan atanır.
/// </summary>
public class AppointmentCreateViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int? ClinicServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateOnly? AppointmentDate { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly? StartTime { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Hekime Notunuz")]
    public string? OwnerNotes { get; set; }

    // Form seçenekleri (yalnızca görüntüleme)
    public SelectList? Pets { get; set; }
    public List<ClinicService> Services { get; set; } = new();
    public SelectList? Veterinarians { get; set; }

    /// <summary>Çakışma durumunda aynı gün için önerilen boş saatler.</summary>
    public List<TimeOnly> SuggestedSlots { get; set; } = new();
}
