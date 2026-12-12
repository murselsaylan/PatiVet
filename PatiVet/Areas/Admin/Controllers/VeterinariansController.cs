using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Models.ViewModels;

namespace PatiVet.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinariansController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET: /Admin/Veterinarians?clinicId=1&q=cerrahi&onlyActive=true
    public async Task<IActionResult> Index(int? clinicId, string? q, bool onlyActive = false)
    {
        var query = _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .AsQueryable();

        if (clinicId.HasValue)
            query = query.Where(v => v.ClinicId == clinicId.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(v => v.FullName.Contains(term) || v.Specialization.Contains(term) || v.Email.Contains(term));
        }

        if (onlyActive)
            query = query.Where(v => v.IsActive);

        ViewData["Query"] = q;
        ViewData["OnlyActive"] = onlyActive;
        await PopulateClinicsAsync(clinicId);

        var vets = await query
            .OrderBy(v => v.Clinic!.Name)
            .ThenBy(v => v.FullName)
            .ToListAsync();

        return View(vets);
    }

    // GET: /Admin/Veterinarians/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        var vet = await _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.ClinicService)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        ViewData["AppointmentCount"] = await _db.Appointments.CountAsync(a => a.VeterinarianId == vet.Id);
        if (vet.UserId is not null)
        {
            var user = await _db.Users.AsNoTracking()
                .Where(u => u.Id == vet.UserId)
                .Select(u => new { u.FirstName, u.LastName, u.Email })
                .FirstOrDefaultAsync();
            if (user is not null)
                ViewData["LinkedUser"] = $"{user.FirstName} {user.LastName} ({user.Email})";
        }

        return View(vet);
    }

    // GET: /Admin/Veterinarians/Create?clinicId=1
    public async Task<IActionResult> Create(int? clinicId)
    {
        if (!await _db.Clinics.AnyAsync())
        {
            TempData["Error"] = "Hekim ekleyebilmek için önce bir klinik oluşturmalısınız.";
            return RedirectToAction("Create", "Clinics");
        }

        var model = new VeterinarianFormViewModel();
        if (clinicId.HasValue)
            model.ClinicId = clinicId.Value;

        await PopulateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianFormViewModel model)
    {
        model.Id = 0;
        await ValidateAsync(model);
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model);
            return View(model);
        }

        // Hesap oluşturma ve hekim kaydı birlikte başarılı olmalı (UserManager aynı DbContext'i kullanır).
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var userId = model.UserId;
        if (model.CreateAccount)
        {
            userId = await CreateAccountAsync(model);
            if (userId is null)
            {
                await PopulateLookupsAsync(model);
                return View(model);
            }
        }

        var vet = new Veterinarian();
        ApplyForm(vet, model, userId);
        foreach (var serviceId in model.SelectedServiceIds)
            vet.VeterinarianServices.Add(new VeterinarianService { ClinicServiceId = serviceId });

        _db.Veterinarians.Add(vet);
        await _db.SaveChangesAsync();

        if (userId is not null)
            await EnsureVeterinarianRoleAsync(userId);

        await transaction.CommitAsync();

        TempData["Success"] = $"\"{vet.FullName}\" eklendi. Şimdi müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Details), new { id = vet.Id });
    }

    // GET: /Admin/Veterinarians/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
            return NotFound();

        var vet = await _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        var model = new VeterinarianFormViewModel
        {
            Id = vet.Id,
            ClinicId = vet.ClinicId,
            FullName = vet.FullName,
            Email = vet.Email,
            Phone = vet.Phone,
            Specialization = vet.Specialization,
            Bio = vet.Bio,
            IsActive = vet.IsActive,
            UserId = vet.UserId,
            SelectedServiceIds = vet.VeterinarianServices.Select(vs => vs.ClinicServiceId).ToList()
        };

        await PopulateLookupsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        var vet = await _db.Veterinarians
            .Include(v => v.VeterinarianServices)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        await ValidateAsync(model);
        if (!ModelState.IsValid)
        {
            await PopulateLookupsAsync(model);
            return View(model);
        }

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var previousUserId = vet.UserId;
        var userId = model.UserId;
        if (model.CreateAccount)
        {
            userId = await CreateAccountAsync(model);
            if (userId is null)
            {
                await PopulateLookupsAsync(model);
                return View(model);
            }
        }

        ApplyForm(vet, model, userId);

        // Hizmet eşleştirmelerini formdaki seçimle senkronize et.
        var selected = model.SelectedServiceIds.ToHashSet();
        var toRemove = vet.VeterinarianServices.Where(vs => !selected.Contains(vs.ClinicServiceId)).ToList();
        foreach (var vs in toRemove)
            vet.VeterinarianServices.Remove(vs);

        var current = vet.VeterinarianServices.Select(vs => vs.ClinicServiceId).ToHashSet();
        foreach (var serviceId in selected.Where(s => !current.Contains(s)))
            vet.VeterinarianServices.Add(new VeterinarianService { VeterinarianId = vet.Id, ClinicServiceId = serviceId });

        await _db.SaveChangesAsync();

        if (previousUserId != userId)
        {
            if (previousUserId is not null)
                await ReleaseVeterinarianRoleAsync(previousUserId);
            if (userId is not null)
                await EnsureVeterinarianRoleAsync(userId);
        }

        await transaction.CommitAsync();

        TempData["Success"] = $"\"{vet.FullName}\" güncellendi.";
        return RedirectToAction(nameof(Details), new { id = vet.Id });
    }

    // GET: /Admin/Veterinarians/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var vet = await _db.Veterinarians
            .AsNoTracking()
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        ViewData["AppointmentCount"] = await _db.Appointments.CountAsync(a => a.VeterinarianId == vet.Id);
        return View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _db.Veterinarians.FindAsync(id);
        if (vet is null)
            return NotFound();

        // Randevular hekime Restrict ile bağlı; geçmiş kayıtları korumak için silmek yerine pasifleştirilir.
        if (await _db.Appointments.AnyAsync(a => a.VeterinarianId == id))
        {
            TempData["Error"] = "Bu hekime ait randevular bulunduğu için hekim silinemez. Bunun yerine hekimi düzenleyip pasif hâle getirebilirsiniz.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        var userId = vet.UserId;
        _db.Veterinarians.Remove(vet);
        await _db.SaveChangesAsync();

        if (userId is not null)
            await ReleaseVeterinarianRoleAsync(userId);

        TempData["Success"] = $"\"{vet.FullName}\" silindi.";
        return RedirectToAction(nameof(Index));
    }

    private static void ApplyForm(Veterinarian vet, VeterinarianFormViewModel model, string? userId)
    {
        vet.ClinicId = model.ClinicId;
        vet.FullName = model.FullName;
        vet.Email = model.Email;
        vet.Phone = model.Phone;
        vet.Specialization = model.Specialization;
        vet.Bio = model.Bio;
        vet.IsActive = model.IsActive;
        vet.UserId = userId;
    }

    private async Task ValidateAsync(VeterinarianFormViewModel model)
    {
        model.FullName = (model.FullName ?? string.Empty).Trim();
        model.Email = (model.Email ?? string.Empty).Trim();
        model.Specialization = (model.Specialization ?? string.Empty).Trim();
        model.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        model.Bio = string.IsNullOrWhiteSpace(model.Bio) ? null : model.Bio.Trim();
        model.UserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId;
        model.SelectedServiceIds = (model.SelectedServiceIds ?? new List<int>()).Distinct().ToList();

        if (model.ClinicId > 0 && !await _db.Clinics.AnyAsync(c => c.Id == model.ClinicId))
            ModelState.AddModelError(nameof(model.ClinicId), "Seçilen klinik bulunamadı.");

        if (model.Email.Length > 0 &&
            await _db.Veterinarians.AnyAsync(v => v.Email == model.Email && v.Id != model.Id))
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle kayıtlı başka bir hekim var.");
        }

        // Hizmetler yalnızca hekimin çalıştığı klinikten seçilebilir.
        if (model.SelectedServiceIds.Count > 0)
        {
            var validCount = await _db.ClinicServices
                .CountAsync(s => model.SelectedServiceIds.Contains(s.Id) && s.ClinicId == model.ClinicId);
            if (validCount != model.SelectedServiceIds.Count)
                ModelState.AddModelError(nameof(model.SelectedServiceIds), "Seçilen hizmetler hekimin çalıştığı kliniğe ait olmalıdır.");
        }

        if (model.CreateAccount)
        {
            if (model.UserId is not null)
                ModelState.AddModelError(nameof(model.UserId), "Mevcut bir hesap seçtiyseniz yeni hesap oluşturamazsınız.");

            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "Yeni hesap için şifre zorunludur.");

            if (model.Email.Length > 0 && await _userManager.FindByEmailAsync(model.Email) is not null)
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresiyle kayıtlı bir kullanıcı hesabı zaten var. Hesabı listeden seçebilirsiniz.");
        }
        else
        {
            // Yeni hesap oluşturulmuyorsa şifre alanı kullanılmaz; doğrulama hatası üretmemeli.
            ModelState.Remove(nameof(model.Password));
            model.Password = null;
        }

        if (!model.CreateAccount && model.UserId is not null)
        {
            if (!await _db.Users.AnyAsync(u => u.Id == model.UserId))
                ModelState.AddModelError(nameof(model.UserId), "Seçilen kullanıcı hesabı bulunamadı.");
            else if (await _db.Veterinarians.AnyAsync(v => v.UserId == model.UserId && v.Id != model.Id))
                ModelState.AddModelError(nameof(model.UserId), "Bu kullanıcı hesabı başka bir hekime bağlı.");
        }
    }

    private async Task<string?> CreateAccountAsync(VeterinarianFormViewModel model)
    {
        var (firstName, lastName) = SplitName(model.FullName);
        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName
        };

        var result = await _userManager.CreateAsync(user, model.Password!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(nameof(model.Password), error.Description);
            return null;
        }

        return user.Id;
    }

    /// <summary>"Vet. Hek. Ayşe Yılmaz" → ("Ayşe", "Yılmaz"); unvanlar (nokta ile biten kelimeler) atlanır.</summary>
    private static (string FirstName, string LastName) SplitName(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.EndsWith('.'))
            .ToList();

        if (parts.Count == 0)
            parts.Add(fullName.Trim());

        var lastName = parts.Count > 1 ? parts[^1] : "-";
        var firstName = string.Join(' ', parts.Take(parts.Count > 1 ? parts.Count - 1 : 1));

        static string Limit(string value) => value.Length > 60 ? value[..60] : value;
        return (Limit(firstName), Limit(lastName));
    }

    private async Task EnsureVeterinarianRoleAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is not null && !await _userManager.IsInRoleAsync(user, AppRoles.Veterinarian))
            await _userManager.AddToRoleAsync(user, AppRoles.Veterinarian);
    }

    /// <summary>Kullanıcı artık hiçbir hekime bağlı değilse Veteriner rolünü kaldırır.</summary>
    private async Task ReleaseVeterinarianRoleAsync(string userId)
    {
        if (await _db.Veterinarians.AnyAsync(v => v.UserId == userId))
            return;

        var user = await _userManager.FindByIdAsync(userId);
        if (user is not null && await _userManager.IsInRoleAsync(user, AppRoles.Veterinarian))
            await _userManager.RemoveFromRoleAsync(user, AppRoles.Veterinarian);
    }

    private async Task PopulateLookupsAsync(VeterinarianFormViewModel model)
    {
        await PopulateClinicsAsync(model.ClinicId > 0 ? model.ClinicId : null);

        ViewData["Services"] = await _db.ClinicServices
            .AsNoTracking()
            .Include(s => s.Clinic)
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();

        // Başka bir hekime bağlı olmayan ve Admin olmayan kullanıcılar listelenir.
        var linkedUserIds = await _db.Veterinarians
            .Where(v => v.UserId != null && v.Id != model.Id)
            .Select(v => v.UserId!)
            .ToListAsync();
        var adminIds = (await _userManager.GetUsersInRoleAsync(AppRoles.Admin))
            .Select(u => u.Id)
            .ToHashSet();

        var users = await _db.Users
            .AsNoTracking()
            .Where(u => !linkedUserIds.Contains(u.Id))
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.Email })
            .ToListAsync();

        var items = users
            .Where(u => !adminIds.Contains(u.Id))
            .Select(u => new { u.Id, Text = $"{u.FirstName} {u.LastName} ({u.Email})" });

        ViewData["Users"] = new SelectList(items, "Id", "Text", model.UserId);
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
