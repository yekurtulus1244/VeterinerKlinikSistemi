using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.DTOs;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinariansController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var vets = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .Include(v => v.Availabilities)
            .ToListAsync();

        return View(vets);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.Services = await _context.Services.ToListAsync();
        return View(new VeterinarianCreateDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinarianCreateDto dto)
    {
        ViewBag.Services = await _context.Services.ToListAsync();

        if (!ModelState.IsValid)
            return View(dto);

        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic == null)
        {
            ModelState.AddModelError("", "Sistemde klinik bulunamadı.");
            return View(dto);
        }

        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser != null)
        {
            ModelState.AddModelError("Email", "Bu e-posta adresi zaten kayıtlı.");
            return View(dto);
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            FullName = dto.FullName,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            return View(dto);
        }

        await _userManager.AddToRoleAsync(user, "Veteriner");

        var vet = new Veterinarian
        {
            UserId = user.Id,
            Specialty = dto.Specialty,
            Bio = dto.Bio,
            ClinicId = clinic.Id
        };
        _context.Veterinarians.Add(vet);
        await _context.SaveChangesAsync();

        foreach (var serviceId in dto.SelectedServiceIds)
        {
            _context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = vet.Id,
                ServiceId = serviceId
            });
        }

        foreach (var day in dto.SelectedDays)
        {
            _context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = vet.Id,
                DayOfWeek = day,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime
            });
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Veteriner hekim başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet != null)
        {
            var hasAppointments = await _context.Appointments.AnyAsync(a => a.VeterinarianId == id);
            if (hasAppointments)
            {
                TempData["Error"] = "Bu hekime ait randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var user = vet.User;
            _context.Veterinarians.Remove(vet);
            await _context.SaveChangesAsync();

            if (user != null)
                await _userManager.DeleteAsync(user);

            TempData["Success"] = "Veteriner hekim kaydı silindi.";
        }
        return RedirectToAction(nameof(Index));
    }
}