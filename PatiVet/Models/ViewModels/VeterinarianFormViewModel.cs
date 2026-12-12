using System.ComponentModel.DataAnnotations;

namespace PatiVet.Models.ViewModels;

/// <summary>
/// Admin panelinde veteriner hekim ekleme/düzenleme formu: hekim bilgileri, bağlı kullanıcı hesabı
/// ve hekimin verebildiği hizmetler tek formda yönetilir.
/// </summary>
public class VeterinarianFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik seçimi zorunludur.")]
    [Display(Name = "Klinik")]
    public int ClinicId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(150, ErrorMessage = "E-posta en fazla 150 karakter olabilir.")]
    [Display(Name = "E-Posta")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(30, ErrorMessage = "Telefon en fazla 30 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Specialization { get; set; } = string.Empty;

    [StringLength(600, ErrorMessage = "Hakkında alanı en fazla 600 karakter olabilir.")]
    [Display(Name = "Hakkında")]
    public string? Bio { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Bağlı Kullanıcı Hesabı")]
    public string? UserId { get; set; }

    [Display(Name = "Bu e-posta ile yeni kullanıcı hesabı oluştur")]
    public bool CreateAccount { get; set; }

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [Display(Name = "Hesap Şifresi")]
    public string? Password { get; set; }

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SelectedServiceIds { get; set; } = new();
}
