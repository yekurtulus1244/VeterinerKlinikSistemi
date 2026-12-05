using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetClinic.Web.Models;

public class Service
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Süre (dakika) zorunludur.")]
    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    public int DurationMinutes { get; set; }

    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 100000, ErrorMessage = "Geçerli bir ücret giriniz.")]
    public decimal Price { get; set; }

    public int ClinicId { get; set; }
    public Clinic? Clinic { get; set; }

    public ICollection<VeterinarianService> VeterinarianServices { get; set; } = new List<VeterinarianService>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}