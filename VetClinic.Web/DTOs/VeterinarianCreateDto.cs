using System.ComponentModel.DataAnnotations;

namespace VetClinic.Web.DTOs;

public class VeterinarianCreateDto
{
    [Required(ErrorMessage = "Ad Soyad zorunludur.")]
    [StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    public string Specialty { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Bio { get; set; }

    public int ClinicId { get; set; }

    // Seçilen hizmet ID'leri
    public List<int> SelectedServiceIds { get; set; } = new();

    // Çalışma günleri ve saatleri
    public List<DayOfWeek> SelectedDays { get; set; } = new()
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
    };

    [Required]
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);

    [Required]
    public TimeSpan EndTime { get; set; } = new TimeSpan(17, 0, 0);
}