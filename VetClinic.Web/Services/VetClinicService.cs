using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Services;

public class VetClinicService : IVetClinicService
{
    private readonly ApplicationDbContext _context;

    public VetClinicService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateTime date)
    {
        var service = await _context.Services.FindAsync(serviceId);
        if (service == null) return new List<AvailableSlotDto>();

        var dayOfWeek = date.DayOfWeek;
        var vets = await _context.Veterinarians
            .Include(v => v.User)
            .Include(v => v.Availabilities)
            .Include(v => v.VeterinarianServices)
            .Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId) || !v.VeterinarianServices.Any())
            .ToListAsync();

        var existingAppointments = await _context.Appointments
            .Where(a => a.AppointmentDate.Date == date.Date && a.Status != AppointmentStatus.Reddedildi)
            .ToListAsync();

        var result = new List<AvailableSlotDto>();

        foreach (var vet in vets)
        {
            var availabilities = vet.Availabilities.Where(a => a.DayOfWeek == dayOfWeek).ToList();
            if (!availabilities.Any() && dayOfWeek != DayOfWeek.Sunday)
            {
                availabilities.Add(new VeterinarianAvailability
                {
                    DayOfWeek = dayOfWeek,
                    StartTime = new TimeSpan(9, 0, 0),
                    EndTime = new TimeSpan(18, 0, 0)
                });
            }

            foreach (var avail in availabilities)
            {
                var current = avail.StartTime;
                var duration = TimeSpan.FromMinutes(service.DurationMinutes > 0 ? service.DurationMinutes : 30);

                while (current + duration <= avail.EndTime)
                {
                    var slotStart = date.Date + current;
                    var slotEnd = slotStart + duration;

                    bool hasConflict = existingAppointments.Any(a =>
                        a.VeterinarianId == vet.Id &&
                        slotStart < a.AppointmentDate.AddMinutes(a.DurationMinutes) &&
                        slotEnd > a.AppointmentDate);

                    if (!hasConflict)
                    {
                        var vetName = vet.User?.FullName ?? vet.User?.Email ?? $"Hekim #{vet.Id}";
                        result.Add(new AvailableSlotDto(
                            vet.Id,
                            vetName,
                            vet.Specialty,
                            date.ToString("yyyy-MM-dd"),
                            $"{current:hh\\:mm} - {(current + duration):hh\\:mm}"
                        ));
                    }

                    current = current.Add(TimeSpan.FromMinutes(30));
                }
            }
        }

        return result;
    }

    public async Task<List<VaccinationInfoDto>> GetPetVaccinationScheduleAsync(string petName, string? ownerUserId, bool isPrivileged)
    {
        var query = _context.Pets
            .Include(p => p.Vaccinations)
            .AsQueryable();

        if (!isPrivileged && !string.IsNullOrEmpty(ownerUserId))
        {
            query = query.Where(p => p.OwnerId == ownerUserId);
        }

        var pets = await query
            .Where(p => p.Name.ToLower().Contains(petName.ToLower()))
            .ToListAsync();

        var list = new List<VaccinationInfoDto>();
        foreach (var pet in pets)
        {
            foreach (var v in pet.Vaccinations.OrderByDescending(x => x.DateAdministered))
            {
                string status = v.NextDueDate.HasValue
                    ? (v.NextDueDate.Value.Date < DateTime.Today ? "Gecikmiş" : "Yaklaşan / Planlı")
                    : "Tamamlandı";

                list.Add(new VaccinationInfoDto(
                    pet.Name,
                    v.VaccineName,
                    v.DateAdministered.ToString("yyyy-MM-dd"),
                    v.NextDueDate?.ToString("yyyy-MM-dd") ?? "Tek Doz / Belirtilmedi",
                    status
                ));
            }
        }

        return list;
    }

    public async Task<BookingResultDto> CreateAppointmentAsync(int petId, int serviceId, int veterinarianId, DateTime appointmentDate, string? ownerUserId, bool isPrivileged)
    {
        var pet = await _context.Pets.FindAsync(petId);
        if (pet == null)
            return new BookingResultDto(false, "Belirtilen evcil hayvan bulunamadı.");

        if (!isPrivileged && !string.IsNullOrEmpty(ownerUserId) && pet.OwnerId != ownerUserId)
            return new BookingResultDto(false, "Yetkisiz işlem: Yalnızca kendi kayıtlı evcil hayvanınız için randevu oluşturabilirsiniz.");

        var service = await _context.Services.FindAsync(serviceId);
        if (service == null)
            return new BookingResultDto(false, "Seçilen klinik hizmeti bulunamadı.");

        var vet = await _context.Veterinarians.FindAsync(veterinarianId);
        if (vet == null)
            return new BookingResultDto(false, "Seçilen veteriner hekim bulunamadı.");

        if (appointmentDate <= DateTime.Now)
            return new BookingResultDto(false, "Geçmiş bir tarih veya saate randevu oluşturulamaz.");

        int duration = service.DurationMinutes > 0 ? service.DurationMinutes : 30;
        var requestedEnd = appointmentDate.AddMinutes(duration);

        bool conflict = await _context.Appointments
            .Where(a => a.VeterinarianId == veterinarianId && a.Status != AppointmentStatus.Reddedildi)
            .AnyAsync(a => appointmentDate < a.AppointmentDate.AddMinutes(a.DurationMinutes) &&
                           requestedEnd > a.AppointmentDate);

        if (conflict)
            return new BookingResultDto(false, $"Çakışma tespit edildi: Seçilen veteriner hekim {appointmentDate:dd.MM.yyyy HH:mm} - {requestedEnd:HH:mm} aralığında başka bir randevu ile doludur.");

        var appointment = new Appointment
        {
            PetId = petId,
            ServiceId = serviceId,
            VeterinarianId = veterinarianId,
            AppointmentDate = appointmentDate,
            DurationMinutes = duration,
            Price = service.Price,
            Status = AppointmentStatus.Bekliyor
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return new BookingResultDto(true, $"'{pet.Name}' için {appointmentDate:dd.MM.yyyy HH:mm} tarihine '{service.Name}' randevusu 'Bekliyor' durumunda oluşturuldu.", appointment.Id);
    }
}