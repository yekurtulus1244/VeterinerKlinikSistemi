using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Models;

namespace VetClinic.Web.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Bekleyen migration varsa otomatik uygula
        await context.Database.MigrateAsync();

        // 1. Rolleri Oluştur
        string[] roleNames = { "Admin", "Veteriner", "Musteri" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Admin Kullanıcısını Oluştur (Ödev gereksinimi: ogrencinumarasi@sakarya.edu.tr / sau)
        var adminEmail = "b241200374@sakarya.edu.tr";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Yusuf Emre Kurtuluş (Admin)",
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(adminUser, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // 3. Örnek Klinik Verisi
        if (!await context.Clinics.AnyAsync())
        {
            var clinic = new Clinic
            {
                Name = "PatiDost Veteriner Kliniği",
                Address = "Serdivan Merkez Mah. Bağdat Cad. No:42, Sakarya",
                Phone = "0264 211 00 54",
                OpeningTime = new TimeSpan(9, 0, 0),
                ClosingTime = new TimeSpan(18, 0, 0)
            };
            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();

            // 4. Örnek Hizmetler
            var services = new List<Service>
            {
                new Service { Name = "Genel Muayene", Description = "Detaylı fiziksel kontrol ve sağlık taraması", DurationMinutes = 30, Price = 600, ClinicId = clinic.Id },
                new Service { Name = "Karma Aşı Uygulaması", Description = "Kedi ve köpekler için yıllık rutin karma aşı", DurationMinutes = 20, Price = 850, ClinicId = clinic.Id },
                new Service { Name = "İç ve Dış Parazit", Description = "Parazit koruma damla ve tablet uygulaması", DurationMinutes = 15, Price = 500, ClinicId = clinic.Id },
                new Service { Name = "Diş Taşı Temizliği", Description = "Ultrasonik cihaz ile profesyonel ağız ve diş bakımı", DurationMinutes = 45, Price = 1800, ClinicId = clinic.Id },
                new Service { Name = "Cerrahi Müdahale / Kısırlaştırma", Description = "Operasyon öncesi tahlil ve cerrahi işlem", DurationMinutes = 60, Price = 3500, ClinicId = clinic.Id }
            };
            context.Services.AddRange(services);
            await context.SaveChangesAsync();

            // 5. Örnek Veteriner Hekimler
            var vet1Email = "dr.ahmet@vetclinic.com";
            var vet1User = new ApplicationUser
            {
                UserName = vet1Email,
                Email = vet1Email,
                FullName = "Uzm. Vet. Hek. Ahmet Yılmaz",
                EmailConfirmed = true
            };
            if ((await userManager.CreateAsync(vet1User, "vet123")).Succeeded)
            {
                await userManager.AddToRoleAsync(vet1User, "Veteriner");

                var vet1 = new Veterinarian
                {
                    UserId = vet1User.Id,
                    Specialty = "Cerrahi ve Ortopedi",
                    Bio = "10 yıllık küçük hayvan cerrahisi ve ortopedi deneyimi.",
                    ClinicId = clinic.Id
                };
                context.Veterinarians.Add(vet1);
                await context.SaveChangesAsync();

                // Vet 1'in verebildiği hizmetler
                context.VeterinarianServices.AddRange(
                    new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = services[0].Id },
                    new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = services[4].Id }
                );

                // Vet 1'in haftalık çalışma saatleri (Pazartesi - Cuma 09:00 - 17:00)
                for (int day = 1; day <= 5; day++)
                {
                    context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet1.Id,
                        DayOfWeek = (DayOfWeek)day,
                        StartTime = new TimeSpan(9, 0, 0),
                        EndTime = new TimeSpan(17, 0, 0)
                    });
                }
            }

            var vet2Email = "dr.zeynep@vetclinic.com";
            var vet2User = new ApplicationUser
            {
                UserName = vet2Email,
                Email = vet2Email,
                FullName = "Vet. Hek. Zeynep Kaya",
                EmailConfirmed = true
            };
            if ((await userManager.CreateAsync(vet2User, "vet123")).Succeeded)
            {
                await userManager.AddToRoleAsync(vet2User, "Veteriner");

                var vet2 = new Veterinarian
                {
                    UserId = vet2User.Id,
                    Specialty = "İç Hastalıkları ve Aşı Takibi",
                    Bio = "Koruyucu hekimlik, aşı takvimi ve kedi/köpek dahiliyesi uzmanı.",
                    ClinicId = clinic.Id
                };
                context.Veterinarians.Add(vet2);
                await context.SaveChangesAsync();

                // Vet 2'nin verebildiği hizmetler
                context.VeterinarianServices.AddRange(
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = services[0].Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = services[1].Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = services[2].Id },
                    new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = services[3].Id }
                );

                // Vet 2'nin haftalık çalışma saatleri (Salı - Cumartesi 10:00 - 18:00)
                for (int day = 2; day <= 6; day++)
                {
                    context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                    {
                        VeterinarianId = vet2.Id,
                        DayOfWeek = (DayOfWeek)day,
                        StartTime = new TimeSpan(10, 0, 0),
                        EndTime = new TimeSpan(18, 0, 0)
                    });
                }
            }

            // 6. Örnek Müşteri ve Evcil Hayvan
            var customerEmail = "musteri@ornek.com";
            var customerUser = new ApplicationUser
            {
                UserName = customerEmail,
                Email = customerEmail,
                FullName = "Mehmet Demir",
                EmailConfirmed = true
            };
            if ((await userManager.CreateAsync(customerUser, "musteri123")).Succeeded)
            {
                await userManager.AddToRoleAsync(customerUser, "Musteri");

                var pet = new Pet
                {
                    Name = "Pamuk",
                    Species = "Kedi",
                    Breed = "Scottish Fold",
                    BirthDate = new DateTime(2024, 5, 10),
                    Weight = 4.2,
                    OwnerId = customerUser.Id
                };
                context.Pets.Add(pet);
                await context.SaveChangesAsync();

                context.Vaccinations.Add(new Vaccination
                {
                    VaccineName = "Karma Aşı (1. Doz)",
                    DateAdministered = new DateTime(2026, 6, 15),
                    NextDueDate = new DateTime(2027, 6, 15),
                    Notes = "Genel durumu gayet sağlıklı.",
                    PetId = pet.Id
                });
            }

            await context.SaveChangesAsync();
        }
    }
}