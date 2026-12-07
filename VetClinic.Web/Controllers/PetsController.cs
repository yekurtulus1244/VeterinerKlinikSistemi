using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        // Admin ve Veteriner tüm hayvanları görebilir, Müşteri sadece kendininkileri
        IQueryable<Pet> query = _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations);

        if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
        {
            query = query.Where(p => p.OwnerId == userId);
        }

        var pets = await query.ToListAsync();
        return View(pets);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var pet = await _context.Pets
            .Include(p => p.Owner)
            .Include(p => p.Vaccinations)
            .Include(p => p.Appointments).ThenInclude(a => a.Service)
            .Include(p => p.Appointments).ThenInclude(a => a.Veterinarian).ThenInclude(v => v!.User)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && pet.OwnerId != userId)
        {
            return Forbid();
        }

        return View(pet);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet pet)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();

        pet.OwnerId = userId;
        ModelState.Remove(nameof(Pet.OwnerId));
        ModelState.Remove(nameof(Pet.Owner));

        if (ModelState.IsValid)
        {
            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"{pet.Name} başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(pet);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var pet = await _context.Pets.FindAsync(id);
        if (pet == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && pet.OwnerId != userId)
        {
            return Forbid();
        }

        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pet pet)
    {
        if (id != pet.Id) return NotFound();

        var existingPet = await _context.Pets.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (existingPet == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && existingPet.OwnerId != userId)
        {
            return Forbid();
        }

        pet.OwnerId = existingPet.OwnerId;
        ModelState.Remove(nameof(Pet.OwnerId));
        ModelState.Remove(nameof(Pet.Owner));

        if (ModelState.IsValid)
        {
            _context.Update(pet);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _context.Pets.FindAsync(id);
        if (pet != null)
        {
            var userId = _userManager.GetUserId(User);
            if (!User.IsInRole("Admin") && pet.OwnerId != userId)
            {
                return Forbid();
            }

            var hasAppointments = await _context.Appointments.AnyAsync(a => a.PetId == id);
            if (hasAppointments)
            {
                TempData["Error"] = "Bu evcil hayvana ait randevu kayıtları bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Evcil hayvan kaydı silindi.";
        }
        return RedirectToAction(nameof(Index));
    }
}