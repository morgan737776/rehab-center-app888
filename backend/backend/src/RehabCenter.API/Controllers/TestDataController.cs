using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Controllers;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для создания тестовых данных (только для разработки)
/// </summary>
[ApiController]
[Route("api/test-data")]
[Authorize(Policy = "AdminOnly")]
public class TestDataController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<TestDataController> _logger;

    public TestDataController(RehabCenterDbContext context, ILogger<TestDataController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Создать 10 тестовых пациентов
    /// </summary>
    [HttpPost("patients")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> CreateTestPatients()
    {
        try
        {
            // Проверяем, есть ли уже пациенты
            var existingCount = await _context.Patients.CountAsync(p => !p.IsDeleted);
            if (existingCount > 0)
            {
                return BadRequest(new { message = $"В базе данных уже есть {existingCount} пациентов. Удалите существующих перед созданием тестовых данных." });
            }

            var patients = new List<Patient>
            {
                // 1. Пожилой пациент (75 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Иван",
                    LastName = "Петров",
                    MiddleName = "Сергеевич",
                    DateOfBirth = new DateTime(1949, 3, 15),
                    Gender = Gender.Male, // Мужской
                    Phone = "+7 (495) 123-45-67",
                    Email = "ivan.petrov@example.com",
                    RegisteredAddress = "г. Москва, ул. Ленина, д. 10, кв. 25",
                    ActualAddress = "г. Москва, ул. Ленина, д. 10, кв. 25",
                    PassportSeries = "45 01",
                    PassportNumber = "123456",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(2000, 5, 20),
                    PassportSubdivisionCode = "770-001",
                    SNILS = "123-456-789-01",
                    MedicalPolicy = "1234567890123456",
                    DisabilityGroup = DisabilityGroup.GroupII, // II группа
                    LegalCapacityStatus = 0, // Дееспособный
                    BloodType = "A(II) Rh+",
                    Height = 175,
                    Weight = 82,
                    Allergies = "Пенициллин",
                    MedicalHistory = "Гипертоническая болезнь III степени, ИБС, состояние после инфаркта миокарда (2018).",
                    CreatedAt = DateTime.UtcNow.AddDays(-30)
                },

                // 2. Средний возраст (45 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Мария",
                    LastName = "Сидорова",
                    MiddleName = "Александровна",
                    DateOfBirth = new DateTime(1979, 7, 22),
                    Gender = Gender.Female, // Женский
                    Phone = "+7 (495) 234-56-78",
                    Email = "maria.sidorova@example.com",
                    RegisteredAddress = "г. Москва, пр-т Мира, д. 25, кв. 48",
                    ActualAddress = "г. Москва, пр-т Мира, д. 25, кв. 48",
                    PassportSeries = "45 02",
                    PassportNumber = "234567",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(2002, 8, 15),
                    PassportSubdivisionCode = "770-002",
                    SNILS = "234-567-890-12",
                    MedicalPolicy = "2345678901234567",
                    DisabilityGroup = null,
                    LegalCapacityStatus = 0,
                    BloodType = "B(III) Rh+",
                    Height = 165,
                    Weight = 68,
                    Allergies = null,
                    MedicalHistory = "Состояние после операции на позвоночнике (2020). Требуется реабилитация.",
                    CreatedAt = DateTime.UtcNow.AddDays(-25)
                },

                // 3. Молодой взрослый (28 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Алексей",
                    LastName = "Козлов",
                    MiddleName = "Дмитриевич",
                    DateOfBirth = new DateTime(1996, 11, 8),
                    Gender = Gender.Male,
                    Phone = "+7 (495) 345-67-89",
                    Email = "alexey.kozlov@example.com",
                    RegisteredAddress = "г. Москва, ул. Тверская, д. 5, кв. 12",
                    ActualAddress = "г. Москва, ул. Тверская, д. 5, кв. 12",
                    PassportSeries = "45 03",
                    PassportNumber = "345678",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(2014, 3, 10),
                    PassportSubdivisionCode = "770-003",
                    SNILS = "345-678-901-23",
                    MedicalPolicy = "3456789012345678",
                    DisabilityGroup = null,
                    LegalCapacityStatus = 0,
                    BloodType = "O(I) Rh+",
                    Height = 180,
                    Weight = 75,
                    Allergies = null,
                    MedicalHistory = "Травма коленного сустава при занятии спортом (2024). Требуется восстановительное лечение.",
                    CreatedAt = DateTime.UtcNow.AddDays(-20)
                },

                // 4. Пожилая женщина (68 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Анна",
                    LastName = "Иванова",
                    MiddleName = "Петровна",
                    DateOfBirth = new DateTime(1956, 2, 14),
                    Gender = Gender.Female,
                    Phone = "+7 (495) 456-78-90",
                    Email = "anna.ivanova@example.com",
                    RegisteredAddress = "г. Москва, ул. Арбат, д. 15, кв. 7",
                    ActualAddress = "г. Москва, ул. Арбат, д. 15, кв. 7",
                    PassportSeries = "45 04",
                    PassportNumber = "456789",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(1998, 6, 25),
                    PassportSubdivisionCode = "770-004",
                    SNILS = "456-789-012-34",
                    MedicalPolicy = "4567890123456789",
                    DisabilityGroup = DisabilityGroup.GroupIII, // III группа
                    LegalCapacityStatus = 0,
                    BloodType = "A(II) Rh-",
                    Height = 160,
                    Weight = 72,
                    Allergies = "Аспирин, йод",
                    MedicalHistory = "Остеоартроз коленных суставов, сахарный диабет 2 типа. Требуется комплексная реабилитация.",
                    CreatedAt = DateTime.UtcNow.AddDays(-15)
                },

                // 5. Ребенок-инвалид (12 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Дмитрий",
                    LastName = "Смирнов",
                    MiddleName = "Андреевич",
                    DateOfBirth = new DateTime(2012, 9, 3),
                    Gender = Gender.Male,
                    Phone = "+7 (495) 567-89-01",
                    Email = "dmitry.smirnov@example.com",
                    RegisteredAddress = "г. Москва, ул. Садовая, д. 20, кв. 33",
                    ActualAddress = "г. Москва, ул. Садовая, д. 20, кв. 33",
                    PassportSeries = null,
                    PassportNumber = null,
                    PassportIssuedBy = null,
                    PassportIssueDate = null,
                    PassportSubdivisionCode = null,
                    SNILS = "567-890-123-45",
                    MedicalPolicy = "5678901234567890",
                    DisabilityGroup = DisabilityGroup.Child, // Ребенок-инвалид
                    LegalCapacityStatus = 0,
                    GuardianFullName = "Смирнова Елена Викторовна",
                    GuardianRelation = "Мать",
                    GuardianPhone = "+7 (495) 567-89-02",
                    GuardianPassportSeries = "45 05",
                    GuardianPassportNumber = "567890",
                    GuardianDecisionBasis = "Свидетельство о рождении",
                    GuardianDocumentNumber = "I-МЮ №123456",
                    GuardianDocumentDate = new DateTime(2012, 9, 10),
                    BloodType = "O(I) Rh+",
                    Height = 145,
                    Weight = 38,
                    Allergies = "Молочные продукты",
                    MedicalHistory = "Детский церебральный паралич, спастическая диплегия. Требуется постоянная реабилитация.",
                    CreatedAt = DateTime.UtcNow.AddDays(-10)
                },

                // 6. Средний возраст (52 года)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Елена",
                    LastName = "Волкова",
                    MiddleName = "Николаевна",
                    DateOfBirth = new DateTime(1972, 4, 18),
                    Gender = Gender.Female,
                    Phone = "+7 (495) 678-90-12",
                    Email = "elena.volkova@example.com",
                    RegisteredAddress = "г. Москва, ул. Пушкина, д. 8, кв. 19",
                    ActualAddress = "г. Москва, ул. Пушкина, д. 8, кв. 19",
                    PassportSeries = "45 06",
                    PassportNumber = "678901",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(2001, 9, 12),
                    PassportSubdivisionCode = "770-006",
                    SNILS = "678-901-234-56",
                    MedicalPolicy = "6789012345678901",
                    DisabilityGroup = null,
                    LegalCapacityStatus = 0,
                    BloodType = "AB(IV) Rh+",
                    Height = 168,
                    Weight = 70,
                    Allergies = null,
                    MedicalHistory = "Состояние после инсульта (2023). Нарушение речи и движения правой стороны. Требуется активная реабилитация.",
                    CreatedAt = DateTime.UtcNow.AddDays(-8)
                },

                // 7. Молодой взрослый (35 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Сергей",
                    LastName = "Новиков",
                    MiddleName = "Владимирович",
                    DateOfBirth = new DateTime(1989, 12, 5),
                    Gender = Gender.Male,
                    Phone = "+7 (495) 789-01-23",
                    Email = "sergey.novikov@example.com",
                    RegisteredAddress = "г. Москва, ул. Гагарина, д. 30, кв. 55",
                    ActualAddress = "г. Москва, ул. Гагарина, д. 30, кв. 55",
                    PassportSeries = "45 07",
                    PassportNumber = "789012",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(2007, 4, 20),
                    PassportSubdivisionCode = "770-007",
                    SNILS = "789-012-345-67",
                    MedicalPolicy = "7890123456789012",
                    DisabilityGroup = null,
                    LegalCapacityStatus = 0,
                    BloodType = "B(III) Rh-",
                    Height = 178,
                    Weight = 80,
                    Allergies = null,
                    MedicalHistory = "Травма позвоночника в результате ДТП (2024). Частичный паралич нижних конечностей. Требуется интенсивная реабилитация.",
                    CreatedAt = DateTime.UtcNow.AddDays(-5)
                },

                // 8. Пожилой пациент (80 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Николай",
                    LastName = "Федоров",
                    MiddleName = "Иванович",
                    DateOfBirth = new DateTime(1944, 1, 20),
                    Gender = Gender.Male,
                    Phone = "+7 (495) 890-12-34",
                    Email = null,
                    RegisteredAddress = "г. Москва, ул. Чайковского, д. 12, кв. 4",
                    ActualAddress = "г. Москва, ул. Чайковского, д. 12, кв. 4",
                    PassportSeries = "45 08",
                    PassportNumber = "890123",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(1995, 10, 5),
                    PassportSubdivisionCode = "770-008",
                    SNILS = "890-123-456-78",
                    MedicalPolicy = "8901234567890123",
                    DisabilityGroup = DisabilityGroup.GroupI, // I группа
                    LegalCapacityStatus = 0,
                    BloodType = "A(II) Rh+",
                    Height = 172,
                    Weight = 78,
                    Allergies = "Множественные лекарственные аллергии",
                    MedicalHistory = "Болезнь Паркинсона, деменция легкой степени, хроническая сердечная недостаточность. Требуется паллиативная помощь и реабилитация.",
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },

                // 9. Средний возраст (48 лет)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Ольга",
                    LastName = "Морозова",
                    MiddleName = "Сергеевна",
                    DateOfBirth = new DateTime(1976, 6, 30),
                    Gender = Gender.Female,
                    Phone = "+7 (495) 901-23-45",
                    Email = "olga.morozova@example.com",
                    RegisteredAddress = "г. Москва, ул. Ломоносова, д. 18, кв. 42",
                    ActualAddress = "г. Москва, ул. Ломоносова, д. 18, кв. 42",
                    PassportSeries = "45 09",
                    PassportNumber = "901234",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(2003, 7, 18),
                    PassportSubdivisionCode = "770-009",
                    SNILS = "901-234-567-89",
                    MedicalPolicy = "9012345678901234",
                    DisabilityGroup = null,
                    LegalCapacityStatus = 0,
                    BloodType = "O(I) Rh-",
                    Height = 162,
                    Weight = 65,
                    Allergies = null,
                    MedicalHistory = "Ревматоидный артрит, множественные поражения суставов. Требуется комплексная реабилитация и физиотерапия.",
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },

                // 10. Молодой взрослый (32 года)
                new Patient
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Андрей",
                    LastName = "Лебедев",
                    MiddleName = "Олегович",
                    DateOfBirth = new DateTime(1992, 10, 12),
                    Gender = Gender.Male,
                    Phone = "+7 (495) 012-34-56",
                    Email = "andrey.lebedev@example.com",
                    RegisteredAddress = "г. Москва, ул. Свободы, д. 22, кв. 15",
                    ActualAddress = "г. Москва, ул. Свободы, д. 22, кв. 15",
                    PassportSeries = "45 10",
                    PassportNumber = "012345",
                    PassportIssuedBy = "ОУФМС России по г. Москве",
                    PassportIssueDate = new DateTime(2010, 11, 8),
                    PassportSubdivisionCode = "770-010",
                    SNILS = "012-345-678-90",
                    MedicalPolicy = "0123456789012345",
                    DisabilityGroup = null,
                    LegalCapacityStatus = 0,
                    BloodType = "B(III) Rh+",
                    Height = 185,
                    Weight = 88,
                    Allergies = "Пыльца березы",
                    MedicalHistory = "Состояние после эндопротезирования тазобедренного сустава (2024). Требуется восстановительное лечение и ЛФК.",
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                }
            };

            await _context.Patients.AddRangeAsync(patients);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Создано {Count} тестовых пациентов", patients.Count);

            return Ok(new 
            {
                message = $"Успешно создано {patients.Count} тестовых пациентов",
                count = patients.Count,
                patients = patients.Select(p => new
                {
                    id = p.Id,
                    fullName = $"{p.LastName} {p.FirstName} {p.MiddleName}",
                    age = DateTime.Now.Year - p.DateOfBirth.Year - (DateTime.Now.DayOfYear < p.DateOfBirth.DayOfYear ? 1 : 0),
                    gender = p.Gender == 0 ? "Мужской" : "Женский",
                    disabilityGroup = p.DisabilityGroup.HasValue ? $"Группа {p.DisabilityGroup}" : "Нет"
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании тестовых пациентов");
            return StatusCode(500, new { message = "Ошибка при создании тестовых пациентов", error = ex.Message });
        }
    }
}
