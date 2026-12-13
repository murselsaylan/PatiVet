using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models.Entities;
using PatiVet.Models.Enums;
using PatiVet.Models.ViewModels;

namespace PatiVet.Controllers;

/// <summary>
/// Üye paneli: evcil hayvan CRUD. Her sorgu oturum açmış kullanıcının kimliğiyle filtrelenir;
/// başka bir üyenin hayvanına ait id URL'ye yazılsa bile kayıt bulunamaz (404).
/// </summary>
[Authorize(Roles = AppRoles.Member)]
public class PetsController : Controller
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB
    private const string UploadFolder = "uploads/pets";

    private static readonly Dictionary<string, string[]> AllowedPhotoTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new[] { "image/jpeg", "image/pjpeg" },
        [".jpeg"] = new[] { "image/jpeg", "image/pjpeg" },
        [".png"] = new[] { "image/png" },
        [".webp"] = new[] { "image/webp" }
    };

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<PetsController> _logger;

    public PetsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env,
        ILogger<PetsController> logger)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
        _logger = logger;
    }

    private string CurrentUserId => _userManager.GetUserId(User) ?? string.Empty;

    // GET: /Pets
    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId;
        var pets = await _db.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == userId)
            .Include(p => p.Vaccinations)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(pets);
    }

    // GET: /Pets/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id is null)
            return NotFound();

        var userId = CurrentUserId;
        var pet = await _db.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
                .ThenInclude(v => v.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);

        return pet is null ? NotFound() : View(pet);
    }

    // GET: /Pets/Create
    public IActionResult Create()
    {
        return View(new PetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PetFormViewModel model)
    {
        ValidateForm(model);
        if (!ModelState.IsValid)
            return View(model);

        var pet = new Pet
        {
            OwnerId = CurrentUserId,
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed.Trim(),
            BirthDate = model.BirthDate,
            WeightKg = model.WeightKg ?? 0,
            Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        if (model.Photo is not null && model.Photo.Length > 0)
            pet.PhotoPath = await SavePhotoAsync(model.Photo);

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"{pet.Name} evcil hayvanlarınıza eklendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    // GET: /Pets/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null)
            return NotFound();

        var pet = await FindOwnPetAsync(id.Value, tracking: false);
        if (pet is null)
            return NotFound();

        var model = new PetFormViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = pet.WeightKg,
            Notes = pet.Notes,
            ExistingPhotoPath = pet.PhotoPath
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, PetFormViewModel model)
    {
        if (id != model.Id)
            return NotFound();

        // Sahiplik kontrolü: kayıt yalnızca oturumdaki üyeye aitse güncellenir.
        var pet = await FindOwnPetAsync(id, tracking: true);
        if (pet is null)
            return NotFound();

        model.ExistingPhotoPath = pet.PhotoPath;
        ValidateForm(model);
        if (!ModelState.IsValid)
            return View(model);

        pet.Name = model.Name.Trim();
        pet.Species = model.Species.Trim();
        pet.Breed = model.Breed.Trim();
        pet.BirthDate = model.BirthDate;
        pet.WeightKg = model.WeightKg ?? pet.WeightKg;
        pet.Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim();

        string? oldPhotoToDelete = null;
        if (model.Photo is not null && model.Photo.Length > 0)
        {
            oldPhotoToDelete = pet.PhotoPath;
            pet.PhotoPath = await SavePhotoAsync(model.Photo);
        }
        else if (model.RemovePhoto && pet.PhotoPath is not null)
        {
            oldPhotoToDelete = pet.PhotoPath;
            pet.PhotoPath = null;
        }

        await _db.SaveChangesAsync();
        DeletePhotoFile(oldPhotoToDelete);

        TempData["Success"] = $"{pet.Name} bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id = pet.Id });
    }

    // GET: /Pets/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null)
            return NotFound();

        var userId = CurrentUserId;
        var pet = await _db.Pets
            .AsNoTracking()
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);
        if (pet is null)
            return NotFound();

        ViewData["ActiveAppointmentCount"] = pet.Appointments.Count(a => IsActiveStatus(a.Status));
        return View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await FindOwnPetAsync(id, tracking: true);
        if (pet is null)
            return NotFound();

        var hasActiveAppointment = await _db.Appointments
            .AnyAsync(a => a.PetId == pet.Id
                           && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved));
        if (hasActiveAppointment)
        {
            TempData["Error"] = $"{pet.Name} için bekleyen veya onaylanmış randevu olduğundan kayıt silinemez. Önce randevuyu iptal ediniz.";
            return RedirectToAction(nameof(Details), new { id = pet.Id });
        }

        var photoPath = pet.PhotoPath;
        var name = pet.Name;
        _db.Pets.Remove(pet);
        await _db.SaveChangesAsync();
        DeletePhotoFile(photoPath);

        TempData["Success"] = $"{name} kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private Task<Pet?> FindOwnPetAsync(int id, bool tracking)
    {
        var userId = CurrentUserId;
        var query = tracking ? _db.Pets : _db.Pets.AsNoTracking();
        return query.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == userId);
    }

    private static bool IsActiveStatus(AppointmentStatus status) =>
        status is AppointmentStatus.Pending or AppointmentStatus.Approved;

    private void ValidateForm(PetFormViewModel model)
    {
        if (model.BirthDate is not null && model.BirthDate > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(PetFormViewModel.BirthDate), "Doğum tarihi gelecekte olamaz.");

        var photo = model.Photo;
        if (photo is null || photo.Length == 0)
            return;

        if (photo.Length > MaxPhotoBytes)
        {
            ModelState.AddModelError(nameof(PetFormViewModel.Photo), "Fotoğraf en fazla 2 MB olabilir.");
            return;
        }

        var extension = Path.GetExtension(photo.FileName);
        if (string.IsNullOrEmpty(extension) || !AllowedPhotoTypes.TryGetValue(extension, out var contentTypes))
        {
            ModelState.AddModelError(nameof(PetFormViewModel.Photo), "Yalnızca JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");
            return;
        }

        if (!contentTypes.Contains(photo.ContentType, StringComparer.OrdinalIgnoreCase) || !HasImageSignature(photo))
            ModelState.AddModelError(nameof(PetFormViewModel.Photo), "Yüklenen dosya geçerli bir resim değil.");
    }

    /// <summary>
    /// Dosya uzantısı/Content-Type taklit edilebileceği için ilk baytlardaki imza (magic number) da kontrol edilir.
    /// </summary>
    private static bool HasImageSignature(IFormFile file)
    {
        Span<byte> header = stackalloc byte[12];
        using var stream = file.OpenReadStream();
        var read = stream.Read(header);
        if (read < 4)
            return false;

        // JPEG: FF D8 FF
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return true;

        // PNG: 89 50 4E 47
        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return true;

        // WEBP: "RIFF" .... "WEBP"
        return read >= 12
               && header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F'
               && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P';
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var folder = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(folder);

        // Kullanıcının dosya adı kullanılmaz; çakışma ve yol enjeksiyonuna karşı rastgele ad üretilir.
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(photo.FileName).ToLowerInvariant()}";
        var fullPath = Path.Combine(folder, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await photo.CopyToAsync(stream);
        }

        return $"/{UploadFolder}/{fileName}";
    }

    private void DeletePhotoFile(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) || !photoPath.StartsWith($"/{UploadFolder}/", StringComparison.Ordinal))
            return;

        var fileName = Path.GetFileName(photoPath);
        var fullPath = Path.Combine(_env.WebRootPath, "uploads", "pets", fileName);
        try
        {
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Evcil hayvan fotoğrafı silinemedi: {Path}", fullPath);
        }
    }
}
