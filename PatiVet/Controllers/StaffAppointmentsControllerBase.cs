using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Models.ViewModels;
using PatiVet.Services;

namespace PatiVet.Controllers;

/// <summary>
/// Admin ve veteriner hekim randevu yönetiminin ortak eylemleri (liste, detay, onay, red, tamamlama).
/// Erişim kapsamı <see cref="Actor"/> ile belirlenir ve serviste uygulanır: hekim, başka bir hekimin
/// randevu id'sini URL'ye yazsa bile 404 alır.
/// </summary>
[Authorize(Roles = AppRoles.Admin + "," + AppRoles.Veterinarian)]
public abstract class StaffAppointmentsControllerBase : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    protected StaffAppointmentsControllerBase(IAppointmentService appointments, UserManager<ApplicationUser> userManager)
    {
        Appointments = appointments;
        _userManager = userManager;
    }

    protected IAppointmentService Appointments { get; }

    protected string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;

    protected abstract AppointmentActor Actor { get; }

    /// <summary>Role özel liste verilerini (hekim filtresi, uyarı) doldurur.</summary>
    protected abstract Task PopulateListAsync(StaffAppointmentListViewModel model);

    public async Task<IActionResult> Index(AppointmentStatus? status, int? veterinarianId, DateOnly? date)
    {
        var ct = HttpContext.RequestAborted;
        var actor = Actor;
        var model = new StaffAppointmentListViewModel
        {
            Status = status,
            VeterinarianId = veterinarianId,
            Date = date,
            Items = await Appointments.GetListForStaffAsync(actor, new AppointmentFilter(status, veterinarianId, date), ct),
            StatusCounts = await Appointments.GetStatusCountsAsync(actor, ct)
        };

        await PopulateListAsync(model);
        return View(model);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        var actor = Actor;
        var item = await Appointments.GetForStaffAsync(id.Value, actor, HttpContext.RequestAborted);
        return item is null ? NotFound() : View(new StaffAppointmentDetailsViewModel(item, actor.IsAdmin));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await Appointments.ApproveAsync(id, Actor, HttpContext.RequestAborted);
        return await ToActionResultAsync(id, result, "Randevu onaylandı.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? rejectionReason)
    {
        var result = await Appointments.RejectAsync(id, Actor, rejectionReason, HttpContext.RequestAborted);
        return await ToActionResultAsync(id, result, "Randevu reddedildi.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? examinationNotes)
    {
        var result = await Appointments.CompleteAsync(id, Actor, examinationNotes, HttpContext.RequestAborted);
        return await ToActionResultAsync(id, result, "Randevu tamamlandı olarak işaretlendi.");
    }

    /// <summary>
    /// Başarıda detay sayfasına yönlendirir, erişim yoksa 404 döner, diğer hatalarda kullanıcının
    /// yazdığı metin kaybolmasın diye detay sayfasını hata mesajıyla yeniden gösterir.
    /// </summary>
    protected async Task<IActionResult> ToActionResultAsync(int id, AppointmentResult result, string successMessage)
    {
        if (result.IsNotFound)
            return NotFound();

        if (result.Succeeded)
        {
            TempData["Success"] = successMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        var actor = Actor;
        var item = await Appointments.GetForStaffAsync(id, actor, HttpContext.RequestAborted);
        if (item is null)
            return NotFound();

        ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "İşlem gerçekleştirilemedi.");
        return View(nameof(Details), new StaffAppointmentDetailsViewModel(item, actor.IsAdmin));
    }
}
