using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace PatiVet.Models.ViewModels;

/// <summary>
/// Üye panelinde evcil hayvan ekleme/düzenleme formu. Sahip bilgisi (OwnerId) formdan alınmaz,
/// her zaman oturum açmış kullanıcıdan atanır.
/// </summary>
public class PetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(60, ErrorMessage = "Tür en fazla 60 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Breed { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? BirthDate { get; set; }

    [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
    [Range(0.05, 200, ErrorMessage = "Kilo 0,05 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? WeightKg { get; set; }

    [StringLength(500, ErrorMessage = "Notlar en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    [Display(Name = "Fotoğraf")]
    public IFormFile? Photo { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool RemovePhoto { get; set; }

    /// <summary>Yalnızca görüntüleme amaçlı; kayıt sırasında veritabanındaki değer esas alınır.</summary>
    public string? ExistingPhotoPath { get; set; }

    public static readonly string[] SpeciesOptions =
    {
        "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Balık", "Sürüngen", "Diğer"
    };
}
