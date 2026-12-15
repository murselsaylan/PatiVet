using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Models.ViewModels;
using PatiVet.Services;

namespace PatiVet.Controllers;

/// <summary>Veteriner hekim paneli: yalnızca kendi randevuları, onay/red, tamamlama ve muayene notu.</summary>
[Authorize(Roles = AppRoles.Veterinarian)]
public class VetAppointmentsController : StaffAppointmentsControllerBase
{
    private readonly ApplicationDbContext _db;

    public VetAppointmentsController(
        ApplicationDbContext db,
        IAppointmentService appointments,
        UserManager<ApplicationUser> userManager)
        : base(appointments, userManager)
    {
        _db = db;
    }

    protected override AppointmentActor Actor => AppointmentActor.ForVeterinarian(CurrentUserId);

    protected override async Task PopulateListAsync(StaffAppointmentListViewModel model)
    {
        var userId = CurrentUserId;
        if (!await _db.Veterinarians.AnyAsync(v => v.UserId == userId))
            model.Warning = "Hesabınız henüz bir hekim kaydına bağlanmamış. Lütfen klinik yöneticisiyle iletişime geçiniz.";
    }

    // POST: /VetAppointments/UpdateNotes/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNotes(int id, string? examinationNotes)
    {
        var result = await Appointments.UpdateExaminationNotesAsync(id, Actor, examinationNotes, HttpContext.RequestAborted);
        return await ToActionResultAsync(id, result, "Muayene notu güncellendi.");
    }
}
