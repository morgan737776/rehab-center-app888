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
/// Seeder для создания тестовых умных осмотров на существующих пациентах
/// </summary>
public class SmartAssessmentsSeeder
{
    private readonly RehabCenterDbContext _context;
    private readonly IClinicalDocumentService _documentService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<SmartAssessmentsSeeder> _logger;
    private readonly Random _random = new Random();

    public SmartAssessmentsSeeder(
        RehabCenterDbContext context,
        IClinicalDocumentService documentService,
        UserManager<ApplicationUser> userManager,
        ILogger<SmartAssessmentsSeeder> logger)
    {
        _context = context;
        _documentService = documentService;
        _userManager = userManager;
        _logger = logger;
    }

    /// <summary>
    /// Создать тестовые умные осмотры на существующих пациентах
    /// </summary>
    public async Task SeedTestAssessmentsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Начало создания тестовых умных осмотров...");

        // 1. Получаем существующих пациентов
        var patients = await _context.Patients
            .Where(p => !p.IsDeleted)
            .Take(10) // Берем первых 10 пациентов
            .ToListAsync(cancellationToken);

        if (patients.Count == 0)
        {
            _logger.LogWarning("Не найдено пациентов для создания тестовых осмотров");
            return;
        }

        // 2. Получаем шаблоны
        var templates = await _context.DocTemplates
            .Where(t => !t.IsDeleted && t.IsActive)
            .ToListAsync(cancellationToken);

        if (templates.Count == 0)
        {
            _logger.LogWarning("Не найдено шаблонов умных осмотров");
            return;
        }

        // 3. Получаем существующих врачей/специалистов
        var staff = await _context.Staff
            .Where(s => !s.IsDeleted && s.IsActive)
            .Take(5)
            .ToListAsync(cancellationToken);

        if (staff.Count == 0)
        {
            _logger.LogWarning("Не найдено персонала для создания тестовых осмотров");
            return;
        }

        int createdCount = 0;

        foreach (var patient in patients)
        {
            try
            {
                // Создаем или находим Encounter для пациента
                var encounter = await FindOrCreateEncounterAsync(
                    patient.Id,
                    staff[_random.Next(staff.Count)].Id,
                    cancellationToken);

                // Создаем 1-3 осмотра для каждого пациента
                var assessmentsCount = _random.Next(1, 4);
                
                for (int i = 0; i < assessmentsCount; i++)
                {
                    // Выбираем случайный шаблон
                    var template = templates[_random.Next(templates.Count)];
                    
                    // Выбираем случайного специалиста
                    var selectedStaff = staff[_random.Next(staff.Count)];

                    // Генерируем данные для осмотра
                    var structuredData = GenerateStructuredData(template);

                    // Создаем документ через сервис
                    try
                    {
                        // Получаем UserId для Staff
                        var userId = selectedStaff.UserId;
                        if (!userId.HasValue)
                        {
                            // Если у Staff нет UserId, ищем первого активного пользователя
                            var user = await _userManager.Users
                                .Where(u => u.IsActive)
                                .FirstOrDefaultAsync(cancellationToken);
                            
                            if (user == null)
                            {
                                _logger.LogWarning("Не найден активный пользователь для создания документа");
                                continue;
                            }
                            
                            userId = user.Id; // user.Id уже является Guid
                        }

                        var document = await _documentService.CreateFromTemplateAsync(
                            template.Id,
                            encounter.Id,
                            JsonSerializer.Serialize(structuredData),
                            null, // Без вложений
                            userId.Value,
                            cancellationToken);

                        createdCount++;
                        _logger.LogInformation(
                            "Создан умный осмотр: {TemplateTitle} для пациента {PatientName} (Encounter: {EncounterId}, Document: {DocumentId})",
                            template.Title,
                            $"{patient.LastName} {patient.FirstName}",
                            encounter.Id,
                            document.Id);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка при создании документа из шаблона {TemplateId} для Encounter {EncounterId}",
                            template.Id, encounter.Id);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании осмотров для пациента {PatientId}", patient.Id);
            }
        }

        _logger.LogInformation("✅ Создано {Count} тестовых умных осмотров", createdCount);
    }

    private async Task<Encounter> FindOrCreateEncounterAsync(
        Guid patientId,
        Guid staffId,
        CancellationToken cancellationToken)
    {
        // Ищем существующий активный Encounter
        var existingEncounter = await _context.Encounters
            .Where(e => e.PatientId == patientId && 
                       e.Status != EncounterStatus.Completed && 
                       e.Status != EncounterStatus.Signed &&
                       !e.IsDeleted)
            .OrderByDescending(e => e.StartTime)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingEncounter != null)
        {
            return existingEncounter;
        }

        // Создаем новый Encounter
        var encounter = new Encounter
        {
            Id = Guid.NewGuid(),
            PatientId = patientId,
            StaffId = staffId,
            StartTime = DateTime.UtcNow.AddDays(-_random.Next(0, 7)),
            Status = EncounterStatus.InProgress,
            Class = EncounterClass.Outpatient,
            Type = EncounterType.Visit,
            CreatedAt = DateTime.UtcNow,
            IsDeleted = false
        };

        _context.Encounters.Add(encounter);
        await _context.SaveChangesAsync(cancellationToken);

        return encounter;
    }

    private Dictionary<string, object> GenerateStructuredData(DocTemplate template)
    {
        var data = new Dictionary<string, object>();

        // Генерируем данные в зависимости от типа шаблона
        if (template.Code.StartsWith("LOGO_"))
        {
            data = GenerateLogopedistData(template.VisitStage);
        }
        else if (template.Code.StartsWith("PSYCH_"))
        {
            data = GeneratePsychologistData(template.VisitStage);
        }
        else if (template.Code.StartsWith("REHAB_DOCTOR_"))
        {
            data = GenerateRehabDoctorData(template.VisitStage);
        }
        else if (template.Code.StartsWith("ERGO_"))
        {
            data = GenerateErgotherapistData();
        }

        return data;
    }

    private Dictionary<string, object> GenerateLogopedistData(VisitStage stage)
    {
        var data = new Dictionary<string, object>();

        if (stage == VisitStage.Initial)
        {
            data["anamnesis"] = new Dictionary<string, object>
            {
                ["speechDevelopment"] = new[] { "Нормальное", "Задержка", "Нарушение" }[_random.Next(3)],
                ["firstWords"] = "12 месяцев",
                ["firstPhrases"] = "18 месяцев",
                ["speechDisorders"] = "Дислалия, нарушение звукопроизношения",
                ["previousTherapy"] = "Логопедические занятия в детском саду"
            };

            data["articulatoryApparatus"] = new Dictionary<string, object>
            {
                ["lips"] = new[] { "Норма", "Асимметрия", "Гипертонус" }[_random.Next(3)],
                ["tongue"] = new[] { "Норма", "Укороченная уздечка" }[_random.Next(2)],
                ["teeth"] = "Норма",
                ["palate"] = "Норма",
                ["notes"] = "Артикуляционный аппарат развит в пределах нормы"
            };

            data["swallowing"] = new Dictionary<string, object>
            {
                ["waterTest"] = new[] { "Норма", "Поперхивание" }[_random.Next(2)],
                ["dysphagia"] = _random.Next(2) == 0,
                ["aspirationRisk"] = false,
                ["notes"] = "Глотание не нарушено"
            };

            data["speechComprehension"] = new Dictionary<string, object>
            {
                ["simpleCommands"] = "Выполняет",
                ["complexCommands"] = new[] { "Выполняет", "Частично" }[_random.Next(2)],
                ["questions"] = "Адекватные",
                ["aphasia"] = false,
                ["notes"] = "Понимание речи сохранено"
            };

            data["ownSpeech"] = new Dictionary<string, object>
            {
                ["articulation"] = new[] { "Чистая", "Смазанная" }[_random.Next(2)],
                ["phonemes"] = "Нарушено произношение звуков Р, Л",
                ["vocabulary"] = new[] { "Богатый", "Ограниченный" }[_random.Next(2)],
                ["grammar"] = "Правильная",
                ["fluency"] = "Плавная",
                ["notes"] = "Речь в целом понятна, требуется коррекция звукопроизношения"
            };

            data["conclusion"] = "Дислалия. Нарушение звукопроизношения. Требуется курс логопедических занятий.";
            data["recommendations"] = "Назначен курс логопедических занятий 3 раза в неделю. Упражнения для артикуляционной гимнастики.";
        }
        else if (stage == VisitStage.FollowUp)
        {
            data["currentStatus"] = new Dictionary<string, object>
            {
                ["speechImprovement"] = new[] { "Улучшение", "Без изменений" }[_random.Next(2)],
                ["exercisesPerformed"] = "Артикуляционная гимнастика, упражнения на звуки Р и Л",
                ["compliance"] = "Полное"
            };

            data["articulatoryApparatus"] = new Dictionary<string, object>
            {
                ["changes"] = "Улучшение подвижности языка",
                ["exercises"] = "Артикуляционная гимнастика выполняется регулярно"
            };

            data["speechComprehension"] = new Dictionary<string, object>
            {
                ["improvement"] = "Незначительное",
                ["notes"] = "Понимание речи стабильное"
            };

            data["ownSpeech"] = new Dictionary<string, object>
            {
                ["improvement"] = new[] { "Значительное", "Умеренное" }[_random.Next(2)],
                ["newPhonemes"] = "Звук Р частично освоен",
                ["notes"] = "Отмечается положительная динамика"
            };

            data["conclusion"] = "Отмечается положительная динамика. Продолжать занятия.";
            data["recommendations"] = "Продолжить курс логопедических занятий. Увеличить интенсивность упражнений.";
        }
        else // Discharge
        {
            data["finalAssessment"] = new Dictionary<string, object>
            {
                ["speechStatus"] = new[] { "Значительное улучшение", "Умеренное улучшение" }[_random.Next(2)],
                ["achievedGoals"] = "Улучшено звукопроизношение, расширен словарный запас",
                ["remainingIssues"] = "Незначительные нарушения остаются"
            };

            data["recommendations"] = new Dictionary<string, object>
            {
                ["homeExercises"] = "Продолжать артикуляционную гимнастику дома",
                ["followUp"] = "Контрольный осмотр через 3 месяца",
                ["additionalTherapy"] = "При необходимости - повторный курс"
            };

            data["conclusion"] = "Курс логопедических занятий завершен. Достигнуто значительное улучшение.";
        }
        return data;
    }

    private Dictionary<string, object> GeneratePsychologistData(VisitStage stage)
    {
        var data = new Dictionary<string, object>();

        if (stage == VisitStage.Initial)
        {
            data["complaints"] = new Dictionary<string, object>
            {
                ["mainComplaint"] = "Тревожность, снижение настроения",
                ["additionalComplaints"] = "Нарушение сна, усталость",
                ["duration"] = "2-3 недели"
            };

            data["emotionalStatus"] = new Dictionary<string, object>
            {
                ["mood"] = new[] { "Сниженное", "Подавленное" }[_random.Next(2)],
                ["anxiety"] = new Dictionary<string, object>
                {
                    ["level"] = _random.Next(4, 8),
                    ["description"] = "Умеренная тревожность, беспокойство"
                },
                ["depression"] = new Dictionary<string, object>
                {
                    ["level"] = _random.Next(3, 7),
                    ["symptoms"] = "Снижение настроения, апатия, усталость"
                },
                ["emotionalLability"] = true
            };

            data["cognitiveFunctions"] = new Dictionary<string, object>
            {
                ["memory"] = new Dictionary<string, object>
                {
                    ["shortTerm"] = new[] { "Норма", "Снижена" }[_random.Next(2)],
                    ["longTerm"] = "Норма",
                    ["notes"] = "Память в целом сохранена"
                },
                ["attention"] = new Dictionary<string, object>
                {
                    ["concentration"] = new[] { "Средняя", "Снижена" }[_random.Next(2)],
                    ["distractibility"] = "Средняя",
                    ["notes"] = "Внимание несколько снижено"
                },
                ["thinking"] = "Логичное",
                ["orientation"] = new Dictionary<string, object>
                {
                    ["time"] = true,
                    ["place"] = true,
                    ["person"] = true
                }
            };

            data["suicidalRisk"] = new Dictionary<string, object>
            {
                ["riskLevel"] = "Отсутствует",
                ["suicidalThoughts"] = false,
                ["suicidalPlans"] = false,
                ["previousAttempts"] = false,
                ["notes"] = "Суицидального риска не выявлено"
            };

            data["conclusion"] = "Тревожно-депрессивное расстройство легкой степени. Требуется психотерапевтическая поддержка.";
            data["recommendations"] = "Назначена когнитивно-поведенческая терапия. Рекомендованы техники релаксации.";
        }
        else if (stage == VisitStage.FollowUp)
        {
            data["currentStatus"] = new Dictionary<string, object>
            {
                ["moodChanges"] = new[] { "Улучшение", "Без изменений" }[_random.Next(2)],
                ["therapyCompliance"] = "Полное"
            };

            data["emotionalStatus"] = new Dictionary<string, object>
            {
                ["anxietyLevel"] = _random.Next(2, 5),
                ["depressionLevel"] = _random.Next(2, 5),
                ["notes"] = "Отмечается положительная динамика"
            };

            data["cognitiveFunctions"] = new Dictionary<string, object>
            {
                ["improvement"] = "Незначительное",
                ["notes"] = "Когнитивные функции стабильны"
            };

            data["suicidalRisk"] = new Dictionary<string, object>
            {
                ["riskLevel"] = "Отсутствует",
                ["notes"] = "Риск не выявлен"
            };

            data["conclusion"] = "Отмечается улучшение эмоционального состояния. Продолжать терапию.";
            data["recommendations"] = "Продолжить психотерапевтические сессии. Усилить техники саморегуляции.";
        }
        else // Discharge
        {
            data["finalAssessment"] = new Dictionary<string, object>
            {
                ["emotionalStatus"] = new[] { "Значительное улучшение", "Умеренное улучшение" }[_random.Next(2)],
                ["cognitiveStatus"] = "Нормализовано",
                ["achievedGoals"] = "Снижена тревожность, улучшено настроение, восстановлен сон"
            };

            data["recommendations"] = new Dictionary<string, object>
            {
                ["homeExercises"] = "Продолжать техники релаксации и дыхательные упражнения",
                ["followUp"] = "Контрольный осмотр через месяц",
                ["additionalSupport"] = "При необходимости - повторные сессии"
            };

            data["conclusion"] = "Курс психотерапии завершен успешно. Достигнуто значительное улучшение состояния.";
        }

        return data;
    }

    private Dictionary<string, object> GenerateRehabDoctorData(VisitStage stage)
    {
        var data = new Dictionary<string, object>();

        if (stage == VisitStage.Initial)
        {
            data["complaints"] = new Dictionary<string, object>
            {
                ["mainComplaint"] = "Боль в спине, ограничение движений",
                ["pain"] = new Dictionary<string, object>
                {
                    ["present"] = true,
                    ["location"] = "Поясничный отдел позвоночника",
                    ["intensity"] = _random.Next(5, 8),
                    ["character"] = "Ноющая"
                },
                ["functionalLimitations"] = "Ограничение наклонов, затруднение при ходьбе"
            };

            data["vitalSigns"] = new Dictionary<string, object>
            {
                ["bloodPressureSystolic"] = _random.Next(120, 150),
                ["bloodPressureDiastolic"] = _random.Next(80, 100),
                ["heartRate"] = _random.Next(65, 85),
                ["temperature"] = Math.Round(36.2 + _random.NextDouble() * 0.6, 1),
                ["respiratoryRate"] = _random.Next(16, 20),
                ["spO2"] = _random.Next(96, 100)
            };

            data["neurologicalStatus"] = new Dictionary<string, object>
            {
                ["consciousness"] = "Ясное",
                ["muscleStrength"] = new Dictionary<string, object>
                {
                    ["rightArm"] = _random.Next(4, 6),
                    ["leftArm"] = _random.Next(4, 6),
                    ["rightLeg"] = _random.Next(3, 5),
                    ["leftLeg"] = _random.Next(3, 5)
                },
                ["reflexes"] = "Норма",
                ["sensitivity"] = "Норма",
                ["coordination"] = new[] { "Норма", "Нарушена" }[_random.Next(2)]
            };

            data["orthopedicStatus"] = new Dictionary<string, object>
            {
                ["rangeOfMotion"] = new Dictionary<string, object>
                {
                    ["cervical"] = "Ограничение на 20%",
                    ["thoracic"] = "Норма",
                    ["lumbar"] = "Ограничение на 30%",
                    ["shoulder"] = "Норма",
                    ["elbow"] = "Норма",
                    ["wrist"] = "Норма",
                    ["hip"] = "Ограничение на 15%",
                    ["knee"] = "Норма",
                    ["ankle"] = "Норма"
                },
                ["deformities"] = "Не выявлено",
                ["contractures"] = "Не выявлено"
            };

            data["icfDiagnosis"] = new Dictionary<string, object>
            {
                ["bodyFunctions"] = "b28013 Боль в спине",
                ["bodyStructures"] = "s76001 Структуры позвоночника",
                ["activities"] = "d4104 Наклоны, d450 Ходьба",
                ["participation"] = "d850 Оплачиваемая работа",
                ["environmentalFactors"] = "e1101 Лекарственные препараты"
            };

            data["conclusion"] = "Остеохондроз поясничного отдела позвоночника. Болевой синдром. Ограничение функциональной активности.";
            data["recommendations"] = "Назначена комплексная реабилитация: ЛФК, физиотерапия, массаж. Медикаментозная терапия.";
        }
        else if (stage == VisitStage.FollowUp)
        {
            data["currentStatus"] = new Dictionary<string, object>
            {
                ["functionalImprovement"] = new[] { "Значительное", "Умеренное" }[_random.Next(2)],
                ["painReduction"] = new[] { "Значительное", "Умеренное" }[_random.Next(2)]
            };

            data["vitalSigns"] = new Dictionary<string, object>
            {
                ["bloodPressureSystolic"] = _random.Next(120, 140),
                ["bloodPressureDiastolic"] = _random.Next(75, 90),
                ["heartRate"] = _random.Next(65, 80)
            };

            data["neurologicalStatus"] = new Dictionary<string, object>
            {
                ["muscleStrengthImprovement"] = "Умеренное",
                ["notes"] = "Сила мышц улучшилась"
            };

            data["orthopedicStatus"] = new Dictionary<string, object>
            {
                ["rangeOfMotionImprovement"] = "Умеренное",
                ["notes"] = "Амплитуда движений увеличилась"
            };

            data["conclusion"] = "Отмечается положительная динамика. Продолжать реабилитацию.";
            data["recommendations"] = "Продолжить ЛФК и физиотерапию. Увеличить нагрузку постепенно.";
        }
        else // Discharge
        {
            data["finalAssessment"] = new Dictionary<string, object>
            {
                ["functionalStatus"] = new[] { "Значительное улучшение", "Умеренное улучшение" }[_random.Next(2)],
                ["achievedGoals"] = "Снижен болевой синдром, улучшена подвижность, восстановлена функциональная активность",
                ["remainingIssues"] = "Незначительные ограничения остаются"
            };

            data["recommendations"] = new Dictionary<string, object>
            {
                ["homeExercises"] = "Продолжать ЛФК дома, избегать перегрузок",
                ["followUp"] = "Контрольный осмотр через месяц",
                ["medications"] = "При необходимости - обезболивающие препараты"
            };

            data["conclusion"] = "Курс реабилитации завершен успешно. Достигнуто значительное улучшение функционального состояния.";
        }

        return data;
    }

    private Dictionary<string, object> GenerateErgotherapistData()
    {
        return new Dictionary<string, object>
        {
            ["dailyLivingActivities"] = new Dictionary<string, object>
            {
                ["selfCare"] = new[] { "Независимо", "С минимальной помощью" }[_random.Next(2)],
                ["mobility"] = new[] { "Независимо", "С минимальной помощью" }[_random.Next(2)],
                ["householdActivities"] = new[] { "С минимальной помощью", "С помощью" }[_random.Next(2)]
            },
            ["fineMotorSkills"] = new Dictionary<string, object>
            {
                ["grip"] = new[] { "Норма", "Снижен" }[_random.Next(2)],
                ["precision"] = new[] { "Норма", "Снижена" }[_random.Next(2)],
                ["coordination"] = "Норма"
            },
            ["cognitiveFunctions"] = new Dictionary<string, object>
            {
                ["planning"] = new[] { "Норма", "Снижено" }[_random.Next(2)],
                ["problemSolving"] = "Норма",
                ["memory"] = "Норма"
            },
            ["conclusion"] = "Функциональные возможности в целом сохранены. Требуется тренировка бытовых навыков.",
            ["recommendations"] = "Назначена эрготерапия с акцентом на восстановление бытовых навыков."
        };
    }
}

