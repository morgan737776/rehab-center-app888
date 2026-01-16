using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.API.Data;

/// <summary>
/// Seeder для создания тестовых данных для "Мой кабинет" врача Криворотько Михаил Сергеевич
/// </summary>
public class WorkplaceTestDataSeeder
{
    private readonly RehabCenterDbContext _context;
    private readonly IClinicalDocumentService _documentService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<WorkplaceTestDataSeeder> _logger;
    private readonly Random _random = new Random();

    public WorkplaceTestDataSeeder(
        RehabCenterDbContext context,
        IClinicalDocumentService documentService,
        UserManager<ApplicationUser> userManager,
        ILogger<WorkplaceTestDataSeeder> logger)
    {
        _context = context;
        _documentService = documentService;
        _userManager = userManager;
        _logger = logger;
    }

    /// <summary>
    /// Создать тестовые данные для "Мой кабинет"
    /// </summary>
    public async Task SeedWorkplaceTestDataAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Начало создания тестовых данных для 'Мой кабинет'...");

        // 1. Находим врача Криворотько Михаил Сергеевич
        var doctorUser = await _userManager.FindByEmailAsync("KrivorotkoMS@social.mos.ru");
        if (doctorUser == null)
        {
            _logger.LogWarning("Врач с email KrivorotkoMS@social.mos.ru не найден. Создаем пользователя...");
            
            // Создаем пользователя
            doctorUser = new ApplicationUser
            {
                UserName = "KrivorotkoMS@social.mos.ru",
                Email = "KrivorotkoMS@social.mos.ru",
                EmailConfirmed = true,
                FirstName = "Михаил",
                LastName = "Криворотько",
                MiddleName = "Сергеевич",
                IsActive = true
            };

            var createResult = await _userManager.CreateAsync(doctorUser, "PxK-2ck-pEu-hJG");
            if (!createResult.Succeeded)
            {
                _logger.LogError("Не удалось создать пользователя: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
                return;
            }
        }

        // 2. Находим или создаем Staff для этого пользователя
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.UserId == doctorUser.Id, cancellationToken);

        if (staff == null)
        {
            _logger.LogInformation("Создаем Staff для врача Криворотько...");
            staff = new Staff
            {
                Id = Guid.NewGuid(),
                UserId = doctorUser.Id,
                FirstName = "Михаил",
                LastName = "Криворотько",
                MiddleName = "Сергеевич",
                Position = "Врач-реабилитолог",
                Specialization = "Реабилитология",
                Phone = "+7 (495) 123-45-67",
                Email = "KrivorotkoMS@social.mos.ru",
                HireDate = DateTime.UtcNow.AddYears(-2),
                IsActive = true,
                IsDeleted = false
            };
            await _context.Staff.AddAsync(staff, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation("Врач найден/создан: {StaffId}, {FullName}", staff.Id, $"{staff.LastName} {staff.FirstName} {staff.MiddleName}");

        // 3. Получаем существующих пациентов
        var patients = await _context.Patients
            .Where(p => !p.IsDeleted)
            .Take(15) // Берем 15 пациентов для разнообразия
            .ToListAsync(cancellationToken);

        if (patients.Count == 0)
        {
            _logger.LogWarning("Нет пациентов в системе. Создание тестовых данных невозможно.");
            return;
        }

        _logger.LogInformation("Найдено {Count} пациентов", patients.Count);

        // 4. Создаем приемы на сегодня и ближайшие дни
        var today = DateTime.UtcNow.Date;
        var appointmentsCreated = 0;
        var encountersCreated = 0;

        for (int dayOffset = -7; dayOffset <= 7; dayOffset++)
        {
            var appointmentDate = today.AddDays(dayOffset);
            var appointmentsCount = dayOffset == 0 ? 8 : (dayOffset > 0 ? _random.Next(3, 8) : _random.Next(2, 6));

            for (int i = 0; i < appointmentsCount; i++)
            {
                var patient = patients[_random.Next(patients.Count)];
                var hour = dayOffset == 0 ? 9 + i : 9 + _random.Next(0, 8);
                var minute = _random.Next(0, 2) * 30; // 0 или 30 минут
                var appointmentDateTime = appointmentDate.AddHours(hour).AddMinutes(minute);

                // Проверяем, нет ли уже приема на это время
                var existingAppointment = await _context.Appointments
                    .AnyAsync(a => a.StaffId == staff.Id && 
                                   a.ScheduledDateTime.Date == appointmentDateTime.Date &&
                                   Math.Abs((a.ScheduledDateTime - appointmentDateTime).TotalMinutes) < 30,
                              cancellationToken);

                if (existingAppointment) continue;

                // Определяем статус Encounter
                var encounterStatus = dayOffset < 0 ? EncounterStatus.Completed :
                                     dayOffset == 0 && hour < DateTime.UtcNow.Hour ? EncounterStatus.Completed :
                                     dayOffset == 0 && hour == DateTime.UtcNow.Hour ? EncounterStatus.InProgress :
                                     EncounterStatus.Scheduled;

                var startTime = appointmentDateTime;
                DateTime? endTime = dayOffset < 0 || (dayOffset == 0 && hour < DateTime.UtcNow.Hour)
                    ? appointmentDateTime.AddMinutes(30)
                    : null;

                // Создаем Encounter
                var encounter = new Encounter
                {
                    Id = Guid.NewGuid(),
                    PatientId = patient.Id,
                    StaffId = staff.Id,
                    Type = EncounterType.Visit,
                    Class = EncounterClass.Ambulatory,
                    Status = encounterStatus,
                    StartTime = startTime,
                    EndTime = endTime,
                    CreatedAt = DateTime.UtcNow.AddDays(-30 + dayOffset)
                };

                await _context.Encounters.AddAsync(encounter, cancellationToken);
                encountersCreated++;

                // Получаем или создаем Service для Appointment
                var service = await _context.Services
                    .FirstOrDefaultAsync(s => s.Name.Contains("Консультация") || s.Name.Contains("Осмотр"), cancellationToken);
                
                if (service == null)
                {
                    // Создаем базовый сервис, если его нет
                    service = new Service
                    {
                        Id = Guid.NewGuid(),
                        Name = "Консультация врача-реабилитолога",
                        Description = "Консультация и осмотр пациента",
                        DurationMinutes = 30,
                        Price = 0,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    await _context.Services.AddAsync(service, cancellationToken);
                    await _context.SaveChangesAsync(cancellationToken);
                }

                // Создаем Appointment
                var appointmentStatus = encounter.Status == EncounterStatus.Completed ? AppointmentStatus.Completed :
                                       encounter.Status == EncounterStatus.InProgress ? AppointmentStatus.InProgress :
                                       AppointmentStatus.Scheduled;

                var appointment = new Appointment
                {
                    Id = Guid.NewGuid(),
                    PatientId = patient.Id,
                    StaffId = staff.Id,
                    ServiceId = service.Id,
                    ScheduledDateTime = appointmentDateTime,
                    DurationMinutes = 30,
                    Status = appointmentStatus,
                    FormType = RehabFormType.Outpatient,
                    Notes = dayOffset == 0 ? "Прием на сегодня" : $"Прием на {appointmentDate:dd.MM.yyyy}",
                    CreatedAt = DateTime.UtcNow.AddDays(-30 + dayOffset)
                };

                // Связываем Encounter с Appointment
                encounter.AppointmentId = appointment.Id;

                await _context.Appointments.AddAsync(appointment, cancellationToken);
                appointmentsCreated++;

                // Для завершенных приемов создаем клинические документы
                if (encounter.Status == EncounterStatus.Completed && _random.Next(10) < 8) // 80% завершенных приемов имеют документы
                {
                    var documentTypes = new[] 
                    { 
                        ClinicalDocumentType.SOAPNote,
                        ClinicalDocumentType.ProgressNote,
                        ClinicalDocumentType.DischargeSummary
                    };
                    var documentType = documentTypes[_random.Next(documentTypes.Length)];

                    var isSigned = _random.Next(10) < 7; // 70% подписаны

                    var document = new ClinicalDocument
                    {
                        Id = Guid.NewGuid(),
                        EncounterId = encounter.Id,
                        StaffId = staff.Id,
                        DocumentType = documentType,
                        Title = GetDocumentTitle(documentType),
                        StructuredData = GenerateDocumentContent(patient, documentType),
                        ExaminationDate = appointmentDateTime,
                        IsSigned = isSigned,
                        SignedAt = isSigned ? appointmentDateTime.AddMinutes(35) : null,
                        SignedByStaffId = isSigned ? staff.Id : null,
                        CreatedAt = appointmentDateTime.AddMinutes(5),
                        CreatedByStaffId = staff.Id
                    };

                    await _context.ClinicalDocuments.AddAsync(document, cancellationToken);
                }
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Создано {Appointments} приемов и {Encounters} случаев обслуживания", appointmentsCreated, encountersCreated);

        // 5. Создаем дополнительные документы (черновики)
        var draftDocumentsCount = _random.Next(5, 10);
        for (int i = 0; i < draftDocumentsCount; i++)
        {
            var patient = patients[_random.Next(patients.Count)];
            // Находим или создаем Encounter для черновика
            var encounter = await _context.Encounters
                .Where(e => e.PatientId == patient.Id && e.StaffId == staff.Id && !e.IsDeleted)
                .OrderByDescending(e => e.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
            
            if (encounter == null)
            {
                // Создаем новый Encounter для черновика
                encounter = new Encounter
                {
                    Id = Guid.NewGuid(),
                    PatientId = patient.Id,
                    StaffId = staff.Id,
                    Type = EncounterType.Visit,
                    Status = EncounterStatus.InProgress,
                    StartTime = DateTime.UtcNow.AddDays(-_random.Next(1, 7)),
                    CreatedAt = DateTime.UtcNow.AddDays(-_random.Next(1, 7))
                };
                await _context.Encounters.AddAsync(encounter, cancellationToken);
            }
            
            var document = new ClinicalDocument
            {
                Id = Guid.NewGuid(),
                EncounterId = encounter.Id,
                StaffId = staff.Id,
                DocumentType = ClinicalDocumentType.SOAPNote,
                Title = $"Черновик протокола осмотра - {patient.LastName} {patient.FirstName}",
                StructuredData = $"{{\"text\": \"Черновик документа для пациента {patient.LastName} {patient.FirstName} {patient.MiddleName}.\\n\\nТребуется доработка.\"}}",
                ExaminationDate = DateTime.UtcNow.AddDays(-_random.Next(1, 7)),
                IsSigned = false,
                CreatedAt = DateTime.UtcNow.AddDays(-_random.Next(1, 7)),
                CreatedByStaffId = staff.Id
            };

            await _context.ClinicalDocuments.AddAsync(document, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Создано {Count} черновиков документов", draftDocumentsCount);

        // 6. Создаем уведомления
        var notificationTypeStrings = new[] 
        { 
            "LabResult",
            "DocumentSigned",
            "AppointmentReminder",
            "SystemAlert"
        };

        var notificationsCount = _random.Next(10, 20);
        for (int i = 0; i < notificationsCount; i++)
        {
            var notificationType = notificationTypeStrings[_random.Next(notificationTypeStrings.Length)];
            var isRead = _random.Next(10) < 4; // 40% прочитаны

            var notification = new Notification
            {
                Id = Guid.NewGuid(),
                UserId = doctorUser.Id,
                Type = notificationType,
                Title = GetNotificationTitle(notificationType),
                Message = GetNotificationMessage(notificationType),
                IsRead = isRead,
                CreatedAt = DateTime.UtcNow.AddHours(-_random.Next(0, 48))
            };

            await _context.Notifications.AddAsync(notification, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Создано {Count} уведомлений", notificationsCount);

        _logger.LogInformation("Тестовые данные для 'Мой кабинет' успешно созданы!");
    }

    private string GetDocumentTitle(ClinicalDocumentType type)
    {
        return type switch
        {
            ClinicalDocumentType.SOAPNote => "Протокол осмотра",
            ClinicalDocumentType.ProgressNote => "Запись о прогрессе",
            ClinicalDocumentType.DischargeSummary => "Выписной эпикриз",
            _ => "Клинический документ"
        };
    }

    private string GenerateDocumentContent(Patient patient, ClinicalDocumentType type)
    {
        var baseContent = $@"Пациент: {patient.LastName} {patient.FirstName} {patient.MiddleName}
Дата рождения: {patient.DateOfBirth:dd.MM.yyyy}
Возраст: {(DateTime.UtcNow.Year - patient.DateOfBirth.Year)} лет

";

        var content = type switch
        {
            ClinicalDocumentType.SOAPNote => baseContent + @"ОБЪЕКТИВНЫЙ ОСМОТР:
Общее состояние удовлетворительное. Сознание ясное. Кожные покровы обычной окраски, чистые.
Дыхание везикулярное, хрипов нет. Тоны сердца ритмичные, ясные.
Живот мягкий, безболезненный. Печень, селезенка не увеличены.
Стул регулярный. Мочеиспускание свободное, безболезненное.

ЗАКЛЮЧЕНИЕ:
Состояние стабильное. Рекомендовано продолжение реабилитационного лечения.",
            ClinicalDocumentType.ProgressNote => baseContent + @"ОТМЕТКА О ПРОГРЕССЕ:
Пациент отмечает улучшение самочувствия. Болевой синдром уменьшился.
Активность увеличилась. Выполняет рекомендации по ЛФК.

ПЛАН:
Продолжить текущую терапию. Контрольный осмотр через 2 недели.",
            ClinicalDocumentType.ConsultationNote => baseContent + @"КОНСУЛЬТАЦИЯ:
Пациент направлен на консультацию. Проведен осмотр.
Даны рекомендации по дальнейшему лечению.

РЕКОМЕНДАЦИИ:
Соблюдение режима. Прием назначенных препаратов.",
            _ => baseContent + "Документ создан."
        };
        
        // Возвращаем как JSON строку
        return JsonSerializer.Serialize(new { text = content });
    }

    private string GetNotificationTitle(string type)
    {
        return type switch
        {
            "LabResult" => "Новые результаты анализов",
            "DocumentSigned" => "Документ подписан",
            "AppointmentReminder" => "Напоминание о приеме",
            "SystemAlert" => "Системное уведомление",
            _ => "Уведомление"
        };
    }

    private string GetNotificationMessage(string type)
    {
        return type switch
        {
            "LabResult" => "Получены новые результаты лабораторных исследований. Требуется ознакомление.",
            "DocumentSigned" => "Документ был успешно подписан и сохранен в системе.",
            "AppointmentReminder" => "Напоминание: у вас запланирован прием через 30 минут.",
            "SystemAlert" => "Системное обновление завершено. Все функции доступны.",
            _ => "Новое уведомление"
        };
    }
}

