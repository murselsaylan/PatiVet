using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;

namespace PatiVet.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ClinicsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /Admin/Clinics
    public async Task<IActionResult> Index(string? q)
    {
        var query = _db.Clinics
            .AsNoTracking()
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(c => c.Name.Contains(term) || c.Address.Contains(term));
        }

        ViewData["Query"] = q;
        return View(await query.OrderBy(c => c.Name).ToListAsync());
    }

    // GET: /Admin/Clinics/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        var clinic = await _db.Clinics
            .AsNoTracking()
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);

        return clinic is null ? NotFound() : View(clinic);
    }

    // GET: /Admin/Clinics/Create
    public IActionResult Create()
    {
        return View(new Clinic());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Address,Phone,Email,Description,OpeningTime,ClosingTime")] Clinic clinic)
    {
        ValidateWorkingHours(clinic);
        if (!ModelState.IsValid)
            return View(clinic);

        Normalize(clinic);
        _db.Clinics.Add(clinic);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{clinic.Name}\" kliniği oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Clinics/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
            return NotFound();

        var clinic = await _db.Clinics.FindAsync(id);
        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Id,Name,Address,Phone,Email,Description,OpeningTime,ClosingTime")] Clinic clinic)
    {
        if (id != clinic.Id)
            return NotFound();

        ValidateWorkingHours(clinic);
        if (!ModelState.IsValid)
            return View(clinic);

        var existing = await _db.Clinics.FindAsync(id);
        if (existing is null)
            return NotFound();

        Normalize(clinic);
        existing.Name = clinic.Name;
        existing.Address = clinic.Address;
        existing.Phone = clinic.Phone;
        existing.Email = clinic.Email;
        existing.Description = clinic.Description;
        existing.OpeningTime = clinic.OpeningTime;
        existing.ClosingTime = clinic.ClosingTime;

        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{existing.Name}\" kliniği güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Admin/Clinics/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var clinic = await _db.Clinics
            .AsNoTracking()
            .Include(c => c.Services)
            .Include(c => c.Veterinarians)
            .FirstOrDefaultAsync(c => c.Id == id);

        return clinic is null ? NotFound() : View(clinic);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var clinic = await _db.Clinics.FindAsync(id);
        if (clinic is null)
            return NotFound();

        // Hekim kaydı (Restrict) veya randevusu olan hizmeti bulunan klinik silinemez.
        if (await _db.Veterinarians.AnyAsync(v => v.ClinicId == id))
        {
            TempData["Error"] = "Bu klinikte kayıtlı veteriner hekimler bulunduğu için klinik silinemez. Önce hekimleri başka bir kliniğe taşıyın veya silin.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        if (await _db.Appointments.AnyAsync(a => a.ClinicService != null && a.ClinicService.ClinicId == id))
        {
            TempData["Error"] = "Bu kliniğin hizmetlerine ait randevular bulunduğu için klinik silinemez.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        _db.Clinics.Remove(clinic);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"\"{clinic.Name}\" kliniği silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidateWorkingHours(Clinic clinic)
    {
        if (clinic.ClosingTime <= clinic.OpeningTime)
            ModelState.AddModelError(nameof(Clinic.ClosingTime), "Kapanış saati açılış saatinden sonra olmalıdır.");
    }

    private static void Normalize(Clinic clinic)
    {
        clinic.Name = clinic.Name.Trim();
        clinic.Address = clinic.Address.Trim();
        clinic.Phone = clinic.Phone.Trim();
        clinic.Email = string.IsNullOrWhiteSpace(clinic.Email) ? null : clinic.Email.Trim();
        clinic.Description = string.IsNullOrWhiteSpace(clinic.Description) ? null : clinic.Description.Trim();
    }
}
