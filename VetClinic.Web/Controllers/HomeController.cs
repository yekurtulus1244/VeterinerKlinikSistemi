using System.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        var services = await _context.Services.Take(6).ToListAsync();
        var veterinarians = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .ToListAsync();

        ViewBag.Clinic = clinic;
        ViewBag.Services = services;
        ViewBag.Veterinarians = veterinarians;

        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = _userManager.GetUserId(User);
            bool isStaff = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            ViewBag.PetCount = await _context.Pets
                .CountAsync(p => isStaff || p.OwnerId == userId);

            ViewBag.ActiveAppointmentCount = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .CountAsync(a =>
                    (a.Status == AppointmentStatus.Bekliyor || a.Status == AppointmentStatus.Onaylandi) &&
                    (User.IsInRole("Admin") ||
                     (User.IsInRole("Veteriner") && a.Veterinarian != null && a.Veterinarian.UserId == userId) ||
                     (a.Pet != null && a.Pet.OwnerId == userId)));

            var thirtyDaysLater = DateTime.Today.AddDays(30);
            ViewBag.UpcomingVaccinationCount = await _context.Vaccinations
                .Include(v => v.Pet)
                .CountAsync(v =>
                    v.NextDueDate.HasValue &&
                    v.NextDueDate.Value >= DateTime.Today &&
                    v.NextDueDate.Value <= thirtyDaysLater &&
                    (isStaff || (v.Pet != null && v.Pet.OwnerId == userId)));
        }

        return View();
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