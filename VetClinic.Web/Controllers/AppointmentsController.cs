using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Randevuları Listele + Durum Filtresi
    public async Task<IActionResult> Index(AppointmentStatus? status)
    {
        var userId = _userManager.GetUserId(User);

        IQueryable<Appointment> query = _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User);

        if (User.IsInRole("Veteriner") && !User.IsInRole("Admin"))
        {
            query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == userId);
        }
        else if (!User.IsInRole("Admin"))
        {
            query = query.Where(a => a.Pet != null && a.Pet.OwnerId == userId);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        ViewBag.SelectedStatus = status;

        var appointments = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    // Yeni Randevu Formu
    public async Task<IActionResult> Create()
    {
        var userId = _userManager.GetUserId(User);
        var pets = await _context.Pets
            .Where(p => User.IsInRole("Admin") || p.OwnerId == userId)
            .ToListAsync();

        if (!pets.Any())
        {
            TempData["Error"] = "Randevu alabilmek için önce en az bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Create", "Pets");
        }

        await PopulateDropdownsAsync(userId);
        return View(new Appointment
        {
            AppointmentDate = DateTime.Today.AddDays(1).AddHours(10)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Appointment appointment)
    {
        var userId = _userManager.GetUserId(User);

        ModelState.Remove(nameof(Appointment.Pet));
        ModelState.Remove(nameof(Appointment.Service));
        ModelState.Remove(nameof(Appointment.Veterinarian));
        ModelState.Remove(nameof(Appointment.Status));

        // 1. Geçmiş tarih kontrolü
        if (appointment.AppointmentDate <= DateTime.Now)
        {
            ModelState.AddModelError(nameof(Appointment.AppointmentDate), "Geçmiş bir tarih veya saat için randevu alınamaz.");
        }

        // 2. Seçilen hizmetin bilgilerini al
        var service = await _context.Services.FindAsync(appointment.ServiceId);
        if (service == null)
        {
            ModelState.AddModelError(nameof(Appointment.ServiceId), "Geçerli bir hizmet seçiniz.");
        }

        // 3. Veteriner hekim, hizmet yetkinliği, mesai saati ve çakışma kontrolleri
        var vet = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .Include(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == appointment.VeterinarianId);

        if (vet == null)
        {
            ModelState.AddModelError(nameof(Appointment.VeterinarianId), "Geçerli bir veteriner hekim seçiniz.");
        }
        else if (service != null)
        {
            if (vet.VeterinarianServices.Any() && !vet.VeterinarianServices.Any(vs => vs.ServiceId == service.Id))
            {
                ModelState.AddModelError(nameof(Appointment.VeterinarianId),
                    $"Dr. {vet.User?.FullName} seçilen '{service.Name}' hizmetini vermemektedir.");
            }

            var startTime = appointment.AppointmentDate.TimeOfDay;
            var endTime = startTime.Add(TimeSpan.FromMinutes(service.DurationMinutes));

            if (vet.Availabilities.Any())
            {
                var dayAvailability = vet.Availabilities
                    .FirstOrDefault(a => a.DayOfWeek == appointment.AppointmentDate.DayOfWeek);

                if (dayAvailability == null)
                {
                    ModelState.AddModelError(nameof(Appointment.AppointmentDate),
                        $"Dr. {vet.User?.FullName} seçilen günde çalışmamaktadır.");
                }
                else if (startTime < dayAvailability.StartTime || endTime > dayAvailability.EndTime)
                {
                    ModelState.AddModelError(nameof(Appointment.AppointmentDate),
                        $"Dr. {vet.User?.FullName} bu gün {dayAvailability.StartTime:hh\\:mm} - {dayAvailability.EndTime:hh\\:mm} saatleri arasında çalışmaktadır.");
                }
            }
            else if (startTime < TimeSpan.FromHours(9) || endTime > TimeSpan.FromHours(18))
            {
                ModelState.AddModelError(nameof(Appointment.AppointmentDate),
                    "Randevular klinik çalışma saatleri (09:00 - 18:00) içinde olmalıdır.");
            }

            // 4. ÇAKIŞMA KONTROLÜ
            var newStart = appointment.AppointmentDate;
            var newEnd = newStart.AddMinutes(service.DurationMinutes);

            var vetAppointments = await _context.Appointments
                .Include(a => a.Service)
                .Where(a => a.VeterinarianId == vet.Id &&
                            a.Status != AppointmentStatus.Reddedildi &&
                            a.AppointmentDate.Date == newStart.Date)
                .ToListAsync();

            bool hasConflict = vetAppointments.Any(existing =>
            {
                var existingDuration = existing.DurationMinutes > 0
                    ? existing.DurationMinutes
                    : (existing.Service?.DurationMinutes ?? 30);
                var existingStart = existing.AppointmentDate;
                var existingEnd = existingStart.AddMinutes(existingDuration);
                return newStart < existingEnd && newEnd > existingStart;
            });

            if (hasConflict)
            {
                ModelState.AddModelError(nameof(Appointment.AppointmentDate),
                    "Seçilen veteriner hekimin bu tarih ve saat aralığında başka bir randevusu bulunmaktadır. Lütfen farklı bir saat seçiniz.");
            }
        }

        if (ModelState.IsValid && service != null)
        {
            appointment.Status = AppointmentStatus.Bekliyor;
            appointment.DurationMinutes = service.DurationMinutes;
            appointment.Price = service.Price;

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Randevunuz başarıyla oluşturuldu ve hekim onayına gönderildi.";
            return RedirectToAction(nameof(Index));
        }

        await PopulateDropdownsAsync(userId);
        return View(appointment);
    }

    // Veteriner Hekim / Admin: Randevu Onayla
    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();

        if (!await CanManageAppointmentAsync(appointment)) return Forbid();

        appointment.Status = AppointmentStatus.Onaylandi;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Randevu onaylandı.";
        return RedirectToAction(nameof(Index));
    }

    // Veteriner Hekim / Admin: Muayene Tamamla ve Not Ekle (GET)
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Examine(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet).ThenInclude(p => p!.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();

        if (!await CanManageAppointmentAsync(appointment)) return Forbid();

        return View(appointment);
    }

    // Veteriner Hekim / Admin: Muayene Tamamla ve Not Ekle (POST)
    [Authorize(Roles = "Admin,Veteriner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Examine(int id, string? examinationNotes)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();

        if (!await CanManageAppointmentAsync(appointment)) return Forbid();

        appointment.ExaminationNotes = examinationNotes;
        appointment.Status = AppointmentStatus.Tamamlandi;
        await _context.SaveChangesAsync();

        TempData["Success"] = "Muayene notu kaydedildi ve randevu tamamlandı olarak işaretlendi.";
        return RedirectToAction(nameof(Index));
    }

    // Randevu İptal / Reddetme
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();

        var userId = _userManager.GetUserId(User);
        if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && appointment.Pet?.OwnerId != userId)
        {
            return Forbid();
        }

        if (User.IsInRole("Veteriner") && !User.IsInRole("Admin") && appointment.Veterinarian?.UserId != userId)
        {
            return Forbid();
        }

        appointment.Status = AppointmentStatus.Reddedildi;
        await _context.SaveChangesAsync();
        TempData["Success"] = "Randevu iptal edildi / reddedildi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> CanManageAppointmentAsync(Appointment appointment)
    {
        if (User.IsInRole("Admin")) return true;
        var userId = _userManager.GetUserId(User);
        return appointment.Veterinarian?.UserId == userId;
    }

    private async Task PopulateDropdownsAsync(string? userId)
    {
        var pets = await _context.Pets
            .Where(p => User.IsInRole("Admin") || p.OwnerId == userId)
            .Select(p => new { p.Id, Display = $"{p.Name} ({p.Species})" })
            .ToListAsync();

        var services = await _context.Services
            .Select(s => new { s.Id, Display = $"{s.Name} - {s.DurationMinutes} dk ({s.Price:C0})" })
            .ToListAsync();

        var vets = await _context.Veterinarians
            .Include(v => v.User)
            .Select(v => new { v.Id, Display = $"Dr. {v.User!.FullName} ({v.Specialty})" })
            .ToListAsync();

        ViewBag.Pets = new SelectList(pets, "Id", "Display");
        ViewBag.Services = new SelectList(services, "Id", "Display");
        ViewBag.Veterinarians = new SelectList(vets, "Id", "Display");
    }
}