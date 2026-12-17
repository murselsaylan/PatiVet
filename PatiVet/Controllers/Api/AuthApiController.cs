using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PatiVet.Models.Dtos;
using PatiVet.Models.Entities;

namespace PatiVet.Controllers.Api;

/// <summary>
/// Çerez kullanamayan istemciler (MCP Inspector, Claude Desktop) için süreli erişim anahtarı üretir.
/// Anahtar yalnızca /mcp ucunda geçerlidir; site ve REST API oturum çerezi kullanmaya devam eder.
/// </summary>
[Route("api/auth")]
public class AuthApiController : ApiControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AuthApiController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // POST: /api/auth/token
    [HttpPost("token")]
    [AllowAnonymous]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Token(TokenRequestDto dto)
    {
        var user = await _userManager.FindByEmailAsync(dto.Email!);
        if (user is null)
            return InvalidCredentials();

        // Giriş sayfasıyla aynı kilitleme kuralı: art arda hatalı denemeler hesabı geçici olarak kilitler.
        var result = await _signInManager.CheckPasswordSignInAsync(user, dto.Password!, lockoutOnFailure: true);
        if (!result.Succeeded)
            return InvalidCredentials();

        // Bearer şeması yanıta { tokenType, accessToken, expiresIn, refreshToken } gövdesini yazar.
        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        return SignIn(principal, IdentityConstants.BearerScheme);
    }

    private ObjectResult InvalidCredentials() =>
        Problem(
            detail: "E-posta veya şifre hatalı ya da hesap geçici olarak kilitli.",
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Kimlik doğrulanamadı");
}
