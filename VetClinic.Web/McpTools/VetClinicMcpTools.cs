using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetClinic.Web.Services;

namespace VetClinic.Web.McpTools;

[McpServerToolType]
public class VetClinicMcpTools
{
    private readonly IVetClinicService _vetService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetClinicMcpTools(IVetClinicService vetService, IHttpContextAccessor httpContextAccessor)
    {
        _vetService = vetService;
        _httpContextAccessor = httpContextAccessor;
    }

    private (string? userId, bool isPrivileged) GetCurrentUserContext()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
            return (null, false);

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isPrivileged = user.IsInRole("Admin") || user.IsInRole("Veteriner");
        return (userId, isPrivileged);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir klinik hizmeti ve tarih için müsait olan veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID numarası (Örn: 1)")] int hizmetId,
        [Description("Randevu tarihi (YYYY-AA-GG formatında, örn: 2026-12-20)")] string tarih)
    {
        if (!DateTime.TryParse(tarih, out var parsedDate))
            return "Hata: Geçersiz tarih formatı. Lütfen YYYY-AA-GG formatında giriniz.";

        var slots = await _vetService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!slots.Any())
            return $"{parsedDate:dd.MM.yyyy} tarihinde seçilen hizmet için uygun randevu saati bulunamadı.";

        return JsonSerializer.Serialize(slots, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Evcil hayvanın geçmiş aşı kayıtlarını ve yaklaşan bir sonraki aşı tarihlerini getirir.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (Örn: Pamuk)")] string hayvanAdi)
    {
        var (userId, isPrivileged) = GetCurrentUserContext();
        var vaccines = await _vetService.GetPetVaccinationScheduleAsync(hayvanAdi, userId, isPrivileged);

        if (!vaccines.Any())
            return $"'{hayvanAdi}' isimli evcil hayvana ait erişilebilir aşı kaydı bulunamadı.";

        return JsonSerializer.Serialize(vaccines, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Seçilen evcil hayvan, hizmet ve veteriner hekim için çakışma kontrolü yaparak 'Bekliyor' durumunda yeni randevu oluşturur.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan ID numarası")] int hayvanId,
        [Description("Hizmet ID numarası")] int hizmetId,
        [Description("Veteriner hekim ID numarası")] int veterinerId,
        [Description("Randevu tarih ve saati (YYYY-AA-GG HH:mm formatında, örn: 2026-12-20 10:30)")] string tarihSaat)
    {
        if (!DateTime.TryParse(tarihSaat, out var parsedDateTime))
            return "Hata: Geçersiz tarih/saat formatı. Lütfen 'YYYY-AA-GG HH:mm' formatında giriniz.";

        var (userId, isPrivileged) = GetCurrentUserContext();
        var result = await _vetService.CreateAppointmentAsync(hayvanId, hizmetId, veterinerId, parsedDateTime, userId, isPrivileged);

        return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
    }
}