using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiVet.Data;
using PatiVet.Models;
using PatiVet.Models.ViewModels;

namespace PatiVet.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeIndexViewModel
        {
            Clinic = await _db.Clinics.AsNoTracking().FirstOrDefaultAsync(),
            Services = await _db.ClinicServices.AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync(),
            Veterinarians = await _db.Veterinarians.AsNoTracking()
                .Where(v => v.IsActive)
                .OrderBy(v => v.FullName)
                .ToListAsync()
        };
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
