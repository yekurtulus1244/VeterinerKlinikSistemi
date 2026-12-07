using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var services = await _context.Services.Include(s => s.Clinic).ToListAsync();
        return View(services);
    }

    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Service service)
    {
        var clinic = await _context.Clinics.FirstOrDefaultAsync();
        if (clinic == null)
        {
            ModelState.AddModelError("", "Sistemde tanımlı klinik bulunamadı.");
            return View(service);
        }

        service.ClinicId = clinic.Id;

        if (ModelState.IsValid)
        {
            _context.Services.Add(service);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Yeni hizmet başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(service);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var service = await _context.Services.FindAsync(id);
        if (service == null) return NotFound();

        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Service service)
    {
        if (id != service.Id) return NotFound();

        if (ModelState.IsValid)
        {
            _context.Update(service);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Hizmet bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }
        return View(service);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _context.Services.FindAsync(id);
        if (service != null)
        {
            var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
            if (hasAppointments)
            {
                TempData["Error"] = "Bu hizmete ait randevular bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var vetServices = _context.VeterinarianServices.Where(vs => vs.ServiceId == id);
            _context.VeterinarianServices.RemoveRange(vetServices);
            _context.Services.Remove(service);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Hizmet silindi.";
        }
        return RedirectToAction(nameof(Index));
    }
}