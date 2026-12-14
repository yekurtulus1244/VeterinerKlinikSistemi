namespace VetClinic.Web.Services;

public record AvailableSlotDto(int VeterinarianId, string VeterinarianName, string Specialty, string Date, string TimeSlot);
public record VaccinationInfoDto(string PetName, string VaccineName, string DateAdministered, string NextDueDate, string Status);
public record BookingResultDto(bool Success, string Message, int? AppointmentId = null);

public interface IVetClinicService
{
    Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateTime date);
    Task<List<VaccinationInfoDto>> GetPetVaccinationScheduleAsync(string petName, string? ownerUserId, bool isPrivileged);
    Task<BookingResultDto> CreateAppointmentAsync(int petId, int serviceId, int veterinarianId, DateTime appointmentDate, string? ownerUserId, bool isPrivileged);
}