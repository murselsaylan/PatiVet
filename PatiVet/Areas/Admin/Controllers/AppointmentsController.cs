using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiVet.Controllers;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Models.ViewModels;
using PatiVet.Services;

namespace PatiVet.Areas.Admin.Controllers;

/// <summary>Admin: tüm randevuların listelenmesi, onay/red ve tamamlama işlemleri.</summary>
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class AppointmentsController : StaffAppointmentsControllerBase
{
    private readonly ApplicationDbContext _db;

    public AppointmentsController(
        ApplicationDbContext db,
        IAppointmentService appointments,
        UserManager<ApplicationUser> userManager)
        : base(appointments, userManager)
    {
        _db = db;
    }

    protected override AppointmentActor Actor => AppointmentActor.ForAdmin(CurrentUserId);

    protected override async Task PopulateListAsync(StaffAppointmentListViewModel model)
    {
        var vets = await _db.Veterinarians
            .AsNoTracking()
            .OrderBy(v => v.FullName)
            .Select(v => new { v.Id, v.FullName })
            .ToListAsync();

        model.Veterinarians = new SelectList(vets, "Id", "FullName", model.VeterinarianId);
    }
}
