using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using System.Text.Json;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// Умный seeder для создания тестовых данных с реалистичными сценариями
/// V3.0: Enterprise-level test data generation
/// </summary>
public class SmartDataSeeder
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SmartDataSeeder> _logger;

    public SmartDataSeeder(
        RehabCenterDbContext context,
        ILogger<SmartDataSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Создать все тестовые сценарии
    /// </summary>
    public async Task SeedAllScenariosAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Начало создания умных тестовых данных...");

        // Сценарий А: Конфликт лекарств
        await SeedDrugConflictScenarioAsync(cancellationToken);

        // Сценарий Б: Блокировка отмены
        await SeedCancellationBlockScenarioAsync(cancellationToken);

        // Сценарий В: Fuzzy Matching (дубликаты)
        await SeedFuzzyMatchingScenarioAsync(cancellationToken);

        _logger.LogInformation("Умные тестовые данные успешно созданы!");
    }

    #region Сценарий А: Конфликт лекарств

    /// <summary>
    /// Сценарий А: "Конфликт лекарств"
    /// Создает пациента "Петров Опасный", который принимает Варфарин,
    /// и пытается назначить ему Аспирин (критическое взаимодействие)
    /// </summary>
    public async Task SeedDrugConflictScenarioAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Создание сценария А: Конфликт лекарств...");

        // 1. Создаем или находим препараты
        var warfarin = await FindOrCreateDrugAsync(
            "Варфарин",
            "Warfarin",
            "Антикоагулянт",
            cancellationToken);

        var aspirin = await FindOrCreateDrugAsync(
            "Аспирин",
            "Aspirin",
            "Антиагрегант",
            cancellationToken);

        // 2. Создаем запись о взаимодействии Варфарин + Аспирин
        var existingInteraction = await _context.DrugInteractions
            .FirstOrDefaultAsync(di =>
                (di.Drug1Id == warfarin.Id && di.Drug2Id == aspirin.Id) ||
                (di.Drug1Id == aspirin.Id && di.Drug2Id == warfarin.Id),
                cancellationToken);

        if (existingInteraction == null)
        {
            var interaction = new DrugInteraction
            {
                Drug1Id = warfarin.Id,
                Drug2Id = aspirin.Id,
                SeverityLevel = "Критическое",
                Description = "Одновременный прием Варфарина и Аспирина значительно увеличивает риск кровотечений, включая желудочно-кишечные и внутричерепные кровоизлияния.",
                ClinicalSignificance = "Критическое взаимодействие. Риск тяжелых кровотечений.",
                Recommendations = "Избегать одновременного назначения. Рассмотреть альтернативные антиагреганты или скорректировать дозу Варфарина под контролем МНО.",
                RequiresMonitoring = true,
                CanBeTakenTogetherWithAdjustment = false,
                Source = "FDA, Micromedex"
            };

            _context.DrugInteractions.Add(interaction);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Создано взаимодействие: Варфарин + Аспирин");
        }

        // 3. Создаем пациента "Петров Опасный"
        var patient = await FindOrCreatePatientAsync(
            "Петров",
            "Опасный",
            "Тестович",
            new DateTime(1975, 5, 15),
            "123-456-789 01",
            cancellationToken);

        // 4. Устанавливаем CurrentMedications (из ЕМК) - пациент принимает Варфарин
        patient.CurrentMedications = "Варфарин";
        patient.MedicalHistory = "Фибрилляция предсердий. Принимает Варфарин для профилактики тромбоэмболий.";
        patient.IsEMKSynced = true;
        patient.LastSyncedWithEMK = DateTime.UtcNow;

        // Создаем активное назначение Варфарина
        var warfarinMedication = await _context.Medications
            .FirstOrDefaultAsync(m =>
                m.PatientId == patient.Id &&
                m.DrugId == warfarin.Id &&
                m.IsActive &&
                !m.IsDeleted,
                cancellationToken);

        if (warfarinMedication == null)
        {
            warfarinMedication = new Medication
            {
                PatientId = patient.Id,
                DrugId = warfarin.Id,
                Dosage = "5 мг 1 раз в день",
                StartDate = DateTime.UtcNow.AddMonths(-6),
                IsActive = true,
                PrescribedBy = "Врач-кардиолог",
                Notes = "Для профилактики тромбоэмболий при фибрилляции предсердий"
            };

            _context.Medications.Add(warfarinMedication);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "✅ Сценарий А создан: Пациент {PatientId} ({LastName} {FirstName}) принимает Варфарин. " +
            "Попытка назначить Аспирин вызовет критическое предупреждение.",
            patient.Id, patient.LastName, patient.FirstName);

        // 5. Создаем врача для тестирования
        var doctor = await FindOrCreateDoctorAsync(
            lastName: "Тестов",
            firstName: "Врач",
            middleName: "Сценариевич",
            position: "Врач-терапевт",
            cancellationToken);

        _logger.LogInformation(
            "Сценарий А готов для тестирования:\n" +
            "  - Пациент: {PatientName} (ID: {PatientId})\n" +
            "  - Текущее лекарство: Варфарин\n" +
            "  - Тест: Попробуйте назначить Аспирин через API\n" +
            "  - Ожидаемый результат: Критическое предупреждение о взаимодействии",
            $"{patient.LastName} {patient.FirstName}", patient.Id);
    }

    #endregion

    #region Сценарий Б: Блокировка отмены

    /// <summary>
    /// Сценарий Б: "Блокировка отмены"
    /// Создает пациента с назначением, Encounter и подписанным документом.
    /// Попытка отменить назначение должна быть заблокирована.
    /// </summary>
    public async Task SeedCancellationBlockScenarioAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Создание сценария Б: Блокировка отмены...");

        // 1. Создаем пациента "Сидоров Стабильный"
        var patient = await FindOrCreatePatientAsync(
            "Сидоров",
            "Стабильный",
            "Документальный",
            new DateTime(1980, 3, 20),
            "234-567-890 12",
            cancellationToken);

        // 2. Создаем врача
        var doctor = await FindOrCreateDoctorAsync(
            lastName: "Подписывающий",
            firstName: "Доктор",
            middleName: "Тестович",
            position: "Врач-терапевт",
            cancellationToken);

        // 3. Создаем Appointment на вчера
        var appointmentDate = DateTime.UtcNow.AddDays(-1);
        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a =>
                a.PatientId == patient.Id &&
                a.StaffId == doctor.Id &&
                a.ScheduledDateTime.Date == appointmentDate.Date &&
                !a.IsDeleted,
                cancellationToken);

        if (appointment == null)
        {
            appointment = new Appointment
            {
                PatientId = patient.Id,
                StaffId = doctor.Id,
                ScheduledDateTime = appointmentDate,
                Status = AppointmentStatus.Completed,
                FormType = RehabFormType.Outpatient,
                Notes = "Плановый осмотр терапевта"
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync(cancellationToken);
        }

        // 4. Создаем Encounter (автоматически должен был создаться, но создадим явно)
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e =>
                e.AppointmentId == appointment.Id &&
                !e.IsDeleted,
                cancellationToken);

        if (encounter == null)
        {
            encounter = new Encounter
            {
                PatientId = patient.Id,
                StaffId = doctor.Id,
                AppointmentId = appointment.Id,
                StartTime = appointment.ScheduledDateTime,
                EndTime = appointment.ScheduledDateTime.AddMinutes(30),
                Type = EncounterType.Visit,
                Class = EncounterClass.Ambulatory,
                Status = EncounterStatus.Completed,
                ChiefComplaint = "Плановый осмотр"
            };

            _context.Encounters.Add(encounter);
            await _context.SaveChangesAsync(cancellationToken);
        }

        // 5. Создаем Клинический Документ и ПОДПИСЫВАЕМ его
        var document = await _context.ClinicalDocuments
            .FirstOrDefaultAsync(d =>
                d.EncounterId == encounter.Id &&
                d.Title == "Осмотр терапевта" &&
                !d.IsDeleted,
                cancellationToken);

        if (document == null)
        {
            document = new ClinicalDocument
            {
                EncounterId = encounter.Id,
                StaffId = doctor.Id,
                Title = "Осмотр терапевта",
                DocumentType = ClinicalDocumentType.SOAPNote,
                ExaminationDate = encounter.StartTime,
                StructuredData = System.Text.Json.JsonSerializer.Serialize(new
                {
                    subjective = new { complaints = "Жалоб нет" },
                    objective = new { examination = "Общее состояние удовлетворительное" },
                    assessment = new { diagnoses = new[] { new { icd10 = "Z00.0", description = "Общий осмотр" } } },
                    plan = new { recommendations = "Продолжить наблюдение" }
                }),
                IsSigned = true, // ⚠️ КЛЮЧЕВОЙ МОМЕНТ: Документ подписан!
                SignedAt = DateTime.UtcNow.AddDays(-1),
                SignedByStaffId = doctor.Id
            };

            _context.ClinicalDocuments.Add(document);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            // Обновляем, если документ уже есть, но не подписан
            if (!document.IsSigned)
            {
                document.IsSigned = true;
                document.SignedAt = DateTime.UtcNow.AddDays(-1);
                document.SignedByStaffId = doctor.Id;
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        _logger.LogInformation(
            "✅ Сценарий Б создан:\n" +
            "  - Пациент: {PatientName} (ID: {PatientId})\n" +
            "  - Appointment: {AppointmentId} (дата: {Date})\n" +
            "  - Encounter: {EncounterId}\n" +
            "  - Документ: '{DocumentTitle}' (ID: {DocumentId}) - ПОДПИСАН\n" +
            "  - Тест: Попробуйте отменить Appointment через API\n" +
            "  - Ожидаемый результат: BusinessRuleException - 'Нельзя отменить прием с подписанными документами'",
            $"{patient.LastName} {patient.FirstName}", patient.Id,
            appointment.Id, appointment.ScheduledDateTime.ToString("dd.MM.yyyy"),
            encounter.Id, document.Title, document.Id);
    }

    #endregion

    #region Сценарий В: Fuzzy Matching

    /// <summary>
    /// Сценарий В: "Fuzzy Matching" (Дубликаты)
    /// Создает пациента "Иванов Иван Иванович" с ДР 01.01.1980.
    /// При импорте данных "Иванов Иван" с ДР 01.01.1980 система должна предложить слияние.
    /// </summary>
    public async Task SeedFuzzyMatchingScenarioAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Создание сценария В: Fuzzy Matching...");

        // 1. Создаем пациента "Иванов Иван Иванович"
        var existingPatient = await FindOrCreatePatientAsync(
            "Иванов",
            "Иван",
            "Иванович",
            new DateTime(1980, 1, 1),
            "345-678-901 23",
            cancellationToken);

        // Добавляем дополнительные данные для реалистичности
        existingPatient.Phone = "+7 (999) 123-45-67";
        existingPatient.Email = "ivan.ivanov@example.com";
        existingPatient.Address = "г. Москва, ул. Тестовая, д. 1, кв. 10";

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "✅ Сценарий В создан:\n" +
            "  - Существующий пациент: {PatientName} (ID: {PatientId})\n" +
            "  - Дата рождения: {DateOfBirth:dd.MM.yyyy}\n" +
            "  - СНИЛС: {SNILS}\n" +
            "  - Тест: Импортируйте данные:\n" +
            "      - ФИО: 'Иванов Иван' (без отчества)\n" +
            "      - ДР: 01.01.1980\n" +
            "  - Ожидаемый результат: Система найдет дубликат с высоким score и предложит слияние",
            $"{existingPatient.LastName} {existingPatient.FirstName} {existingPatient.MiddleName}",
            existingPatient.Id,
            existingPatient.DateOfBirth,
            existingPatient.SNILS);
    }

    #endregion

    #region Вспомогательные методы

    private async Task<Drug> FindOrCreateDrugAsync(
        string name,
        string? internationalName = null,
        string? drugClass = null,
        CancellationToken cancellationToken = default)
    {
        var drug = await _context.Drugs
            .FirstOrDefaultAsync(d => d.Name == name && d.IsActive && !d.IsDeleted, cancellationToken);

        if (drug == null)
        {
            drug = new Drug
            {
                Name = name,
                InternationalName = internationalName,
                DrugClass = drugClass,
                IsActive = true,
                IsPrescriptionRequired = true
            };

            _context.Drugs.Add(drug);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return drug;
    }

    private async Task<Patient> FindOrCreatePatientAsync(
        string lastName,
        string firstName,
        string? middleName = null,
        DateTime? dateOfBirth = null,
        string? snils = null,
        CancellationToken cancellationToken = default)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p =>
                p.LastName == lastName &&
                p.FirstName == firstName &&
                (middleName == null || p.MiddleName == middleName) &&
                (dateOfBirth == null || p.DateOfBirth.Date == dateOfBirth.Value.Date) &&
                !p.IsDeleted,
                cancellationToken);

        if (patient == null)
        {
            patient = new Patient
            {
                LastName = lastName,
                FirstName = firstName,
                MiddleName = middleName,
                DateOfBirth = dateOfBirth ?? new DateTime(1980, 1, 1),
                Gender = Gender.Male,
                SNILS = snils,
                Phone = "+7 (999) 000-00-00",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}@test.local"
            };

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return patient;
    }

    private async Task<Staff> FindOrCreateDoctorAsync(
        string lastName,
        string firstName,
        string? middleName = null,
        string position = "Врач-терапевт",
        CancellationToken cancellationToken = default)
    {
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s =>
                s.LastName == lastName &&
                s.FirstName == firstName &&
                (middleName == null || s.MiddleName == middleName) &&
                !s.IsDeleted,
                cancellationToken);

        if (staff == null)
        {
            staff = new Staff
            {
                LastName = lastName,
                FirstName = firstName,
                MiddleName = middleName,
                DateOfBirth = new DateTime(1975, 1, 1),
                Gender = Gender.Male,
                Position = position,
                Specialization = "Терапия",
                HireDate = DateTime.UtcNow.AddYears(-5),
                IsActive = true,
                Phone = "+7 (999) 111-22-33",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}@rehabcenter.local"
            };

            _context.Staff.Add(staff);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return staff;
    }

    #endregion
}

