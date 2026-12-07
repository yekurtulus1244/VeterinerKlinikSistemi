using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize]
public class VaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VaccinationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && pet.OwnerId != userId)
        {
            return Forbid();
        }

        ViewBag.PetName = pet.Name;
        var model = new Vaccination
        {
            PetId = petId,
            DateAdministered = DateTime.Today,
            NextDueDate = DateTime.Today.AddYears(1)
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Vaccination vaccination)
    {
        var pet = await _context.Pets.FindAsync(vaccination.PetId);
        if (pet == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && pet.OwnerId != userId)
        {
            return Forbid();
        }

        ModelState.Remove(nameof(Vaccination.Pet));

        if (ModelState.IsValid)
        {
            _context.Vaccinations.Add(vaccination);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Aşı kaydı eklendi.";
            return RedirectToAction("Details", "Pets", new { id = vaccination.PetId });
        }

        ViewBag.PetName = pet.Name;
        return View(vaccination);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var vaccination = await _context.Vaccinations
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vaccination == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && vaccination.Pet?.OwnerId != userId)
        {
            return Forbid();
        }

        int petId = vaccination.PetId;
        _context.Vaccinations.Remove(vaccination);
        await _context.SaveChangesAsync();
        TempData["Success"] = "Aşı kaydı silindi.";

        return RedirectToAction("Details", "Pets", new { id = petId });
    }
}