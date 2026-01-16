using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Data;

/// <summary>
/// Seeder для создания базового набора услуг реабилитационного центра
/// с привязкой к сотрудникам, кабинетам и оборудованию
/// </summary>
public class ServicesSeeder
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ServicesSeeder> _logger;

    public ServicesSeeder(RehabCenterDbContext context, ILogger<ServicesSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        _logger.LogInformation("Начало создания услуг и связей...");

        try
        {
            // Проверяем, есть ли уже услуги с кодами
            var existingServices = await _context.Services
                .Where(s => !string.IsNullOrEmpty(s.Code) && !s.IsDeleted)
                .ToListAsync();

            if (existingServices.Any())
            {
                _logger.LogInformation("Услуги с кодами уже существуют. Пропуск создания базовых услуг.");
                return;
            }

            // Получаем существующие услуги и обновляем их (добавляем Code и Color)
            var servicesToUpdate = await _context.Services
                .Where(s => !s.IsDeleted)
                .ToListAsync();

            // Создаем маппинг старых категорий на новые enum значения
            var categoryMapping = new Dictionary<string, ServiceCategory>
            {
                { "Консультации", ServiceCategory.Consultation },
                { "Процедуры", ServiceCategory.Procedure },
                { "Диагностика", ServiceCategory.Diagnostics },
                { "Реабилитация", ServiceCategory.Rehab },
                { "ЛФК", ServiceCategory.Rehab },
                { "Физиотерапия", ServiceCategory.Procedure },
                { "Массаж", ServiceCategory.Procedure },
                { "Механотерапия", ServiceCategory.Rehab },
                { "Рефлексотерапия", ServiceCategory.Procedure }
            };

            // Обновляем существующие услуги
            foreach (var service in servicesToUpdate)
            {
                if (string.IsNullOrEmpty(service.Code))
                {
                    service.Code = GenerateCode(service.Name);
                }

                if (string.IsNullOrEmpty(service.Color))
                {
                    service.Color = GetColorForCategory(service.Category);
                }

                // Устанавливаем ServiceType по умолчанию, если не установлен
                // Медицинские услуги по умолчанию
                if (service.ServiceType == 0)
                {
                    service.ServiceType = ServiceType.Medical;
                }
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Обновлено {Count} существующих услуг", servicesToUpdate.Count);

            // Создаем новые услуги, если их нет
            var newServices = new List<Service>();

            // Консультации
            if (!await _context.Services.AnyAsync(s => s.Code == "CONSULT_TRAUMATOLOGIST_PRIMARY" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "CONSULT_TRAUMATOLOGIST_PRIMARY",
                    Name = "Первичный осмотр травматолога",
                    Category = ServiceCategory.Consultation,
                    Description = "Первичная консультация врача-травматолога",
                    DurationMinutes = 30,
                    Price = 2500,
                    Color = "#4CAF50", // Зеленый
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (!await _context.Services.AnyAsync(s => s.Code == "CONSULT_NEUROLOGIST_REPEAT" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "CONSULT_NEUROLOGIST_REPEAT",
                    Name = "Повторный осмотр невролога",
                    Category = ServiceCategory.Consultation,
                    Description = "Повторная консультация врача-невролога",
                    DurationMinutes = 20,
                    Price = 2000,
                    Color = "#4CAF50",
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (!await _context.Services.AnyAsync(s => s.Code == "CONSULT_PSYCHOLOGIST" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "CONSULT_PSYCHOLOGIST",
                    Name = "Консультация психолога",
                    Category = ServiceCategory.Consultation,
                    Description = "Консультация медицинского психолога",
                    DurationMinutes = 45,
                    Price = 3000,
                    Color = "#4CAF50",
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            // Физиотерапия
            if (!await _context.Services.AnyAsync(s => s.Code == "PHYSIO_MAGNET" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "PHYSIO_MAGNET",
                    Name = "Магнитотерапия",
                    Category = ServiceCategory.Procedure,
                    Description = "Процедура магнитотерапии",
                    DurationMinutes = 20,
                    Price = 800,
                    Color = "#2196F3", // Синий
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (!await _context.Services.AnyAsync(s => s.Code == "PHYSIO_ELECTROPHORESIS" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "PHYSIO_ELECTROPHORESIS",
                    Name = "Электрофорез",
                    Category = ServiceCategory.Procedure,
                    Description = "Процедура электрофореза",
                    DurationMinutes = 30,
                    Price = 800,
                    Color = "#2196F3",
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (!await _context.Services.AnyAsync(s => s.Code == "PHYSIO_UWT" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "PHYSIO_UWT",
                    Name = "УВТ (Ударно-волновая терапия)",
                    Category = ServiceCategory.Procedure,
                    Description = "Процедура ударно-волновой терапии",
                    DurationMinutes = 15,
                    Price = 1500,
                    Color = "#2196F3",
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            // ЛФК
            if (!await _context.Services.AnyAsync(s => s.Code == "LFK_INDIVIDUAL" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "LFK_INDIVIDUAL",
                    Name = "Индивидуальное занятие ЛФК",
                    Category = ServiceCategory.Rehab,
                    Description = "Индивидуальное занятие лечебной физкультурой",
                    DurationMinutes = 45,
                    Price = 1500,
                    Color = "#FF9800", // Оранжевый
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (!await _context.Services.AnyAsync(s => s.Code == "LFK_MECHANOTHERAPY" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "LFK_MECHANOTHERAPY",
                    Name = "Механотерапия (Артромот)",
                    Category = ServiceCategory.Rehab,
                    Description = "Занятие на механотерапевтическом аппарате Артромот",
                    DurationMinutes = 30,
                    Price = 1200,
                    Color = "#FF9800",
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            // Массаж
            if (!await _context.Services.AnyAsync(s => s.Code == "MASSAGE_NECK" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "MASSAGE_NECK",
                    Name = "Массаж шейно-воротниковой зоны",
                    Category = ServiceCategory.Procedure,
                    Description = "Массаж шейно-воротниковой зоны",
                    DurationMinutes = 30,
                    Price = 1500,
                    Color = "#9C27B0", // Фиолетовый
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (!await _context.Services.AnyAsync(s => s.Code == "MASSAGE_GENERAL" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "MASSAGE_GENERAL",
                    Name = "Общий массаж",
                    Category = ServiceCategory.Procedure,
                    Description = "Общий классический массаж",
                    DurationMinutes = 60,
                    Price = 2000,
                    Color = "#9C27B0",
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (!await _context.Services.AnyAsync(s => s.Code == "MASSAGE_CHILD" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "MASSAGE_CHILD",
                    Name = "Массаж детский, 30 мин",
                    Category = ServiceCategory.Procedure,
                    Description = "Детский массаж",
                    DurationMinutes = 30,
                    Price = 1800,
                    Color = "#9C27B0",
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            // Логопедия
            if (!await _context.Services.AnyAsync(s => s.Code == "SPEECH_SOUNDS" && !s.IsDeleted))
            {
                newServices.Add(new Service
                {
                    Code = "SPEECH_SOUNDS",
                    Name = "Занятие по постановке звуков",
                    Category = ServiceCategory.Rehab,
                    Description = "Логопедическое занятие по постановке звуков",
                    DurationMinutes = 30,
                    Price = 2000,
                    Color = "#E91E63", // Розовый
                    ServiceType = ServiceType.Medical,
                    IsActive = true
                });
            }

            if (newServices.Any())
            {
                _context.Services.AddRange(newServices);
                await _context.SaveChangesAsync();
                _logger.LogInformation("Создано {Count} новых услуг", newServices.Count);
            }

            // Привязываем услуги к сотрудникам, кабинетам и оборудованию
            await LinkServicesToResourcesAsync();

            _logger.LogInformation("✅ Услуги и связи успешно созданы!");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании услуг");
            throw;
        }
    }

    private string GenerateCode(string name)
    {
        // Простая генерация кода из названия
        var code = name
            .Replace(" ", "_")
            .Replace("-", "_")
            .Replace(",", "")
            .Replace(".", "")
            .ToUpperInvariant();

        // Ограничиваем длину
        if (code.Length > 50)
        {
            code = code.Substring(0, 50);
        }

        return code;
    }

    private string GetColorForCategory(ServiceCategory category)
    {
        return category switch
        {
            ServiceCategory.Consultation => "#4CAF50", // Зеленый
            ServiceCategory.Procedure => "#2196F3", // Синий
            ServiceCategory.Diagnostics => "#FFC107", // Желтый
            ServiceCategory.Rehab => "#FF9800", // Оранжевый
            _ => "#757575" // Серый
        };
    }

    private async Task LinkServicesToResourcesAsync()
    {
        _logger.LogInformation("Привязка услуг к ресурсам...");

        // Получаем услуги
        var services = await _context.Services
            .Where(s => !s.IsDeleted && s.IsActive)
            .ToListAsync();

        // Получаем сотрудников
        var staff = await _context.Staff
            .Where(s => !s.IsDeleted && s.IsActive)
            .ToListAsync();

        // Получаем кабинеты
        var rooms = await _context.Rooms
            .Where(r => !r.IsDeleted && r.IsActive)
            .ToListAsync();

        // Получаем оборудование
        var equipment = await _context.Equipment
            .Where(e => !e.IsDeleted && e.IsActive)
            .ToListAsync();

        foreach (var service in services)
        {
            // Привязываем к сотрудникам по должности/специализации
            var relevantStaff = staff.Where(s =>
                service.Code.Contains("CONSULT") && (s.Position.Contains("врач") || s.Position.Contains("Врач")) ||
                service.Code.Contains("MASSAGE") && (s.Position.Contains("массаж") || s.Position.Contains("Массаж")) ||
                service.Code.Contains("LFK") && (s.Position.Contains("ЛФК") || s.Position.Contains("инструктор")) ||
                service.Code.Contains("PHYSIO") && (s.Position.Contains("физио") || s.Position.Contains("Физио")) ||
                service.Code.Contains("SPEECH") && (s.Position.Contains("логопед") || s.Position.Contains("Логопед"))
            ).Take(3).ToList(); // Берем до 3 сотрудников на услугу

            foreach (var s in relevantStaff)
            {
                var existingLink = await _context.ServiceStaffs
                    .FirstOrDefaultAsync(ss => ss.ServiceId == service.Id && ss.StaffId == s.Id && !ss.IsDeleted);

                if (existingLink == null)
                {
                    _context.ServiceStaffs.Add(new ServiceStaff
                    {
                        ServiceId = service.Id,
                        StaffId = s.Id,
                        IsActive = true,
                        AssignedDate = DateTime.UtcNow
                    });
                }
            }

            // Привязываем к кабинетам по типу услуги
            var relevantRooms = rooms.Where(r =>
                service.Code.Contains("CONSULT") && (r.Name.Contains("кабинет") || r.Name.Contains("Кабинет")) ||
                service.Code.Contains("MASSAGE") && (r.Name.Contains("массаж") || r.Name.Contains("Массаж")) ||
                service.Code.Contains("LFK") && (r.Name.Contains("ЛФК") || r.Name.Contains("зал")) ||
                service.Code.Contains("PHYSIO") && (r.Name.Contains("физио") || r.Name.Contains("Физио")) ||
                service.Code.Contains("SPEECH") && (r.Name.Contains("логопед") || r.Name.Contains("Логопед"))
            ).Take(2).ToList(); // Берем до 2 кабинетов на услугу

            foreach (var room in relevantRooms)
            {
                var existingLink = await _context.ServiceRooms
                    .FirstOrDefaultAsync(sr => sr.ServiceId == service.Id && sr.RoomId == room.Id && !sr.IsDeleted);

                if (existingLink == null)
                {
                    _context.ServiceRooms.Add(new ServiceRoom
                    {
                        ServiceId = service.Id,
                        RoomId = room.Id,
                        IsActive = true,
                        AssignedDate = DateTime.UtcNow
                    });
                }
            }

            // Привязываем оборудование (только для услуг, требующих оборудование)
            if (service.Code.Contains("UWT") || service.Code.Contains("MECHANOTHERAPY") || service.Code.Contains("ELECTROPHORESIS"))
            {
                var relevantEquipment = equipment.Where(e =>
                    service.Code.Contains("UWT") && (e.Name.Contains("УВТ") || e.Name.Contains("ударно")) ||
                    service.Code.Contains("MECHANOTHERAPY") && (e.Name.Contains("Артромот") || e.Name.Contains("механо")) ||
                    service.Code.Contains("ELECTROPHORESIS") && (e.Name.Contains("электрофорез") || e.Name.Contains("Электрофорез"))
                ).Take(1).ToList();

                foreach (var eq in relevantEquipment)
                {
                    var existingLink = await _context.ServiceEquipments
                        .FirstOrDefaultAsync(se => se.ServiceId == service.Id && se.EquipmentId == eq.Id && !se.IsDeleted);

                    if (existingLink == null)
                    {
                        _context.ServiceEquipments.Add(new ServiceEquipment
                        {
                            ServiceId = service.Id,
                            EquipmentId = eq.Id,
                            IsRequired = true,
                            Quantity = 1,
                            AssignedDate = DateTime.UtcNow
                        });
                    }
                }
            }
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("✅ Привязка услуг к ресурсам завершена");
    }
}

