using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [Phone]
    [StringLength(20)]
    public string? Phone { get; set; }

    [Required]
    public TimeSpan OpeningTime { get; set; } = new TimeSpan(9, 0, 0);

    [Required]
    public TimeSpan ClosingTime { get; set; } = new TimeSpan(18, 0, 0);

    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}