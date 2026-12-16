using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatiVet.Models.Dtos;
using PatiVet.Services;

namespace PatiVet.Controllers.Api;

/// <summary>Hekim listesi ve müsaitlik sorguları.</summary>
[Route("api/veterinarians")]
public class VeterinariansApiController : ApiControllerBase
{
    private readonly IVeterinarianQueryService _veterinarians;

    public VeterinariansApiController(IVeterinarianQueryService veterinarians)
    {
        _veterinarians = veterinarians;
    }

    // GET: /api/veterinarians?clinicId=1&serviceId=2&specialization=cerrahi
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IEnumerable<VeterinarianDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(int? clinicId, int? serviceId, string? specialization, CancellationToken ct)
    {
        var vets = await _veterinarians.GetListAsync(new VeterinarianFilter(clinicId, serviceId, specialization), ct);
        return Ok(vets.Select(VeterinarianDto.From).ToList());
    }

    // GET: /api/veterinarians/5
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType<VeterinarianDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var vet = await _veterinarians.GetAsync(id, ct);
        return vet is null ? NotFoundProblem("Veteriner hekim bulunamadı.") : Ok(VeterinarianDto.From(vet));
    }

    // GET: /api/veterinarians/available?serviceId=2&date=2026-12-21
    [HttpGet("available")]
    [ProducesResponseType<ServiceAvailabilityDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Available(
        [Required(ErrorMessage = "serviceId zorunludur.")] int? serviceId,
        [Required(ErrorMessage = "date zorunludur (yyyy-MM-dd).")] DateOnly? date,
        CancellationToken ct)
    {
        if (date!.Value < DateOnly.FromDateTime(DateTime.Today))
            return BadRequestProblem("Geçmiş bir tarih için müsaitlik sorgulanamaz.");

        var availability = await _veterinarians.GetAvailabilityAsync(serviceId!.Value, date.Value, ct);
        return availability is null
            ? NotFoundProblem("Hizmet bulunamadı veya şu anda aktif değil.")
            : Ok(ServiceAvailabilityDto.From(availability));
    }
}
