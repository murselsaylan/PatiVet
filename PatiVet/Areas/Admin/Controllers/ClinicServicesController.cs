using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ClinicServicesController : Controller
{
    private readonly ApplicationDbContext _db;

    public ClinicServicesController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /Admin/ClinicServices?clinicId=1&q=aşı&onlyActive=true
    public async Task<IActionResult> Index(int? clinicId, string? q, bool onlyActive = false)
    {
        var query = _db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .AsQueryable();

        if (clinicId.HasValue)
            query = query.Where(s => s.ClinicId == clinicId.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(s => s.Name.Contains(term) || (s.Description != null && s.Description.Contains(term)));
        }

        if (onlyActive)
            query = query.Where(s => s.IsActive);

        ViewData["Query"] = q;
        ViewData["OnlyActive"] = onlyActive;
        await PopulateClinicsAsync(clinicId);

        var services = await query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();

        return View(services);
    }

    // GET: /Admin/ClinicServices/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        var service = await _db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .Include(s => s.VeterinarianServices)
                .ThenInclude(vs => vs.Veterinarian)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
            return NotFound();

        ViewData["AppointmentCount"] = await _db.Appointments.CountAsync(a => a.ClinicServiceId == service.Id);
        return View(service);
    }

    // GET: /Admin/ClinicServices/Create?clinicId=1
    public async Task<IActionResult> Create(int? clinicId)
    {
        if (!await _db.Clinics.AnyAsync())
        {
            TempData["Error"] = "Hizmet ekleyebilmek için önce bir klinik oluşturmalısınız.";
            return RedirectToAction("Create", "Clinics");
        }

        var model = new ClinicService();
        if (clinicId.HasValue)
            model.ClinicId = clinicId.Value;

        await PopulateClinicsAsync(clinicId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("ClinicId,Name,Description,DurationMinutes,Price,IsActive")] ClinicService service)
    {
        await ValidateServiceAsync(service);
        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync(service.ClinicId);
            return View(service);
        }

        _db.ClinicServices.Add(service);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{service.Name}\" hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/ClinicServices/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
            return NotFound();

        var service = await _db.ClinicServices.FindAsync(id);
        if (service is null)
            return NotFound();

        await PopulateClinicsAsync(service.ClinicId);
        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,ClinicId,Name,Description,DurationMinutes,Price,IsActive")] ClinicService service)
    {
        if (id != service.Id)
            return NotFound();

        await ValidateServiceAsync(service);
        if (!ModelState.IsValid)
        {
            await PopulateClinicsAsync(service.ClinicId);
            return View(service);
        }

        var existing = await _db.ClinicServices.FindAsync(id);
        if (existing is null)
            return NotFound();

        existing.ClinicId = service.ClinicId;
        existing.Name = service.Name;
        existing.Description = service.Description;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;
        existing.IsActive = service.IsActive;

        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{existing.Name}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/ClinicServices/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var service = await _db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (service is null)
            return NotFound();

        ViewData["AppointmentCount"] = await _db.Appointments.CountAsync(a => a.ClinicServiceId == service.Id);
        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await _db.ClinicServices.FindAsync(id);
        if (service is null)
            return NotFound();

        // Randevu kayıtları hizmete Restrict ile bağlı; geçmiş randevuları korumak için silmek yerine pasifleştirilir.
        if (await _db.Appointments.AnyAsync(a => a.ClinicServiceId == id))
        {
            TempData["Error"] = "Bu hizmete ait randevular bulunduğu için hizmet silinemez. Bunun yerine hizmeti düzenleyip pasif hâle getirebilirsiniz.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _db.ClinicServices.Remove(service);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{service.Name}\" hizmeti silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateServiceAsync(ClinicService service)
    {
        service.Name = (service.Name ?? string.Empty).Trim();
        service.Description = string.IsNullOrWhiteSpace(service.Description) ? null : service.Description.Trim();

        if (service.ClinicId > 0 && !await _db.Clinics.AnyAsync(c => c.Id == service.ClinicId))
            ModelState.AddModelError(nameof(ClinicService.ClinicId), "Seçilen klinik bulunamadı.");

        if (service.ClinicId > 0 && service.Name.Length > 0 &&
            await _db.ClinicServices.AnyAsync(s => s.ClinicId == service.ClinicId && s.Name == service.Name && s.Id != service.Id))
        {
            ModelState.AddModelError(nameof(ClinicService.Name), "Bu klinikte aynı isimde bir hizmet zaten var.");
        }
    }

    private async Task PopulateClinicsAsync(int? selectedId)
    {
        var clinics = await _db.Clinics
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync();

        ViewData["Clinics"] = new SelectList(clinics, "Id", "Name", selectedId);
    }
}
