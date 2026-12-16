using Microsoft.AspNetCore.Mvc;
using PatiVet.Models.Dtos;
using PatiVet.Models.Enums;
using PatiVet.Services;

namespace PatiVet.Controllers.Api;

/// <summary>Evcil hayvanın aşı geçmişi ve sıradaki dozları.</summary>
[Route("api/pets/{petId:int}/vaccinations")]
public class PetVaccinationsApiController : ApiControllerBase
{
    private readonly IVaccinationService _vaccinations;

    public PetVaccinationsApiController(IVaccinationService vaccinations)
    {
        _vaccinations = vaccinations;
    }

    // GET: /api/pets/5/vaccinations
    [HttpGet]
    [ProducesResponseType<VaccinationScheduleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int petId, CancellationToken ct)
    {
        // Üye yalnızca kendi hayvanını, hekim ayrıca kendi hastalarını, Admin hepsini görür; kapsam dışı kayıt 404 döner.
        var schedule = await _vaccinations.GetScheduleForOwnerAsync(petId, CurrentUserId, ct);
        if (schedule is null && User.IsInRole(AppRoles.Admin))
            schedule = await _vaccinations.GetScheduleForStaffAsync(petId, AppointmentActor.ForAdmin(CurrentUserId), ct);
        else if (schedule is null && User.IsInRole(AppRoles.Veterinarian))
            schedule = await _vaccinations.GetScheduleForStaffAsync(petId, AppointmentActor.ForVeterinarian(CurrentUserId), ct);

        return schedule is null ? NotFoundProblem("Evcil hayvan bulunamadı.") : Ok(VaccinationScheduleDto.From(schedule));
    }
}
