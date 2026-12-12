using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Models;

namespace VetClinic.Web.Controllers;

[Authorize]
public class AiAssistantController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public AiAssistantController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _context = context;
        _userManager = userManager;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<IActionResult> Index()
    {
        await LoadPetsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Analyze(int? petId, string? customSpecies, string? symptoms, string? goal)
    {
        await LoadPetsAsync();

        if (string.IsNullOrWhiteSpace(symptoms) && string.IsNullOrWhiteSpace(goal))
        {
            ViewBag.Error = "Lütfen analiz edilmesini istediğiniz belirtileri veya bakım hedefini yazınız.";
            return View("Index");
        }

        Pet? selectedPet = null;
        if (petId.HasValue)
        {
            selectedPet = await _context.Pets
                .Include(p => p.Vaccinations)
                .FirstOrDefaultAsync(p => p.Id == petId.Value);
        }

        var species = selectedPet?.Species ?? (string.IsNullOrWhiteSpace(customSpecies) ? "Evcil Hayvan" : customSpecies);
        var petName = selectedPet?.Name ?? "Dostunuz";
        var ageInfo = selectedPet != null && selectedPet.BirthDate != default
            ? $"{Math.Max(0, (int)((DateTime.Today - selectedPet.BirthDate).TotalDays / 365))} yaşında"
            : "Yaş bilgisi belirtilmedi";
        var breedInfo = !string.IsNullOrWhiteSpace(selectedPet?.Breed) ? $"Irk: {selectedPet.Breed}" : "Irk belirtilmedi";

        ViewBag.SelectedPetId = petId;
        ViewBag.CustomSpecies = customSpecies;
        ViewBag.Symptoms = symptoms;
        ViewBag.Goal = goal;

        var apiKey = _configuration["Gemini:ApiKey"];
        string aiResponse;
        string sourceLabel;

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var prompt = $"Sen PatiDost Veteriner Kliniği'nin yapay zeka destekli veteriner ön triyaj ve bakım asistanısın. " +
                         $"Hasta Bilgisi: İsim={petName}, Tür={species}, {breedInfo}, {ageInfo}. " +
                         $"Şikayet/Belirtiler: {symptoms ?? "Yok"}. Bakım Hedefi: {goal ?? "Genel sağlık"}. " +
                         $"Lütfen Türkçe olarak şu 4 başlıkta net, anlaşılır ve profesyonel yanıt ver:\n" +
                         $"1) Ön Değerlendirme & Olası Nedenler\n" +
                         $"2) Aciliyet Durumu (Düşük / Orta / Yüksek)\n" +
                         $"3) Evde İlk Bakım & Beslenme Önerileri\n" +
                         $"4) Önerilen Klinik Hizmeti ve Hekim Uzmanlığı\n" +
                         $"Sonuna bunun kesin tıbbi teşhis olmadığını belirten kısa bir uyarı ekle.";

            var geminiResult = await CallGeminiApiAsync(apiKey, prompt);
            if (!string.IsNullOrWhiteSpace(geminiResult))
            {
                aiResponse = geminiResult;
                sourceLabel = "Google Gemini AI Canlı Analiz";
            }
            else
            {
                aiResponse = GenerateSmartLocalAnalysis(petName, species, breedInfo, ageInfo, symptoms, goal);
                sourceLabel = "PatiDost Akıllı Veteriner Triyaj Motoru";
            }
        }
        else
        {
            aiResponse = GenerateSmartLocalAnalysis(petName, species, breedInfo, ageInfo, symptoms, goal);
            sourceLabel = "PatiDost Akıllı Veteriner Triyaj Motoru";
        }

        ViewBag.AiResponse = aiResponse;
        ViewBag.SourceLabel = sourceLabel;
        return View("Index");
    }

    private async Task<string?> CallGeminiApiAsync(string apiKey, string prompt)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={apiKey}";

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[] { new { text = prompt } }
                    }
                }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await client.PostAsync(url, content);

            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();
        }
        catch
        {
            return null;
        }
    }

    private static string GenerateSmartLocalAnalysis(string petName, string species, string breedInfo, string ageInfo, string? symptoms, string? goal)
    {
        var text = $"{symptoms} {goal}".ToLowerInvariant();
        string urgency = "Orta (24-48 saat içinde muayene önerilir)";
        string recommendedService = "Genel Muayene ve Check-Up";
        var notes = new List<string>();

        if (text.Contains("kusma") || text.Contains("ishal") || text.Contains("kan") || text.Contains("nefes") || text.Contains("ateş") || text.Contains("zehir"))
        {
            urgency = "Yüksek (En kısa sürede kliniğe başvurulmalıdır)";
            recommendedService = "Acil Müdahale / Dahiliye Muayenesi";
            notes.Add("Sıvı kaybını önlemek için taze suya erişimini sürekli açık tutun; kusma devam ediyorsa mamayı 6-8 saat kesip hekime danışın.");
        }
        else if (text.Contains("kaşıntı") || text.Contains("tüy") || text.Contains("kızarık") || text.Contains("pire") || text.Contains("kulak"))
        {
            urgency = "Düşük - Orta (Planlı randevu uygundur)";
            recommendedService = "Dermatoloji & Parazit Kontrolü";
            notes.Add("İç-dış parazit takvimini kontrol edin, bölgeyi yalamasını veya kaşımasını engelleyin.");
        }
        else if (text.Contains("aşı") || text.Contains("kilo") || text.Contains("beslenme") || text.Contains("mama") || text.Contains("bakım"))
        {
            urgency = "Düşük (Koruyucu Hekimlik / Rutin Kontrol)";
            recommendedService = "Aşı Uygulaması & Beslenme Danışmanlığı";
            notes.Add("Yaşına ve ırkına uygun porsiyon kontrolü yapın; yıllık karma ve kuduz aşılarını aksatmayın.");
        }
        else
        {
            notes.Add("Davranış, iştah ve su tüketimini 24 saat gözlemleyin; halsizlik artarsa beklemeden randevu oluşturun.");
        }

        var sb = new StringBuilder();
        sb.AppendLine($"🐾 Hasta Profili: {petName} ({species} | {breedInfo} | {ageInfo})");
        sb.AppendLine();
        sb.AppendLine($"1) Aciliyet Değerlendirmesi:\n   • {urgency}");
        sb.AppendLine();
        sb.AppendLine($"2) Evde İlk Bakım ve Beslenme Önerileri:\n   • {string.Join("\n   • ", notes)}");
        sb.AppendLine($"   • Stres faktörlerini azaltın, dinlenmesi için sessiz ve ılık bir alan sağlayın.");
        sb.AppendLine();
        sb.AppendLine($"3) Önerilen Klinik Hizmeti:\n   • {recommendedService}");
        sb.AppendLine();
        sb.AppendLine("⚠️ Not: Bu değerlendirme ön bilgilendirme amaçlıdır; kesin teşhis ve tedavi için veteriner hekim muayenesi gereklidir.");

        return sb.ToString();
    }

    private async Task LoadPetsAsync()
    {
        var userId = _userManager.GetUserId(User);
        var pets = await _context.Pets
            .Where(p => User.IsInRole("Admin") || p.OwnerId == userId)
            .Select(p => new { p.Id, Display = $"{p.Name} ({p.Species})" })
            .ToListAsync();

        ViewBag.Pets = new SelectList(pets, "Id", "Display");
    }
}