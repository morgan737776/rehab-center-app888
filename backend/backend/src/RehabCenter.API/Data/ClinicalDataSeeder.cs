using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;
using IReportGenerationService = RehabCenter.Application.Services.IReportGenerationService;

namespace RehabCenter.API.Data;

/// <summary>
/// Seeder для создания реалистичных клинических данных V4.0
/// Сценарий: "Инсульт и реабилитация" - полный цикл от поступления до выписки
/// </summary>
public class ClinicalDataSeeder
{
    private readonly RehabCenterDbContext _context;
    private readonly IObservationsService _observationsService;
    private readonly IScalesService _scalesService;
    private readonly IDocumentTemplateService _documentTemplateService;
    private readonly RehabCenter.Application.Services.IReportGenerationService _reportGenerationService;
    private readonly ILogger<ClinicalDataSeeder> _logger;

    public ClinicalDataSeeder(
        RehabCenterDbContext context,
        IObservationsService observationsService,
        IScalesService scalesService,
        IDocumentTemplateService documentTemplateService,
        RehabCenter.Application.Services.IReportGenerationService reportGenerationService,
        ILogger<ClinicalDataSeeder> logger)
    {
        _context = context;
        _observationsService = observationsService;
        _scalesService = scalesService;
        _documentTemplateService = documentTemplateService;
        _reportGenerationService = reportGenerationService;
        _logger = logger;
    }

    /// <summary>
    /// Создать полный сценарий "Инсульт и реабилитация"
    /// </summary>
    public async Task SeedStrokeRehabilitationScenarioAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Начало создания сценария 'Инсульт и реабилитация'...");

        var today = DateTime.UtcNow;
        var admissionDate = today.AddDays(-14);
        var day3 = today.AddDays(-11);
        var day7 = today.AddDays(-7);
        var day10 = today.AddDays(-4);

        // 1. Создать или найти пациента
        var patient = await FindOrCreatePatientAsync(
            fullName: "Смирнов Алексей Петрович",
            dateOfBirth: new DateTime(1966, 3, 15), // 58 лет
            snils: "123-456-789 02",
            cancellationToken);

        // 2. Создать или найти врача
        var doctor = await FindOrCreateStaffAsync(
            fullName: "Иванова Мария Сергеевна",
            position: "Врач-невролог",
            cancellationToken);

        // 3. Создать Encounter
        var encounter = await FindOrCreateEncounterAsync(
            patientId: patient.Id,
            staffId: doctor.Id,
            startTime: admissionDate,
            endTime: today,
            cancellationToken);

        // 4. Добавить диагноз
        await AddDiagnosisAsync(encounter.Id, doctor.Id, cancellationToken);

        // 5. Day 1: Входящая оценка
        await SeedAdmissionAssessmentAsync(encounter.Id, doctor.Id, admissionDate, cancellationToken);

        // 6. Day 3, 7, 10: Динамика (SOAP, витальные, orders)
        await SeedProgressDay3Async(encounter.Id, doctor.Id, day3, cancellationToken);
        await SeedProgressDay7Async(encounter.Id, doctor.Id, day7, cancellationToken);
        await SeedProgressDay10Async(encounter.Id, doctor.Id, day10, cancellationToken);

        // 7. Day 14: Исходящая оценка
        await SeedDischargeAssessmentAsync(encounter.Id, doctor.Id, today, cancellationToken);

        // 8. Создать клинические назначения
        await SeedClinicalOrdersAsync(encounter.Id, doctor.Id, cancellationToken);

        // 9. Сгенерировать выписной эпикриз
        await GenerateDischargeSummaryAsync(encounter.Id, cancellationToken);

        _logger.LogInformation("Сценарий 'Инсульт и реабилитация' успешно создан! Encounter ID: {EncounterId}", encounter.Id);
    }

    #region Вспомогательные методы

    private async Task<Patient> FindOrCreatePatientAsync(
        string fullName,
        DateTime dateOfBirth,
        string snils,
        CancellationToken cancellationToken)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.SNILS == snils && !p.IsDeleted, cancellationToken);

        if (patient == null)
        {
            var nameParts = fullName.Split(' ');
            patient = new Patient
            {
                Id = Guid.NewGuid(),
                LastName = nameParts.Length > 0 ? nameParts[0] : "",
                FirstName = nameParts.Length > 1 ? nameParts[1] : "",
                MiddleName = nameParts.Length > 2 ? nameParts[2] : "",
                DateOfBirth = dateOfBirth,
                Gender = Gender.Male,
                SNILS = snils,
                Address = "г. Москва, ул. Ленина, д. 10, кв. 25",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Patients.Add(patient);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Создан пациент: {FullName}", fullName);
        }

        return patient;
    }

    private async Task<Staff> FindOrCreateStaffAsync(
        string fullName,
        string position,
        CancellationToken cancellationToken)
    {
        var nameParts = fullName.Split(' ');
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.FirstName == nameParts[1] && 
                                     s.LastName == nameParts[0] && 
                                     !s.IsDeleted, cancellationToken);

        if (staff == null)
        {
            // Создать пользователя
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = $"doctor_{nameParts[1].ToLower()}",
                Email = $"doctor.{nameParts[1].ToLower()}@rehabcenter.ru",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);

            staff = new Staff
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                LastName = nameParts[0],
                FirstName = nameParts[1],
                MiddleName = nameParts.Length > 2 ? nameParts[2] : null,
                Position = position,
                Specialization = "Неврология",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Staff.Add(staff);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Создан врач: {FullName}", fullName);
        }

        return staff;
    }

    private async Task<Encounter> FindOrCreateEncounterAsync(
        Guid patientId,
        Guid staffId,
        DateTime startTime,
        DateTime endTime,
        CancellationToken cancellationToken)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.PatientId == patientId && 
                                     e.StartTime.Date == startTime.Date && 
                                     !e.IsDeleted, cancellationToken);

        if (encounter == null)
        {
            encounter = new Encounter
            {
                Id = Guid.NewGuid(),
                PatientId = patientId,
                StaffId = staffId,
                StartTime = startTime,
                EndTime = endTime,
                Status = EncounterStatus.InProgress,
                Type = EncounterType.Hospitalization,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Encounters.Add(encounter);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Создан Encounter: {EncounterId}", encounter.Id);
        }

        return encounter;
    }

    private async Task AddDiagnosisAsync(
        Guid encounterId,
        Guid staffId,
        CancellationToken cancellationToken)
    {
        var existingDiagnosis = await _context.EncounterDiagnoses
            .FirstOrDefaultAsync(d => d.EncounterId == encounterId && !d.IsDeleted, cancellationToken);

        if (existingDiagnosis == null)
        {
            var diagnosis = new EncounterDiagnosis
            {
                Id = Guid.NewGuid(),
                EncounterId = encounterId,
                ICD10Code = "I63.5",
                Description = "Инфаркт мозга (Ишемический инсульт) в бассейне средней мозговой артерии",
                Type = DiagnosisType.Main,
                Status = DiagnosisStatus.Confirmed,
                IsPrimary = true,
                DiagnosedDate = DateTime.UtcNow.AddDays(-14),
                DiagnosedByStaffId = staffId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.EncounterDiagnoses.Add(diagnosis);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Добавлен диагноз I63.5 для Encounter {EncounterId}", encounterId);
        }
    }

    #endregion

    #region Day 1: Входящая оценка

    private async Task SeedAdmissionAssessmentAsync(
        Guid encounterId,
        Guid staffId,
        DateTime assessmentDate,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Создание входящей оценки (Day 1)...");

        // Initial Assessment
        var initialAssessment = new Dictionary<string, object>
        {
            ["chiefComplaint"] = "Слабость в правой руке, нарушение речи",
            ["historyOfPresentIllness"] = "Пациент поступил в отделение реабилитации после перенесенного ишемического инсульта. Острое начало 14 дней назад. Госпитализирован в неврологическое отделение, проведено лечение. Состояние стабилизировалось.",
            ["pastMedicalHistory"] = "Артериальная гипертензия, ИБС",
            ["allergies"] = new List<string> { "Пенициллин" },
            ["currentMedications"] = new List<string> { "Эналаприл 10 мг", "Аспирин 100 мг" },
            ["physicalExamination"] = new Dictionary<string, object>
            {
                ["generalAppearance"] = "Состояние средней тяжести, сознание ясное",
                ["neurological"] = "Правосторонний гемипарез, моторная афазия",
                ["vitalSigns"] = new Dictionary<string, object>
                {
                    ["bloodPressureSystolic"] = 150,
                    ["bloodPressureDiastolic"] = 90,
                    ["heartRate"] = 88
                }
            }
        };

        await _documentTemplateService.SaveInitialAssessmentAsync(
            encounterId,
            initialAssessment,
            staffId,
            assessmentDate,
            cancellationToken);

        // Витальные показатели
        var vitalsDay1 = new VitalsDto
        {
            Temperature = 36.6m,
            BloodPressureSystolic = 150,
            BloodPressureDiastolic = 90,
            HeartRate = 88,
            RespiratoryRate = 18,
            SpO2 = 96,
            Weight = 82.5m,
            Height = 175,
            Notes = "АД повышенное, требует контроля"
        };

        await _observationsService.RecordVitalsAsync(
            encounterId,
            vitalsDay1,
            staffId,
            cancellationToken);

        // Шкала Barthel (45 баллов - Тяжелая зависимость)
        var barthelAnswersDay1 = new Dictionary<string, object>
        {
            ["feeding"] = 5,      // Нужна помощь
            ["bathing"] = 0,      // Полная зависимость
            ["grooming"] = 0,     // Полная зависимость
            ["dressing"] = 5,     // Нужна помощь
            ["bowels"] = 5,       // Нужна помощь
            ["bladder"] = 5,      // Нужна помощь
            ["toilet"] = 5,       // Нужна помощь
            ["transfers"] = 5,    // Нужна помощь
            ["mobility"] = 5,     // Нужна помощь
            ["stairs"] = 5        // Нужна помощь
        };

        await _scalesService.SaveAssessmentAsync(
            encounterId,
            "Barthel",
            barthelAnswersDay1,
            staffId,
            assessmentDate,
            "Входящая оценка: Тяжелая зависимость от посторонней помощи",
            cancellationToken);

        // Шкала Rankin (4 - Выраженное нарушение)
        var rankinAnswersDay1 = new Dictionary<string, object>
        {
            ["score"] = 4,
            ["description"] = "Умеренно выраженное нарушение: не может ходить без помощи, не может обслуживать себя без помощи"
        };

        await _scalesService.SaveAssessmentAsync(
            encounterId,
            "Rankin",
            rankinAnswersDay1,
            staffId,
            assessmentDate,
            "Входящая оценка: Выраженное нарушение",
            cancellationToken);

        // Шкала Rivermead (3 балла)
        var rivermeadAnswersDay1 = new Dictionary<string, object>
        {
            ["turningOver"] = 0,
            ["lyingToSitting"] = 1,
            ["sittingBalance"] = 1,
            ["sittingToStanding"] = 0,
            ["standing"] = 0,
            ["transfer"] = 0,
            ["walkingInside"] = 0,
            ["stairs"] = 0,
            ["outside"] = 0,
            ["running"] = 0,
            ["totalScore"] = 3
        };

        await _scalesService.SaveAssessmentAsync(
            encounterId,
            "Rivermead",
            rivermeadAnswersDay1,
            staffId,
            assessmentDate,
            "Входящая оценка: Низкая мобильность",
            cancellationToken);

        _logger.LogInformation("Входящая оценка (Day 1) создана");
    }

    #endregion

    #region Day 3, 7, 10: Динамика

    private async Task SeedProgressDay3Async(
        Guid encounterId,
        Guid staffId,
        DateTime day3,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Создание данных Day 3...");

        // SOAP Note Day 3
        var soapDay3 = new SoapNoteDto
        {
            Subjective = new SoapSubjectiveDto
            {
                Complaints = "Сохраняется слабость в правой руке, речь улучшается",
                HistoryOfPresentIllness = "Пациент отмечает улучшение речи, может произносить отдельные слова"
            },
            Objective = new SoapObjectiveDto
            {
                VitalSigns = new VitalsDto
                {
                    Temperature = 36.5m,
                    BloodPressureSystolic = 145,
                    BloodPressureDiastolic = 88,
                    HeartRate = 82
                },
                PhysicalExamination = new PhysicalExaminationDto
                {
                    Neurological = "Правосторонний гемипарез сохраняется, но отмечается улучшение тонуса. Речь: может произносить простые слова."
                }
            },
            Assessment = new SoapAssessmentDto
            {
                ClinicalImpression = "Положительная динамика. Улучшение речи, стабилизация АД"
            },
            Plan = new SoapPlanDto
            {
                Medications = new List<MedicationPlanDto>
                {
                    new MedicationPlanDto
                    {
                        DrugName = "Цераксон",
                        Dose = "1000 мг",
                        Frequency = "2x/day",
                        Route = "IV"
                    }
                },
                Procedures = new List<ProcedurePlanDto>
                {
                    new ProcedurePlanDto
                    {
                        ServiceName = "Пассивная гимнастика",
                        Frequency = "Ежедневно",
                        Duration = "30 минут"
                    }
                },
                Recommendations = new List<string>
                {
                    "Продолжить медикаментозную терапию",
                    "Начать пассивную гимнастику"
                }
            }
        };

        await _documentTemplateService.SaveSoapNoteAsync(
            encounterId,
            soapDay3,
            staffId,
            day3,
            cancellationToken);

        // Витальные Day 3
        var vitalsDay3 = new VitalsDto
        {
            Temperature = 36.5m,
            BloodPressureSystolic = 145,
            BloodPressureDiastolic = 88,
            HeartRate = 82,
            RespiratoryRate = 18,
            SpO2 = 97,
            Notes = "АД постепенно нормализуется"
        };

        await _observationsService.RecordVitalsAsync(
            encounterId,
            vitalsDay3,
            staffId,
            cancellationToken);

        _logger.LogInformation("Данные Day 3 созданы");
    }

    private async Task SeedProgressDay7Async(
        Guid encounterId,
        Guid staffId,
        DateTime day7,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Создание данных Day 7...");

        // SOAP Note Day 7
        var soapDay7 = new SoapNoteDto
        {
            Subjective = new SoapSubjectiveDto
            {
                Complaints = "Начал вставать с помощью, речь продолжает улучшаться",
                HistoryOfPresentIllness = "Пациент отмечает улучшение мобильности, может вставать с помощью персонала"
            },
            Objective = new SoapObjectiveDto
            {
                VitalSigns = new VitalsDto
                {
                    Temperature = 36.6m,
                    BloodPressureSystolic = 140,
                    BloodPressureDiastolic = 85,
                    HeartRate = 78
                },
                PhysicalExamination = new PhysicalExaminationDto
                {
                    Neurological = "Улучшение мышечного тонуса. Может вставать с помощью. Речь: фразовая речь восстановлена частично."
                }
            },
            Assessment = new SoapAssessmentDto
            {
                ClinicalImpression = "Стабильная положительная динамика. Улучшение мобильности и речи"
            },
            Plan = new SoapPlanDto
            {
                Procedures = new List<ProcedurePlanDto>
                {
                    new ProcedurePlanDto
                    {
                        ServiceName = "Активная гимнастика",
                        Frequency = "Ежедневно",
                        Duration = "30 минут"
                    },
                    new ProcedurePlanDto
                    {
                        ServiceName = "Массаж паретичных конечностей",
                        Frequency = "Через день",
                        Duration = "20 минут"
                    }
                }
            }
        };

        await _documentTemplateService.SaveSoapNoteAsync(
            encounterId,
            soapDay7,
            staffId,
            day7,
            cancellationToken);

        // Витальные Day 7
        var vitalsDay7 = new VitalsDto
        {
            Temperature = 36.6m,
            BloodPressureSystolic = 140,
            BloodPressureDiastolic = 85,
            HeartRate = 78,
            RespiratoryRate = 18,
            SpO2 = 98,
            Notes = "АД в пределах нормы"
        };

        await _observationsService.RecordVitalsAsync(
            encounterId,
            vitalsDay7,
            staffId,
            cancellationToken);

        _logger.LogInformation("Данные Day 7 созданы");
    }

    private async Task SeedProgressDay10Async(
        Guid encounterId,
        Guid staffId,
        DateTime day10,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Создание данных Day 10...");

        // SOAP Note Day 10
        var soapDay10 = new SoapNoteDto
        {
            Subjective = new SoapSubjectiveDto
            {
                Complaints = "Самостоятельно передвигается с опорой, речь значительно улучшилась",
                HistoryOfPresentIllness = "Пациент отмечает значительное улучшение. Может самостоятельно передвигаться с тростью"
            },
            Objective = new SoapObjectiveDto
            {
                VitalSigns = new VitalsDto
                {
                    Temperature = 36.6m,
                    BloodPressureSystolic = 135,
                    BloodPressureDiastolic = 80,
                    HeartRate = 75
                },
                PhysicalExamination = new PhysicalExaminationDto
                {
                    Neurological = "Значительное улучшение. Может передвигаться с тростью. Речь: восстановлена на 80%."
                }
            },
            Assessment = new SoapAssessmentDto
            {
                ClinicalImpression = "Отличная динамика. Пациент готовится к выписке"
            },
            Plan = new SoapPlanDto
            {
                Recommendations = new List<string>
                {
                    "Продолжить реабилитацию в амбулаторных условиях",
                    "Контроль АД",
                    "ЛФК 3 раза в неделю"
                }
            }
        };

        await _documentTemplateService.SaveSoapNoteAsync(
            encounterId,
            soapDay10,
            staffId,
            day10,
            cancellationToken);

        // Витальные Day 10
        var vitalsDay10 = new VitalsDto
        {
            Temperature = 36.6m,
            BloodPressureSystolic = 135,
            BloodPressureDiastolic = 80,
            HeartRate = 75,
            RespiratoryRate = 18,
            SpO2 = 98,
            Notes = "Все показатели в норме"
        };

        await _observationsService.RecordVitalsAsync(
            encounterId,
            vitalsDay10,
            staffId,
            cancellationToken);

        _logger.LogInformation("Данные Day 10 созданы");
    }

    #endregion

    #region Day 14: Исходящая оценка

    private async Task SeedDischargeAssessmentAsync(
        Guid encounterId,
        Guid staffId,
        DateTime assessmentDate,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Создание исходящей оценки (Day 14)...");

        // Витальные Day 14
        var vitalsDay14 = new VitalsDto
        {
            Temperature = 36.6m,
            BloodPressureSystolic = 130,
            BloodPressureDiastolic = 80,
            HeartRate = 72,
            RespiratoryRate = 18,
            SpO2 = 98,
            Weight = 81.0m,
            Notes = "Все показатели стабильны, в пределах нормы"
        };

        await _observationsService.RecordVitalsAsync(
            encounterId,
            vitalsDay14,
            staffId,
            cancellationToken);

        // Шкала Barthel (85 баллов - Легкая зависимость)
        var barthelAnswersDay14 = new Dictionary<string, object>
        {
            ["feeding"] = 10,     // Независим
            ["bathing"] = 5,       // Нужна помощь
            ["grooming"] = 5,     // Нужна помощь
            ["dressing"] = 10,    // Независим
            ["bowels"] = 10,      // Независим
            ["bladder"] = 10,     // Независим
            ["toilet"] = 10,      // Независим
            ["transfers"] = 10,   // Независим
            ["mobility"] = 10,    // Независим
            ["stairs"] = 5        // Нужна помощь
        };

        await _scalesService.SaveAssessmentAsync(
            encounterId,
            "Barthel",
            barthelAnswersDay14,
            staffId,
            assessmentDate,
            "Исходящая оценка: Легкая зависимость. Значительное улучшение!",
            cancellationToken);

        // Шкала Rankin (2 - Легкое нарушение)
        var rankinAnswersDay14 = new Dictionary<string, object>
        {
            ["score"] = 2,
            ["description"] = "Легкое нарушение: может обслуживать себя без помощи, но не может выполнять все прежние обязанности"
        };

        await _scalesService.SaveAssessmentAsync(
            encounterId,
            "Rankin",
            rankinAnswersDay14,
            staffId,
            assessmentDate,
            "Исходящая оценка: Легкое нарушение. Отличная динамика!",
            cancellationToken);

        // Шкала Rivermead (9 баллов)
        var rivermeadAnswersDay14 = new Dictionary<string, object>
        {
            ["turningOver"] = 1,
            ["lyingToSitting"] = 1,
            ["sittingBalance"] = 1,
            ["sittingToStanding"] = 1,
            ["standing"] = 1,
            ["transfer"] = 1,
            ["walkingInside"] = 1,
            ["stairs"] = 1,
            ["outside"] = 0,
            ["running"] = 0,
            ["totalScore"] = 9
        };

        await _scalesService.SaveAssessmentAsync(
            encounterId,
            "Rivermead",
            rivermeadAnswersDay14,
            staffId,
            assessmentDate,
            "Исходящая оценка: Улучшение мобильности",
            cancellationToken);

        _logger.LogInformation("Исходящая оценка (Day 14) создана");
    }

    #endregion

    #region Клинические назначения

    private async Task SeedClinicalOrdersAsync(
        Guid encounterId,
        Guid staffId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Создание клинических назначений...");

        // Найти или создать лекарства
        var aspirin = await FindOrCreateDrugAsync("Аспирин Кардио", cancellationToken);
        var ceraxon = await FindOrCreateDrugAsync("Цераксон", cancellationToken);

        // Найти или создать услуги
        var lfkPassive = await FindOrCreateServiceAsync("Пассивная гимнастика", "ЛФК", cancellationToken);
        var lfkActive = await FindOrCreateServiceAsync("Активная гимнастика", "ЛФК", cancellationToken);
        var massage = await FindOrCreateServiceAsync("Массаж паретичных конечностей", "Массаж", cancellationToken);

        // Медикаменты
        var aspirinOrder = new ClinicalOrder
        {
            Id = Guid.NewGuid(),
            EncounterId = encounterId,
            Type = OrderType.Medication,
            DrugId = aspirin.Id,
            StaffId = staffId,
            StartDate = DateTime.UtcNow.AddDays(-14),
            EndDate = DateTime.UtcNow.AddDays(30),
            Status = OrderStatus.InProgress,
            Details = JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["dose"] = "100 мг",
                ["frequency"] = "1x/day",
                ["route"] = "oral",
                ["duration"] = "30 дней",
                ["instructions"] = "После еды"
            }),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        var ceraxonOrder = new ClinicalOrder
        {
            Id = Guid.NewGuid(),
            EncounterId = encounterId,
            Type = OrderType.Medication,
            DrugId = ceraxon.Id,
            StaffId = staffId,
            StartDate = DateTime.UtcNow.AddDays(-14),
            EndDate = DateTime.UtcNow.AddDays(-7),
            Status = OrderStatus.Completed,
            Details = JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["dose"] = "1000 мг",
                ["frequency"] = "2x/day",
                ["route"] = "IV",
                ["duration"] = "7 дней"
            }),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        // ЛФК
        var lfkPassiveOrder = new ClinicalOrder
        {
            Id = Guid.NewGuid(),
            EncounterId = encounterId,
            Type = OrderType.Procedure,
            ServiceId = lfkPassive.Id,
            StaffId = staffId,
            StartDate = DateTime.UtcNow.AddDays(-11),
            EndDate = DateTime.UtcNow.AddDays(-7),
            Status = OrderStatus.Completed,
            Details = JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["zone"] = "upper_limb",
                ["intensity"] = "low",
                ["goal"] = "prevent_contractures",
                ["frequency"] = "Ежедневно",
                ["duration"] = "30 минут"
            }),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        var lfkActiveOrder = new ClinicalOrder
        {
            Id = Guid.NewGuid(),
            EncounterId = encounterId,
            Type = OrderType.Procedure,
            ServiceId = lfkActive.Id,
            StaffId = staffId,
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow,
            Status = OrderStatus.InProgress,
            Details = JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["zone"] = "upper_limb",
                ["intensity"] = "moderate",
                ["goal"] = "increase_ROM",
                ["frequency"] = "Ежедневно",
                ["duration"] = "30 минут"
            }),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        // Массаж
        var massageOrder = new ClinicalOrder
        {
            Id = Guid.NewGuid(),
            EncounterId = encounterId,
            Type = OrderType.Procedure,
            ServiceId = massage.Id,
            StaffId = staffId,
            StartDate = DateTime.UtcNow.AddDays(-7),
            EndDate = DateTime.UtcNow,
            Status = OrderStatus.InProgress,
            Details = JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["zone"] = "upper_limb",
                ["intensity"] = "moderate",
                ["frequency"] = "Через день",
                ["duration"] = "20 минут"
            }),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        _context.ClinicalOrders.AddRange(aspirinOrder, ceraxonOrder, lfkPassiveOrder, lfkActiveOrder, massageOrder);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Клинические назначения созданы");
    }

    private async Task<Drug> FindOrCreateDrugAsync(string name, CancellationToken cancellationToken)
    {
        var drug = await _context.Drugs
            .FirstOrDefaultAsync(d => d.Name == name && !d.IsDeleted, cancellationToken);

        if (drug == null)
        {
            drug = new Drug
            {
                Id = Guid.NewGuid(),
                Name = name,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Drugs.Add(drug);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return drug;
    }

    private async Task<Service> FindOrCreateServiceAsync(string name, string category, CancellationToken cancellationToken)
    {
        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Name == name && !s.IsDeleted, cancellationToken);

        if (service == null)
        {
            // Преобразуем строковую категорию в enum
            var categoryEnum = RehabCenter.Core.Enums.ServiceCategory.Procedure; // Default
            if (Enum.TryParse<RehabCenter.Core.Enums.ServiceCategory>(category, true, out var parsedCategory))
            {
                categoryEnum = parsedCategory;
            }
            else
            {
                // Маппинг строковых значений на enum (используем только существующие значения)
                categoryEnum = category.ToLower() switch
                {
                    "консультация" or "consultation" => RehabCenter.Core.Enums.ServiceCategory.Consultation,
                    "процедура" or "procedure" => RehabCenter.Core.Enums.ServiceCategory.Procedure,
                    "диагностика" or "diagnostics" => RehabCenter.Core.Enums.ServiceCategory.Diagnostics,
                    "реабилитация" or "rehab" or "лфк" or "массаж" or "massage" or "физиотерапия" or "physiotherapy" or "логопедия" or "speech therapy" => RehabCenter.Core.Enums.ServiceCategory.Rehab,
                    _ => RehabCenter.Core.Enums.ServiceCategory.Procedure
                };
            }

            service = new Service
            {
                Id = Guid.NewGuid(),
                Name = name,
                Category = categoryEnum,
                Code = $"AUTO_{Guid.NewGuid().ToString("N").Substring(0, 8).ToUpper()}",
                DurationMinutes = 30,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return service;
    }

    #endregion

    #region Генерация выписного эпикриза

    private async Task GenerateDischargeSummaryAsync(
        Guid encounterId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Генерация выписного эпикриза...");

        try
        {
            var summary = await _reportGenerationService.GenerateDischargeSummaryAsync(
                encounterId,
                cancellationToken);

            // Сохранить как черновик документа
            var encounter = await _context.Encounters
                .Include(e => e.Patient)
                .Include(e => e.Staff)
                .FirstOrDefaultAsync(e => e.Id == encounterId, cancellationToken);

            if (encounter != null && encounter.StaffId.HasValue)
            {
                var patientFullName = $"{encounter.Patient.LastName} {encounter.Patient.FirstName} {encounter.Patient.MiddleName}".Trim();
                var staffId = encounter.StaffId.Value;
                var document = new ClinicalDocument
                {
                    Id = Guid.NewGuid(),
                    EncounterId = encounterId,
                    StaffId = staffId,
                    DocumentType = ClinicalDocumentType.DischargeSummary,
                    TemplateType = "DischargeSummary",
                    Title = $"Выписной эпикриз для {patientFullName}",
                    ExaminationDate = encounter.EndTime ?? DateTime.UtcNow,
                    TextContent = summary.Content,
                    StructuredData = JsonSerializer.Serialize(new { Content = summary.Content, Data = summary.Data }),
                    CreatedByStaffId = staffId,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                _context.ClinicalDocuments.Add(document);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Выписной эпикриз создан как черновик. Document ID: {DocumentId}", document.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при генерации выписного эпикриза");
        }
    }

    #endregion
}

