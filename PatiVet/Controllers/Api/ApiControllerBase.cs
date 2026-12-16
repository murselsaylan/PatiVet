using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PatiVet.Controllers.Api;

/// <summary>
/// REST API denetleyicilerinin ortak tabanı. Hatalar <see cref="ProblemDetails"/> biçiminde döner;
/// aksi belirtilmedikçe tüm uçlar oturum açmış kullanıcı gerektirir (oturum yoksa 401, rol uygun değilse 403).
/// </summary>
/// <remarks>
/// Sınıf adları "...ApiController" ile biter; böylece aynı addaki MVC denetleyicilerine giden
/// asp-controller bağlantıları bu uçlarla karışmaz.
/// </remarks>
[ApiController]
[Authorize]
public abstract class ApiControllerBase : ControllerBase
{
    protected string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    protected ObjectResult BadRequestProblem(string detail) =>
        Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest, title: "Geçersiz istek");

    protected ObjectResult NotFoundProblem(string detail) =>
        Problem(detail: detail, statusCode: StatusCodes.Status404NotFound, title: "Kayıt bulunamadı");
}
