using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Route("api/[controller]")]
[ApiController]
public class VetApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public VetApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: /api/vetapi/veterinarians?specialty=Cerrahi&serviceId=1
    [HttpGet("veterinarians")]
    public async Task<IActionResult> GetVeterinarians([FromQuery] string? specialty, [FromQuery] int? serviceId)
    {
        var query = _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices).ThenInclude(vs => vs.Service)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialty))
        {
            query = query.Where(v => v.Specialty.ToLower().Contains(specialty.ToLower()));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId.Value));
        }

        var result = await query
            .Select(v => new
            {
                v.Id,
                FullName = "Dr. " + (v.User != null ? v.User.FullName : "Bilinmiyor"),
                v.Specialty,
                v.Bio,
                ClinicName = v.Clinic != null ? v.Clinic.Name : null,
                Services = v.VeterinarianServices.Select(vs => new
                {
                    vs.ServiceId,
                    Name = vs.Service != null ? vs.Service.Name : "",
                    Price = vs.Service != null ? vs.Service.Price : 0
                })
            })
            .ToListAsync();

        return Ok(result);
    }

    // GET: /api/vetapi/available-slots?vetId=1&date=2026-12-15&serviceId=1
    [HttpGet("available-slots")]
    public async Task<IActionResult> GetAvailableSlots([FromQuery] int vetId, [FromQuery] DateTime date, [FromQuery] int? serviceId)
    {
        var vet = await _context.Veterinarians
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == vetId);

        if (vet == null)
            return NotFound(new { message = "Veteriner hekim bulunamadı." });

        int duration = 30;
        if (serviceId.HasValue)
        {
            var srv = await _context.Services.FindAsync(serviceId.Value);
            if (srv != null) duration = srv.DurationMinutes;
        }

        var dayAvail = vet.Availabilities.FirstOrDefault(a => a.DayOfWeek == date.DayOfWeek);
        var workStart = dayAvail?.StartTime ?? TimeSpan.FromHours(9);
        var workEnd = dayAvail?.EndTime ?? TimeSpan.FromHours(18);

        if (vet.Availabilities.Any() && dayAvail == null)
        {
            return Ok(new { date = date.ToString("yyyy-MM-dd"), vetId, slots = Array.Empty<string>(), message = "Hekim bu gün çalışmamaktadır." });
        }

        var existingAppointments = await _context.Appointments
            .Where(a => a.VeterinarianId == vetId &&
                        a.Status != AppointmentStatus.Reddedildi &&
                        a.AppointmentDate.Date == date.Date)
            .ToListAsync();

        var availableSlots = new List<string>();
        var current = date.Date.Add(workStart);
        var limit = date.Date.Add(workEnd);

        while (current.AddMinutes(duration) <= limit)
        {
            if (current > DateTime.Now)
            {
                var slotEnd = current.AddMinutes(duration);
                bool conflict = existingAppointments.Any(a =>
                {
                    var aStart = a.AppointmentDate;
                    var aEnd = aStart.AddMinutes(a.DurationMinutes > 0 ? a.DurationMinutes : 30);
                    return current < aEnd && slotEnd > aStart;
                });

                if (!conflict)
                {
                    availableSlots.Add(current.ToString("HH:mm"));
                }
            }
            current = current.AddMinutes(30);
        }

        return Ok(new
        {
            date = date.ToString("yyyy-MM-dd"),
            vetId,
            durationMinutes = duration,
            slots = availableSlots
        });
    }

    // GET: /api/vetapi/appointments?status=Bekliyor
    [HttpGet("appointments")]
    public async Task<IActionResult> GetAppointments([FromQuery] AppointmentStatus? status, [FromQuery] DateTime? date)
    {
        var query = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian).ThenInclude(v => v!.User)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        if (date.HasValue)
            query = query.Where(a => a.AppointmentDate.Date == date.Value.Date);

        var data = await query
            .OrderByDescending(a => a.AppointmentDate)
            .Select(a => new
            {
                a.Id,
                AppointmentDate = a.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                PetName = a.Pet != null ? a.Pet.Name : "",
                Species = a.Pet != null ? a.Pet.Species : "",
                ServiceName = a.Service != null ? a.Service.Name : "",
                VeterinarianName = a.Veterinarian != null && a.Veterinarian.User != null ? "Dr. " + a.Veterinarian.User.FullName : "",
                Status = a.Status.ToString(),
                a.Price
            })
            .ToListAsync();

        return Ok(data);
    }
}