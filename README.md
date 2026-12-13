# 🐾 PatiDost Veteriner Kliniği — Randevu ve Hasta Takip Sistemi

**Sakarya Üniversitesi — Web Programlama Dersi Projesi**  
ASP.NET Core 10.0 MVC, Entity Framework Core (SQLite), ASP.NET Core Identity, RESTful API (LINQ) ve Yapay Zeka (Google Gemini AI / Akıllı Triyaj Motoru) entegrasyonu ile geliştirilmiş uçtan uca veteriner kliniği yönetim platformu.

---

## 🚀 Öne Çıkan Özellikler

### 1. Rol Tabanlı Yetkilendirme (ASP.NET Core Identity)
* **Admin:** Klinik bilgileri, veteriner hekim kadrosu, uzmanlık/hizmet tanımları ve tüm randevuların merkezi yönetimi.
* **Veteriner Hekim:** Kendisine atanan randevuları görüntüleme, onaylama/reddetme, muayene tamamlandığında tıbbi bulgu ve reçete notu ekleme.
* **Müşteri (Hayvan Sahibi):** Evcil hayvan kaydı oluşturma, aşı takvimi takibi, müsait saatlere göre randevu alma, geçmiş muayene notlarını inceleme ve AI Sağlık Asistanı kullanma.

### 2. Gelişmiş Randevu & Çakışma Kontrol Motoru
* Seçilen hizmetin süresine (`DurationMinutes`) ve veteriner hekimin çalışma gün/saat aralıklarına (`VeterinarianAvailability`) göre dinamik uygunluk denetimi.
* Hekimin ilgili hizmet yetkinliği (`VeterinarianService`) kontrolü.
* Aynı hekim ve tarih-saat aralığı için çakışan randevuların otomatik engellenmesi.

### 3. Evcil Hayvan & Aşı Takvimi Takibi
* Tür, ırk, doğum tarihi ve sahip bazlı hasta kartları.
* Uygulanan aşılar ve yaklaşan aşı tarihleri için otomatik durum takibi ve ana sayfa uyarı sayaçları.

### 4. RESTful API & LINQ Filtreleme (`VetApiController`)
* `GET /api/vetapi/veterinarians?specialty=...&serviceId=...` — Uzmanlık alanı ve hizmete göre hekim filtreleme.
* `GET /api/vetapi/available-slots?vetId=...&date=YYYY-MM-DD&serviceId=...` — Hekimin seçilen gündeki müsait randevu saatlerini hesaplama.
* `GET /api/vetapi/appointments?status=...&date=YYYY-MM-DD` — Durum ve tarihe göre randevu sorgulama.

### 5. Yapay Zeka (AI) Destekli Bakım & Belirti Asistanı
* Evcil hayvanın türü, yaşı, ırkı ve gözlemlenen belirtilerine göre ön triyaj, aciliyet değerlendirmesi ve bakım önerisi sunar.
* `appsettings.json` içinde `Gemini:ApiKey` tanımlandığında **Google Gemini API** ile canlı analiz yapar; anahtar girilmediğinde dahili **PatiDost Akıllı Veteriner Triyaj Motoru** ile kesintisiz çalışır.

---

## 🛠️ Kullanılan Teknolojiler
* **Backend:** .NET 10.0, ASP.NET Core MVC, Web API
* **Veritabanı & ORM:** Entity Framework Core, SQLite
* **Kimlik Doğrulama:** ASP.NET Core Identity (Role-Based Access Control)
* **Frontend:** Razor Views, Bootstrap 5, Bootstrap Icons
* **AI Entegrasyonu:** Google Gemini REST API (`HttpClient`) + Yerel Triyaj Fallback

---

## ⚙️ Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```bash
   git clone [https://github.com/yekurtulus1244/VeterinerKlinikSistemi.git](https://github.com/yekurtulus1244/VeterinerKlinikSistemi.git)
   cd VeterinerKlinikSitemi/VetClinic.Web