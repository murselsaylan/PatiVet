using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatiVet.Models.Dtos;
using PatiVet.Models.Enums;
using PatiVet.Services;

namespace PatiVet.Controllers.Api;

/// <summary>Yönetim raporları (yalnızca Admin).</summary>
[Route("api/reports")]
[Authorize(Roles = AppRoles.Admin)]
public class ReportsApiController : ApiControllerBase
{
    private readonly IReportService _reports;

    public ReportsApiController(IReportService reports)
    {
        _reports = reports;
    }

    // GET: /api/reports/services?from=2026-12-01&to=2026-12-31&clinicId=1
    [HttpGet("services")]
    [ProducesResponseType<ServiceReportDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Services(DateOnly? from, DateOnly? to, int? clinicId, CancellationToken ct)
    {
        if (from is not null && to is not null && from > to)
            return BadRequestProblem("Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        var filter = new ServiceReportFilter(from, to, clinicId);
        var rows = await _reports.GetServiceReportAsync(filter, ct);
        return Ok(ServiceReportDto.Create(filter, rows));
    }
}
