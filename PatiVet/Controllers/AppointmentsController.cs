using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Models.ViewModels;
using PatiVet.Services;

namespace PatiVet.Controllers;

/// <summary>
/// Üye paneli: randevu oluşturma, "Randevularım" listesi ve iptal. Tüm iş kuralları (müsaitlik, hizmet süresi, çakışma)
/// <see cref="IAppointmentService"/> içindedir; denetleyici yalnızca formu ve sahiplik bağlamını yönetir.
/// </summary>
[Authorize(Roles = AppRoles.Member)]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IAppointmentService _appointments;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsController(
        ApplicationDbContext db,
        IAppointmentService appointments,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _appointments = appointments;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;

    // GET: /Appointments?status=Pending
    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        var model = new MemberAppointmentListViewModel
        {
            Status = status,
            Appointments = await _appointments.GetListForOwnerAsync(CurrentUserId, status, HttpContext.RequestAborted)
        };
        return View(model);
    }

    // GET: /Appointments/Create?petId=3&serviceId=2
    public async Task<IActionResult> Create(int? petId, int? serviceId)
    {
        var model = new AppointmentCreateViewModel
        {
            PetId = petId,
            ClinicServiceId = serviceId,
            AppointmentDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1))
        };

        await PopulateOptionsAsync(model);

        // URL'den gelen evcil hayvan başka bir üyeye aitse seçim yok sayılır.
        if (model.PetId is not null && model.Pets is not null
            && !model.Pets.Any(p => p.Value == model.PetId.Value.ToString()))
        {
            model.PetId = null;
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AppointmentCreateViewModel model)
    {
        if (model.AppointmentDate is DateOnly date && date < DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(AppointmentCreateViewModel.AppointmentDate), "Geçmiş bir tarih seçilemez.");

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View(model);
        }

        var request = new AppointmentRequest(
            OwnerId: CurrentUserId,
            PetId: model.PetId!.Value,
            ClinicServiceId: model.ClinicServiceId!.Value,
            VeterinarianId: model.VeterinarianId!.Value,
            Date: model.AppointmentDate!.Value,
            StartTime: model.StartTime!.Value,
            OwnerNotes: model.OwnerNotes);

        var result = await _appointments.CreateAsync(request, HttpContext.RequestAborted);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Randevu oluşturulamadı.");
            model.SuggestedSlots = result.SuggestedSlots.ToList();
            ViewData["IsConflict"] = result.IsConflict;
            await PopulateOptionsAsync(model);
            return View(model);
        }

        var appointment = result.Appointment!;
        TempData["Success"] =
            $"Randevu talebiniz alındı: {appointment.AppointmentDate:dd.MM.yyyy} {appointment.StartTime:HH:mm}. " +
            "Hekim veya klinik onayladığında durum güncellenecektir.";
        return RedirectToAction(nameof(Details), new { id = appointment.Id });
    }

    // GET: /Appointments/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        // Sahiplik koruması: başka bir üyenin randevu id'si yazılırsa 404 döner.
        var appointment = await _appointments.GetForOwnerAsync(id.Value, CurrentUserId, HttpContext.RequestAborted);
        return appointment is null ? NotFound() : View(appointment);
    }

    // POST: /Appointments/Cancel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _appointments.CancelByOwnerAsync(id, CurrentUserId, HttpContext.RequestAborted);
        if (result.IsNotFound)
            return NotFound();

        if (result.Succeeded)
            TempData["Success"] = "Randevunuz iptal edildi.";
        else
            TempData["Error"] = result.ErrorMessage;

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET: /Appointments/Veterinarians?serviceId=2  (form içi dinamik liste)
    [HttpGet]
    public async Task<IActionResult> Veterinarians(int serviceId)
    {
        var vets = await _appointments.GetVeterinariansForServiceAsync(serviceId, HttpContext.RequestAborted);
        return Json(vets.Select(v => new
        {
            id = v.Id,
            fullName = v.FullName,
            specialization = v.Specialization
        }));
    }

    // GET: /Appointments/Slots?veterinarianId=1&clinicServiceId=2&date=2026-12-15  (form içi boş saatler)
    [HttpGet]
    public async Task<IActionResult> Slots(int veterinarianId, int clinicServiceId, DateOnly date)
    {
        var slots = await _appointments.GetAvailableSlotsAsync(veterinarianId, clinicServiceId, date, HttpContext.RequestAborted);
        return Json(slots.Select(s => s.ToString("HH:mm")));
    }

    private async Task PopulateOptionsAsync(AppointmentCreateViewModel model)
    {
        var userId = CurrentUserId;
        var pets = await _db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == userId)
            .OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Name, p.Species })
            .ToListAsync();

        model.Pets = new SelectList(
            pets.Select(p => new { p.Id, Label = $"{p.Name} ({p.Species})" }),
            "Id", "Label", model.PetId);

        model.Services = await _appointments.GetBookableServicesAsync(HttpContext.RequestAborted);

        var vets = model.ClinicServiceId is int serviceId
            ? await _appointments.GetVeterinariansForServiceAsync(serviceId, HttpContext.RequestAborted)
            : new List<Veterinarian>();

        model.Veterinarians = new SelectList(
            vets.Select(v => new { v.Id, Label = $"{v.FullName} — {v.Specialization}" }),
            "Id", "Label", model.VeterinarianId);
    }
}
