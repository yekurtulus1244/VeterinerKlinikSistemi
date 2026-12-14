# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası / Adı Soyadı:** B241200374 - Yusuf Emre Kurtuluş
- **Ders Grubu:** 1.Öğretim A Grubu
- **GitHub Bağlantısı:** https://github.com/yekurtulus1244/VeterinerKlinikSistemi

---

## 1. Proje Tanıtımı ve Kullanılan Teknolojiler
Bu proje, veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık ve müsaitlik takvimlerini, evcil hayvanların muayene ve aşı geçmişini ve hayvan sahiplerinin randevu süreçlerini yöneten tam kapsamlı bir **ASP.NET Core MVC** web uygulamasıdır. Ayrıca yapay zekâ asistanlarının doğrudan klinik verilerine erişip işlem yapabilmesi için **MCP (Model Context Protocol)** sunucusu entegre edilmiştir.

**Kullanılan Teknolojiler:**
- ASP.NET Core MVC (.NET 10.0) & C#
- Entity Framework Core (Code First, Migrations) & SQLite
- ASP.NET Core Identity (Rol Bazlı Yetkilendirme: `Admin`, `Veteriner`, `Musteri`)
- RESTful Web API & LINQ Sorguları (DTO tabanlı)
- Model Context Protocol (`ModelContextProtocol.AspNetCore`)
- Bootstrap 5, HTML5, CSS3, JavaScript

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o| Veterinarian : "profili"
    Clinic ||--o{ Veterinarian : "barındırır"
    Clinic ||--o{ Service : "sunar"
    Pet ||--o{ Vaccination : "aşı geçmişi"
    Pet ||--o{ Appointment : "randevuları"
    Veterinarian ||--o{ VeterinarianAvailability : "çalışma saatleri"
    Veterinarian ||--o{ VeterinarianService : "verdiği hizmetler"
    Service ||--o{ VeterinarianService : "kapsar"
    Veterinarian ||--o{ Appointment : "bakar"
    Service ||--o{ Appointment : "içerir"