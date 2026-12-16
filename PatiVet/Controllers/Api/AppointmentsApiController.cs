using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PatiVet.Models.Dtos;
using PatiVet.Models.Enums;
using PatiVet.Services;

namespace PatiVet.Controllers.Api;

/// <summary>
/// Üyenin kendi randevuları. Oluşturma ucu yalnızca application/json gövde kabul eder; oturum çerezi de
/// SameSite=Lax olduğundan başka bir siteden form ile tetiklenemez (CSRF).
/// </summary>
[Route("api/appointments")]
[Authorize(Roles = AppRoles.Member)]
public class AppointmentsApiController : ApiControllerBase
{
    private readonly IAppointmentService _appointments;

    public AppointmentsApiController(IAppointmentService appointments)
    {
        _appointments = appointments;
    }

    // GET: /api/appointments/5
    [HttpGet("{id:int}")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id, CancellationToken ct)
    {
        var appointment = await _appointments.GetForOwnerAsync(id, CurrentUserId, ct);
        return appointment is null ? NotFoundProblem("Randevu bulunamadı.") : Ok(AppointmentDto.From(appointment));
    }

    // POST: /api/appointments
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<AppointmentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateAppointmentDto dto, CancellationToken ct)
    {
        var date = dto.Date!.Value;
        var startTime = TimeOnly.ParseExact(dto.StartTime!, "HH:mm", CultureInfo.InvariantCulture);
        if (date.ToDateTime(startTime) <= DateTime.Now)
            return BadRequestProblem("Geçmiş bir tarih veya saat için randevu alınamaz.");

        var result = await _appointments.CreateAsync(new AppointmentRequest(
            OwnerId: CurrentUserId,
            PetId: dto.PetId!.Value,
            ClinicServiceId: dto.ServiceId!.Value,
            VeterinarianId: dto.VeterinarianId!.Value,
            Date: date,
            StartTime: startTime,
            OwnerNotes: dto.Notes), ct);

        if (result.IsConflict)
        {
            var problem = new ProblemDetails
            {
                Title = "Randevu çakışması",
                Detail = result.ErrorMessage,
                Status = StatusCodes.Status409Conflict
            };
            problem.Extensions["suggestedSlots"] = result.SuggestedSlots
                .Select(s => s.ToString("HH:mm", CultureInfo.InvariantCulture))
                .ToList();
            return Conflict(problem);
        }

        if (!result.Succeeded)
            return BadRequestProblem(result.ErrorMessage ?? "Randevu oluşturulamadı.");

        // Yanıtta hayvan, hizmet ve hekim adları da yer alsın diye kayıt ilişkileriyle yeniden okunur.
        var id = result.Appointment!.Id;
        var created = await _appointments.GetForOwnerAsync(id, CurrentUserId, ct) ?? result.Appointment;
        return CreatedAtAction(nameof(GetById), new { id }, AppointmentDto.From(created));
    }
}
