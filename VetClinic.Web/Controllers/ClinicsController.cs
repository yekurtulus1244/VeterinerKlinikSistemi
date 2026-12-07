using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var clinics = await _context.Clinics.ToListAsync();
        return View(clinics);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic == null) return NotFound();

        return View(clinic);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Clinic clinic)
    {
        if (id != clinic.Id) return NotFound();

        if (ModelState.IsValid)
        {
            _context.Update(clinic);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Klinik bilgileri başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(clinic);
    }
}