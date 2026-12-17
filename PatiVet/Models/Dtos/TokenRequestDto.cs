using System.ComponentModel.DataAnnotations;

namespace PatiVet.Models.Dtos;

/// <summary>MCP istemcileri için erişim anahtarı (Bearer token) isteği.</summary>
public class TokenRequestDto
{
    [Required(ErrorMessage = "email zorunludur.")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "password zorunludur.")]
    public string? Password { get; set; }
}
