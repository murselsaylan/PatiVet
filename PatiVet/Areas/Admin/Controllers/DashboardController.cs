using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Models.ViewModels;

namespace PatiVet.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var members = await _userManager.GetUsersInRoleAsync(AppRoles.Member);

        var model = new AdminDashboardViewModel
        {
            ClinicCount = await _db.Clinics.CountAsync(),
            ServiceCount = await _db.ClinicServices.CountAsync(),
            ActiveServiceCount = await _db.ClinicServices.CountAsync(s => s.IsActive),
            VeterinarianCount = await _db.Veterinarians.CountAsync(),
            MemberCount = members.Count,
            PetCount = await _db.Pets.CountAsync(),
            AppointmentCount = await _db.Appointments.CountAsync(),
            PendingAppointmentCount = await _db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending)
        };

        return View(model);
    }
}
