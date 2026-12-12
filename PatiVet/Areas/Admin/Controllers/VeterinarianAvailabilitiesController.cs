using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class VeterinarianAvailabilitiesController : Controller
{
    private readonly ApplicationDbContext _db;

    public VeterinarianAvailabilitiesController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /Admin/VeterinarianAvailabilities?veterinarianId=1
    public async Task<IActionResult> Index(int veterinarianId)
    {
        var vet = await _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        return vet is null ? NotFound() : View(vet);
    }

    // GET: /Admin/VeterinarianAvailabilities/Create?veterinarianId=1
    public async Task<IActionResult> Create(int veterinarianId)
    {
        var vet = await LoadVeterinarianAsync(veterinarianId);
        if (vet is null)
            return NotFound();

        var model = new VeterinarianAvailability
        {
            VeterinarianId = vet.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = vet.Clinic?.OpeningTime ?? new TimeOnly(9, 0),
            EndTime = vet.Clinic?.ClosingTime ?? new TimeOnly(17, 0),
            IsAvailable = true
        };

        PopulateFormData(vet, model.DayOfWeek);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VeterinarianId,DayOfWeek,StartTime,EndTime,IsAvailable")] VeterinarianAvailability availability)
    {
        var vet = await LoadVeterinarianAsync(availability.VeterinarianId);
        if (vet is null)
            return NotFound();

        await ValidateAvailabilityAsync(availability, vet);
        if (!ModelState.IsValid)
        {
            PopulateFormData(vet, availability.DayOfWeek);
            return View(availability);
        }

        _db.VeterinarianAvailabilities.Add(availability);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{TurkishDays.Name(availability.DayOfWeek)} {availability.StartTime:HH:mm}–{availability.EndTime:HH:mm} müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Index), new { veterinarianId = vet.Id });
    }

    // GET: /Admin/VeterinarianAvailabilities/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
            return NotFound();

        var availability = await _db.VeterinarianAvailabilities.FindAsync(id);
        if (availability is null)
            return NotFound();

        var vet = await LoadVeterinarianAsync(availability.VeterinarianId);
        if (vet is null)
            return NotFound();

        PopulateFormData(vet, availability.DayOfWeek);
        return View(availability);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,DayOfWeek,StartTime,EndTime,IsAvailable")] VeterinarianAvailability availability)
    {
        if (id != availability.Id)
            return NotFound();

        var existing = await _db.VeterinarianAvailabilities.FindAsync(id);
        if (existing is null)
            return NotFound();

        // Hekim bilgisi formdan değil, mevcut kayıttan alınır (başka hekime taşınamaz).
        availability.VeterinarianId = existing.VeterinarianId;
        var vet = await LoadVeterinarianAsync(existing.VeterinarianId);
        if (vet is null)
            return NotFound();

        await ValidateAvailabilityAsync(availability, vet);
        if (!ModelState.IsValid)
        {
            PopulateFormData(vet, availability.DayOfWeek);
            return View(availability);
        }

        existing.DayOfWeek = availability.DayOfWeek;
        existing.StartTime = availability.StartTime;
        existing.EndTime = availability.EndTime;
        existing.IsAvailable = availability.IsAvailable;
        await _db.SaveChangesAsync();

        TempData["Success"] = "Müsaitlik aralığı güncellendi.";
        return RedirectToAction(nameof(Index), new { veterinarianId = vet.Id });
    }

    // GET: /Admin/VeterinarianAvailabilities/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var availability = await _db.VeterinarianAvailabilities
            .AsNoTracking()
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        return availability is null ? NotFound() : View(availability);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var availability = await _db.VeterinarianAvailabilities.FindAsync(id);
        if (availability is null)
            return NotFound();

        var veterinarianId = availability.VeterinarianId;
        _db.VeterinarianAvailabilities.Remove(availability);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Index), new { veterinarianId });
    }

    private Task<Veterinarian?> LoadVeterinarianAsync(int veterinarianId) =>
        _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

    private async Task ValidateAvailabilityAsync(VeterinarianAvailability availability, Veterinarian vet)
    {
        if (!Enum.IsDefined(availability.DayOfWeek))
            ModelState.AddModelError(nameof(VeterinarianAvailability.DayOfWeek), "Geçerli bir gün seçiniz.");

        if (availability.EndTime <= availability.StartTime)
        {
            ModelState.AddModelError(nameof(VeterinarianAvailability.EndTime), "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }

        if (vet.Clinic is not null &&
            (availability.StartTime < vet.Clinic.OpeningTime || availability.EndTime > vet.Clinic.ClosingTime))
        {
            ModelState.AddModelError(string.Empty,
                $"Müsaitlik aralığı klinik çalışma saatleri ({vet.Clinic.OpeningTime:HH:mm}–{vet.Clinic.ClosingTime:HH:mm}) içinde olmalıdır.");
        }

        // Aynı hekimin aynı gündeki diğer aralıklarıyla çakışma kontrolü (bellekte, TimeOnly karşılaştırması).
        var sameDay = await _db.VeterinarianAvailabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == availability.VeterinarianId
                        && a.DayOfWeek == availability.DayOfWeek
                        && a.Id != availability.Id)
            .ToListAsync();

        var overlap = sameDay.FirstOrDefault(a => a.StartTime < availability.EndTime && availability.StartTime < a.EndTime);
        if (overlap is not null)
        {
            ModelState.AddModelError(string.Empty,
                $"Bu aralık, {TurkishDays.Name(overlap.DayOfWeek)} günü tanımlı {overlap.StartTime:HH:mm}–{overlap.EndTime:HH:mm} aralığıyla çakışıyor.");
        }
    }

    private void PopulateFormData(Veterinarian vet, DayOfWeek selectedDay)
    {
        ViewData["VeterinarianId"] = vet.Id;
        ViewData["VeterinarianName"] = vet.FullName;
        ViewData["ClinicHours"] = vet.Clinic is null
            ? null
            : $"{vet.Clinic.OpeningTime:HH:mm} – {vet.Clinic.ClosingTime:HH:mm}";
        ViewData["Days"] = TurkishDays.ToSelectList(selectedDay);
    }
}
