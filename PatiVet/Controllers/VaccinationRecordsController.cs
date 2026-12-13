using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Controllers;

/// <summary>
/// Üye paneli: evcil hayvana bağlı aşı kayıtları CRUD. Aşı kaydına erişim, bağlı olduğu evcil hayvanın
/// sahibinin oturumdaki üye olmasına bağlıdır; aksi hâlde 404 döner.
/// </summary>
[Authorize(Roles = AppRoles.Member)]
public class VaccinationRecordsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VaccinationRecordsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;

    // GET: /VaccinationRecords?petId=5
    public async Task<IActionResult> Index(int petId)
    {
        var userId = CurrentUserId;
        var pet = await _db.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
                .ThenInclude(v => v.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == userId);

        return pet is null ? NotFound() : View(pet);
    }

    // GET: /VaccinationRecords/Create?petId=5
    public async Task<IActionResult> Create(int petId)
    {
        var pet = await FindOwnPetAsync(petId);
        if (pet is null)
            return NotFound();

        var model = new VaccinationRecord
        {
            PetId = pet.Id,
            AdministeredDate = DateOnly.FromDateTime(DateTime.Today)
        };

        await PopulateFormDataAsync(pet, model.VeterinarianId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("PetId,VeterinarianId,VaccineName,AdministeredDate,NextDueDate,Notes")] VaccinationRecord record)
    {
        // Sahiplik: formdaki PetId'nin oturumdaki üyeye ait olduğu doğrulanır.
        var pet = await FindOwnPetAsync(record.PetId);
        if (pet is null)
            return NotFound();

        await ValidateRecordAsync(record);
        if (!ModelState.IsValid)
        {
            await PopulateFormDataAsync(pet, record.VeterinarianId);
            return View(record);
        }

        record.VaccineName = record.VaccineName.Trim();
        record.Notes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes.Trim();
        _db.VaccinationRecords.Add(record);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} için \"{record.VaccineName}\" aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { petId = pet.Id });
    }

    // GET: /VaccinationRecords/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
            return NotFound();

        var record = await FindOwnRecordAsync(id.Value, tracking: false);
        if (record?.Pet is null)
            return NotFound();

        await PopulateFormDataAsync(record.Pet, record.VeterinarianId);
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,VeterinarianId,VaccineName,AdministeredDate,NextDueDate,Notes")] VaccinationRecord record)
    {
        if (id != record.Id)
            return NotFound();

        var existing = await FindOwnRecordAsync(id, tracking: true);
        if (existing?.Pet is null)
            return NotFound();

        // Kayıt başka bir hayvana taşınamaz; PetId her zaman mevcut kayıttan alınır.
        record.PetId = existing.PetId;
        await ValidateRecordAsync(record);
        if (!ModelState.IsValid)
        {
            record.Pet = existing.Pet;
            await PopulateFormDataAsync(existing.Pet, record.VeterinarianId);
            return View(record);
        }

        existing.VeterinarianId = record.VeterinarianId;
        existing.VaccineName = record.VaccineName.Trim();
        existing.AdministeredDate = record.AdministeredDate;
        existing.NextDueDate = record.NextDueDate;
        existing.Notes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes.Trim();
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{existing.VaccineName}\" aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { petId = existing.PetId });
    }

    // GET: /VaccinationRecords/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var record = await FindOwnRecordAsync(id.Value, tracking: false);
        return record is null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var record = await FindOwnRecordAsync(id, tracking: true);
        if (record is null)
            return NotFound();

        var petId = record.PetId;
        var name = record.VaccineName;
        _db.VaccinationRecords.Remove(record);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{name}\" aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { petId });
    }

    private Task<Pet?> FindOwnPetAsync(int petId)
    {
        var userId = CurrentUserId;
        return _db.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == userId);
    }

    private Task<VaccinationRecord?> FindOwnRecordAsync(int id, bool tracking)
    {
        var userId = CurrentUserId;
        var query = tracking ? _db.VaccinationRecords : _db.VaccinationRecords.AsNoTracking();
        return query
            .Include(r => r.Pet)
            .Include(r => r.Veterinarian)
            .FirstOrDefaultAsync(r => r.Id == id && r.Pet!.OwnerId == userId);
    }

    private async Task ValidateRecordAsync(VaccinationRecord record)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        if (record.AdministeredDate > today)
            ModelState.AddModelError(nameof(VaccinationRecord.AdministeredDate), "Uygulama tarihi gelecekte olamaz.");

        if (record.NextDueDate is not null && record.NextDueDate <= record.AdministeredDate)
            ModelState.AddModelError(nameof(VaccinationRecord.NextDueDate), "Bir sonraki doz tarihi, uygulama tarihinden sonra olmalıdır.");

        if (record.VeterinarianId is not null &&
            !await _db.Veterinarians.AnyAsync(v => v.Id == record.VeterinarianId))
        {
            ModelState.AddModelError(nameof(VaccinationRecord.VeterinarianId), "Geçerli bir veteriner hekim seçiniz.");
        }
    }

    private async Task PopulateFormDataAsync(Pet pet, int? selectedVeterinarianId)
    {
        var vets = await _db.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsActive || v.Id == selectedVeterinarianId)
            .OrderBy(v => v.FullName)
            .Select(v => new { v.Id, Name = v.FullName + " (" + v.Specialization + ")" })
            .ToListAsync();

        ViewData["PetId"] = pet.Id;
        ViewData["PetName"] = pet.Name;
        ViewData["Veterinarians"] = new SelectList(vets, "Id", "Name", selectedVeterinarianId);
    }
}
