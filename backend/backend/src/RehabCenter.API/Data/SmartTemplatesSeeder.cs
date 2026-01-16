using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.API.Data;

/// <summary>
/// Seeder для создания шаблонов умных осмотров (Smart Assessments)
/// Содержит детальные JSON-схемы для Логопеда, Психолога и Врача ФРМ
/// </summary>
public class SmartTemplatesSeeder
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SmartTemplatesSeeder> _logger;

    public SmartTemplatesSeeder(
        RehabCenterDbContext context,
        ILogger<SmartTemplatesSeeder> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Создать все шаблоны умных осмотров
    /// </summary>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Начало создания шаблонов умных осмотров...");

        var templates = new List<DocTemplate>();
        
        // Получаем все существующие коды шаблонов для быстрой проверки
        var existingCodes = await _context.DocTemplates
            .Where(t => !t.IsDeleted)
            .Select(t => t.Code)
            .ToListAsync(cancellationToken);
        
        _logger.LogInformation("Найдено {Count} существующих шаблонов в базе", existingCodes.Count);

        // ============================================
        // ЛОГОПЕД (Speech Therapy)
        // ============================================

        // Первичный осмотр логопеда
        if (!existingCodes.Contains("LOGO_INITIAL"))
            templates.Add(CreateLogopedistInitialTemplate());
        
        // Повторный осмотр логопеда
        if (!existingCodes.Contains("LOGO_FOLLOWUP"))
            templates.Add(CreateLogopedistFollowUpTemplate());
        
        // Заключительный осмотр логопеда
        if (!existingCodes.Contains("LOGO_DISCHARGE"))
            templates.Add(CreateLogopedistDischargeTemplate());

        // ============================================
        // ПСИХОЛОГ (Psychology)
        // ============================================

        // Первичный осмотр психолога
        if (!existingCodes.Contains("PSYCH_INITIAL"))
            templates.Add(CreatePsychologistInitialTemplate());
        
        // Повторный осмотр психолога
        if (!existingCodes.Contains("PSYCH_FOLLOWUP"))
            templates.Add(CreatePsychologistFollowUpTemplate());
        
        // Заключительный осмотр психолога
        if (!existingCodes.Contains("PSYCH_DISCHARGE"))
            templates.Add(CreatePsychologistDischargeTemplate());

        // ============================================
        // ВРАЧ ФРМ (General Rehab Doctor)
        // ============================================

        // Первичный осмотр врача ФРМ
        if (!existingCodes.Contains("REHAB_DOCTOR_INITIAL") && !existingCodes.Contains("FRM_INITIAL"))
            templates.Add(CreateRehabDoctorInitialTemplate());
        
        // Повторный осмотр врача ФРМ
        if (!existingCodes.Contains("REHAB_DOCTOR_FOLLOWUP") && !existingCodes.Contains("FRM_FOLLOWUP"))
            templates.Add(CreateRehabDoctorFollowUpTemplate());
        
        // Заключительный осмотр врача ФРМ
        if (!existingCodes.Contains("REHAB_DOCTOR_DISCHARGE") && !existingCodes.Contains("FRM_DISCHARGE"))
            templates.Add(CreateRehabDoctorDischargeTemplate());

        // ============================================
        // ЭРГОТЕРАПЕВТ (Ergotherapist)
        // ============================================

        // Первичный осмотр эрготерапевта
        if (!existingCodes.Contains("ERGO_INITIAL"))
            templates.Add(CreateErgotherapistInitialTemplate());

        // ============================================
        // НОВЫЕ ШАБЛОНЫ (Advanced Templates)
        // ============================================

        // Ортопед-травматолог
        if (!existingCodes.Contains("ORTHO_PRIMARY"))
            templates.Add(CreateOrthopedistPrimaryTemplate());

        // Невролог
        if (!existingCodes.Contains("NEURO_PRIMARY"))
            templates.Add(CreateNeurologistPrimaryTemplate());

        // Врач ФРМ (расширенный)
        if (!existingCodes.Contains("FRM_PRIMARY"))
            templates.Add(CreateFRMPrimaryTemplate());

        // Педиатр
        if (!existingCodes.Contains("PEDIATRIC_PRIMARY"))
            templates.Add(CreatePediatricianPrimaryTemplate());

        // Терапевт
        if (!existingCodes.Contains("THERAPIST_PRIMARY"))
            templates.Add(CreateTherapistPrimaryTemplate());

        // МДТ оценка
        if (!existingCodes.Contains("MDT_FULL"))
            templates.Add(CreateMDTFullTemplate());

        // ============================================
        // РАСШИРЕННЫЕ ШАБЛОНЫ ДЛЯ ВСЕХ СПЕЦИАЛИСТОВ
        // ============================================

        // Невролог - взрослый (первичный, повторный, заключительный)
        if (!existingCodes.Contains("NEURO_ADULT_INITIAL"))
            templates.Add(CreateNeurologistAdultInitialTemplate());
        if (!existingCodes.Contains("NEURO_ADULT_FOLLOWUP"))
            templates.Add(CreateNeurologistAdultFollowUpTemplate());
        if (!existingCodes.Contains("NEURO_ADULT_DISCHARGE"))
            templates.Add(CreateNeurologistAdultDischargeTemplate());

        // Невролог - детский (первичный, повторный, заключительный)
        if (!existingCodes.Contains("NEURO_PEDIATRIC_INITIAL"))
            templates.Add(CreateNeurologistPediatricInitialTemplate());
        if (!existingCodes.Contains("NEURO_PEDIATRIC_FOLLOWUP"))
            templates.Add(CreateNeurologistPediatricFollowUpTemplate());
        if (!existingCodes.Contains("NEURO_PEDIATRIC_DISCHARGE"))
            templates.Add(CreateNeurologistPediatricDischargeTemplate());

        // Терапевт - взрослый (первичный, повторный, заключительный)
        if (!existingCodes.Contains("THERAPIST_ADULT_INITIAL"))
            templates.Add(CreateTherapistAdultInitialTemplate());
        if (!existingCodes.Contains("THERAPIST_ADULT_FOLLOWUP"))
            templates.Add(CreateTherapistAdultFollowUpTemplate());
        if (!existingCodes.Contains("THERAPIST_ADULT_DISCHARGE"))
            templates.Add(CreateTherapistAdultDischargeTemplate());

        // Терапевт - детский (первичный, повторный, заключительный)
        if (!existingCodes.Contains("THERAPIST_PEDIATRIC_INITIAL"))
            templates.Add(CreateTherapistPediatricInitialTemplate());
        if (!existingCodes.Contains("THERAPIST_PEDIATRIC_FOLLOWUP"))
            templates.Add(CreateTherapistPediatricFollowUpTemplate());
        if (!existingCodes.Contains("THERAPIST_PEDIATRIC_DISCHARGE"))
            templates.Add(CreateTherapistPediatricDischargeTemplate());

        // Педиатр (первичный, повторный, заключительный)
        if (!existingCodes.Contains("PEDIATRIC_INITIAL"))
            templates.Add(CreatePediatricianInitialTemplate());
        if (!existingCodes.Contains("PEDIATRIC_FOLLOWUP"))
            templates.Add(CreatePediatricianFollowUpTemplate());
        if (!existingCodes.Contains("PEDIATRIC_DISCHARGE"))
            templates.Add(CreatePediatricianDischargeTemplate());

        // Травматолог-ортопед - взрослый (первичный, повторный, заключительный)
        if (!existingCodes.Contains("ORTHO_ADULT_INITIAL"))
            templates.Add(CreateOrthopedistAdultInitialTemplate());
        if (!existingCodes.Contains("ORTHO_ADULT_FOLLOWUP"))
            templates.Add(CreateOrthopedistAdultFollowUpTemplate());
        if (!existingCodes.Contains("ORTHO_ADULT_DISCHARGE"))
            templates.Add(CreateOrthopedistAdultDischargeTemplate());

        // Травматолог-ортопед - детский (первичный, повторный, заключительный)
        if (!existingCodes.Contains("ORTHO_PEDIATRIC_INITIAL"))
            templates.Add(CreateOrthopedistPediatricInitialTemplate());
        if (!existingCodes.Contains("ORTHO_PEDIATRIC_FOLLOWUP"))
            templates.Add(CreateOrthopedistPediatricFollowUpTemplate());
        if (!existingCodes.Contains("ORTHO_PEDIATRIC_DISCHARGE"))
            templates.Add(CreateOrthopedistPediatricDischargeTemplate());

        // ============================================
        // ДОПОЛНИТЕЛЬНЫЕ СПЕЦИАЛИСТЫ
        // ============================================

        // Пульмонолог
        if (!existingCodes.Contains("PULMO_INITIAL"))
            templates.Add(CreatePulmonologistInitialTemplate());
        if (!existingCodes.Contains("PULMO_FOLLOWUP"))
            templates.Add(CreatePulmonologistFollowUpTemplate());
        if (!existingCodes.Contains("PULMO_DISCHARGE"))
            templates.Add(CreatePulmonologistDischargeTemplate());

        // Кардиолог
        if (!existingCodes.Contains("CARDIO_INITIAL"))
            templates.Add(CreateCardiologistInitialTemplate());
        if (!existingCodes.Contains("CARDIO_FOLLOWUP"))
            templates.Add(CreateCardiologistFollowUpTemplate());
        if (!existingCodes.Contains("CARDIO_DISCHARGE"))
            templates.Add(CreateCardiologistDischargeTemplate());

        // Эндокринолог
        if (!existingCodes.Contains("ENDO_INITIAL"))
            templates.Add(CreateEndocrinologistInitialTemplate());
        if (!existingCodes.Contains("ENDO_FOLLOWUP"))
            templates.Add(CreateEndocrinologistFollowUpTemplate());
        if (!existingCodes.Contains("ENDO_DISCHARGE"))
            templates.Add(CreateEndocrinologistDischargeTemplate());

        // Ревматолог
        if (!existingCodes.Contains("RHEUM_INITIAL"))
            templates.Add(CreateRheumatologistInitialTemplate());
        if (!existingCodes.Contains("RHEUM_FOLLOWUP"))
            templates.Add(CreateRheumatologistFollowUpTemplate());
        if (!existingCodes.Contains("RHEUM_DISCHARGE"))
            templates.Add(CreateRheumatologistDischargeTemplate());

        // Офтальмолог
        if (!existingCodes.Contains("OPHTHAL_INITIAL"))
            templates.Add(CreateOphthalmologistInitialTemplate());
        if (!existingCodes.Contains("OPHTHAL_FOLLOWUP"))
            templates.Add(CreateOphthalmologistFollowUpTemplate());
        if (!existingCodes.Contains("OPHTHAL_DISCHARGE"))
            templates.Add(CreateOphthalmologistDischargeTemplate());

        // Оториноларинголог
        if (!existingCodes.Contains("ENT_INITIAL"))
            templates.Add(CreateOtolaryngologistInitialTemplate());
        if (!existingCodes.Contains("ENT_FOLLOWUP"))
            templates.Add(CreateOtolaryngologistFollowUpTemplate());
        if (!existingCodes.Contains("ENT_DISCHARGE"))
            templates.Add(CreateOtolaryngologistDischargeTemplate());

        // Уролог
        if (!existingCodes.Contains("URO_INITIAL"))
            templates.Add(CreateUrologistInitialTemplate());
        if (!existingCodes.Contains("URO_FOLLOWUP"))
            templates.Add(CreateUrologistFollowUpTemplate());
        if (!existingCodes.Contains("URO_DISCHARGE"))
            templates.Add(CreateUrologistDischargeTemplate());

        // Гинеколог
        if (!existingCodes.Contains("GYNEC_INITIAL"))
            templates.Add(CreateGynecologistInitialTemplate());
        if (!existingCodes.Contains("GYNEC_FOLLOWUP"))
            templates.Add(CreateGynecologistFollowUpTemplate());
        if (!existingCodes.Contains("GYNEC_DISCHARGE"))
            templates.Add(CreateGynecologistDischargeTemplate());

        // Психиатр
        if (!existingCodes.Contains("PSYCHIATRY_INITIAL"))
            templates.Add(CreatePsychiatristInitialTemplate());
        if (!existingCodes.Contains("PSYCHIATRY_FOLLOWUP"))
            templates.Add(CreatePsychiatristFollowUpTemplate());
        if (!existingCodes.Contains("PSYCHIATRY_DISCHARGE"))
            templates.Add(CreatePsychiatristDischargeTemplate());

        // Диетолог
        if (!existingCodes.Contains("DIET_INITIAL"))
            templates.Add(CreateDietitianInitialTemplate());
        if (!existingCodes.Contains("DIET_FOLLOWUP"))
            templates.Add(CreateDietitianFollowUpTemplate());
        if (!existingCodes.Contains("DIET_DISCHARGE"))
            templates.Add(CreateDietitianDischargeTemplate());

        // Социальный работник
        if (!existingCodes.Contains("SOCIAL_INITIAL"))
            templates.Add(CreateSocialWorkerInitialTemplate());
        if (!existingCodes.Contains("SOCIAL_FOLLOWUP"))
            templates.Add(CreateSocialWorkerFollowUpTemplate());
        if (!existingCodes.Contains("SOCIAL_DISCHARGE"))
            templates.Add(CreateSocialWorkerDischargeTemplate());

        // Добавляем все новые шаблоны в контекст
        if (templates.Any())
        {
            _logger.LogInformation("Подготовлено к созданию {Count} новых шаблонов", templates.Count);
            
            // Проверяем на дубликаты кодов перед добавлением
            var templateCodes = templates.Select(t => t.Code).ToList();
            var duplicates = templateCodes.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            if (duplicates.Any())
            {
                _logger.LogError("Обнаружены дубликаты кодов шаблонов: {Duplicates}", string.Join(", ", duplicates));
                throw new InvalidOperationException($"Обнаружены дубликаты кодов шаблонов: {string.Join(", ", duplicates)}");
            }
            
            // Проверяем, что коды не конфликтуют с существующими
            var conflictingCodes = templateCodes.Where(c => existingCodes.Contains(c)).ToList();
            if (conflictingCodes.Any())
            {
                _logger.LogWarning("Обнаружены конфликтующие коды (должны были быть отфильтрованы): {Conflicts}", string.Join(", ", conflictingCodes));
                // Удаляем конфликтующие шаблоны из списка
                templates = templates.Where(t => !conflictingCodes.Contains(t.Code)).ToList();
                _logger.LogInformation("Удалено {Count} конфликтующих шаблонов из списка", conflictingCodes.Count);
            }
            
            if (templates.Any())
            {
                foreach (var template in templates)
                {
                    _logger.LogInformation("Создаётся шаблон: {Code} - {Title}", template.Code, template.Title);
                }
                
                await _context.DocTemplates.AddRangeAsync(templates, cancellationToken);
                await _context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("✅ Успешно создано {Count} новых шаблонов умных осмотров", templates.Count);
            }
            else
            {
                _logger.LogInformation("После фильтрации конфликтов не осталось новых шаблонов для создания");
            }
        }
        else
        {
            _logger.LogInformation("Все шаблоны уже существуют, новых шаблонов не создано");
        }
        
        // Проверяем общее количество шаблонов в базе
        var totalTemplates = await _context.DocTemplates
            .Where(t => !t.IsDeleted)
            .CountAsync(cancellationToken);
        _logger.LogInformation("📊 Всего шаблонов в базе данных: {TotalCount}", totalTemplates);
    }

    #region Логопед (Logopedist)

    private DocTemplate CreateLogopedistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                anamnesis = new
                {
                    type = "object",
                    title = "Анамнез речи",
                    properties = new
                    {
                        speechDevelopment = new
                        {
                            type = "string",
                            title = "Развитие речи",
                            enumValues = new[] { "Нормальное", "Задержка", "Нарушение" },
                            defaultProperty = ""
                        },
                        firstWords = new
                        {
                            type = "string",
                            title = "Первые слова (возраст)",
                            defaultProperty = ""
                        },
                        firstPhrases = new
                        {
                            type = "string",
                            title = "Первые фразы (возраст)",
                            defaultProperty = ""
                        },
                        speechDisorders = new
                        {
                            type = "string",
                            title = "Нарушения речи в анамнезе",
                            defaultProperty = ""
                        },
                        previousTherapy = new
                        {
                            type = "string",
                            title = "Предыдущая логопедическая терапия",
                            defaultProperty = ""
                        }
                    }
                },
                articulatoryApparatus = new
                {
                    type = "object",
                    title = "Строение артикуляционного аппарата",
                    properties = new
                    {
                        lips = new
                        {
                            type = "string",
                            title = "Губы",
                            enumValues = new[] { "Норма", "Асимметрия", "Гипертонус", "Гипотонус" },
                            defaultProperty = "Норма"
                        },
                        tongue = new
                        {
                            type = "string",
                            title = "Язык",
                            enumValues = new[] { "Норма", "Укороченная уздечка", "Макроглоссия", "Микроглоссия" },
                            defaultProperty = "Норма"
                        },
                        teeth = new
                        {
                            type = "string",
                            title = "Зубы",
                            enumValues = new[] { "Норма", "Аномалии прикуса", "Отсутствие зубов" },
                            defaultProperty = "Норма"
                        },
                        palate = new
                        {
                            type = "string",
                            title = "Нёбо",
                            enumValues = new[] { "Норма", "Высокое", "Узкое", "Расщелина" },
                            defaultProperty = "Норма"
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                swallowing = new
                {
                    type = "object",
                    title = "Глотание (пробы с водой)",
                    properties = new
                    {
                        waterTest = new
                        {
                            type = "string",
                            title = "Проба с водой",
                            enumValues = new[] { "Норма", "Поперхивание", "Кашель", "Невозможность" },
                            defaultProperty = "Норма"
                        },
                        dysphagia = new
                        {
                            type = "boolean",
                            title = "Дисфагия",
                            defaultProperty = false
                        },
                        aspirationRisk = new
                        {
                            type = "boolean",
                            title = "Риск аспирации",
                            defaultProperty = false
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                speechComprehension = new
                {
                    type = "object",
                    title = "Понимание речи",
                    properties = new
                    {
                        simpleCommands = new
                        {
                            type = "string",
                            title = "Простые команды",
                            enumValues = new[] { "Выполняет", "Частично", "Не выполняет" },
                            defaultProperty = "Выполняет"
                        },
                        complexCommands = new
                        {
                            type = "string",
                            title = "Сложные команды",
                            enumValues = new[] { "Выполняет", "Частично", "Не выполняет" },
                            defaultProperty = "Выполняет"
                        },
                        questions = new
                        {
                            type = "string",
                            title = "Ответы на вопросы",
                            enumValues = new[] { "Адекватные", "Частично адекватные", "Неадекватные" },
                            defaultProperty = "Адекватные"
                        },
                        aphasia = new
                        {
                            type = "boolean",
                            title = "Афазия",
                            defaultProperty = false
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                ownSpeech = new
                {
                    type = "object",
                    title = "Собственная речь",
                    properties = new
                    {
                        articulation = new
                        {
                            type = "string",
                            title = "Артикуляция",
                            enumValues = new[] { "Чистая", "Смазанная", "Неразборчивая" },
                            defaultProperty = "Чистая"
                        },
                        phonemes = new
                        {
                            type = "string",
                            title = "Фонемы",
                            defaultProperty = ""
                        },
                        vocabulary = new
                        {
                            type = "string",
                            title = "Словарный запас",
                            enumValues = new[] { "Богатый", "Ограниченный", "Бедный" },
                            defaultProperty = "Богатый"
                        },
                        grammar = new
                        {
                            type = "string",
                            title = "Грамматика",
                            enumValues = new[] { "Правильная", "Аграмматизм", "Нарушения" },
                            defaultProperty = "Правильная"
                        },
                        fluency = new
                        {
                            type = "string",
                            title = "Плавность речи",
                            enumValues = new[] { "Плавная", "Заикание", "Прерывистая" },
                            defaultProperty = "Плавная"
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                },
                recommendations = new
                {
                    type = "string",
                    title = "Рекомендации",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ЛОГОПЕДА</h2>

<h3>1. Анамнез речи</h3>
<p><strong>Развитие речи:</strong> {{anamnesis.speechDevelopment}}</p>
<p><strong>Первые слова:</strong> {{anamnesis.firstWords}}</p>
<p><strong>Первые фразы:</strong> {{anamnesis.firstPhrases}}</p>
<p><strong>Нарушения речи в анамнезе:</strong> {{anamnesis.speechDisorders}}</p>
<p><strong>Предыдущая логопедическая терапия:</strong> {{anamnesis.previousTherapy}}</p>

<h3>2. Строение артикуляционного аппарата</h3>
<p><strong>Губы:</strong> {{articulatoryApparatus.lips}}</p>
<p><strong>Язык:</strong> {{articulatoryApparatus.tongue}}</p>
<p><strong>Зубы:</strong> {{articulatoryApparatus.teeth}}</p>
<p><strong>Нёбо:</strong> {{articulatoryApparatus.palate}}</p>
<p><strong>Примечания:</strong> {{articulatoryApparatus.notes}}</p>

<h3>3. Глотание (пробы с водой)</h3>
<p><strong>Проба с водой:</strong> {{swallowing.waterTest}}</p>
<p><strong>Дисфагия:</strong> {{#swallowing.dysphagia}}Да{{/swallowing.dysphagia}}{{^swallowing.dysphagia}}Нет{{/swallowing.dysphagia}}</p>
<p><strong>Риск аспирации:</strong> {{#swallowing.aspirationRisk}}Да{{/swallowing.aspirationRisk}}{{^swallowing.aspirationRisk}}Нет{{/swallowing.aspirationRisk}}</p>
<p><strong>Примечания:</strong> {{swallowing.notes}}</p>

<h3>4. Понимание речи</h3>
<p><strong>Простые команды:</strong> {{speechComprehension.simpleCommands}}</p>
<p><strong>Сложные команды:</strong> {{speechComprehension.complexCommands}}</p>
<p><strong>Ответы на вопросы:</strong> {{speechComprehension.questions}}</p>
<p><strong>Афазия:</strong> {{#speechComprehension.aphasia}}Да{{/speechComprehension.aphasia}}{{^speechComprehension.aphasia}}Нет{{/speechComprehension.aphasia}}</p>
<p><strong>Примечания:</strong> {{speechComprehension.notes}}</p>

<h3>5. Собственная речь</h3>
<p><strong>Артикуляция:</strong> {{ownSpeech.articulation}}</p>
<p><strong>Фонемы:</strong> {{ownSpeech.phonemes}}</p>
<p><strong>Словарный запас:</strong> {{ownSpeech.vocabulary}}</p>
<p><strong>Грамматика:</strong> {{ownSpeech.grammar}}</p>
<p><strong>Плавность речи:</strong> {{ownSpeech.fluency}}</p>
<p><strong>Примечания:</strong> {{ownSpeech.notes}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>

<h3>Рекомендации</h3>
<p>{{recommendations}}</p>";

        return new DocTemplate
        {
            Code = "LOGO_INITIAL",
            Title = "Первичный осмотр логопеда",
            Description = "Первичный осмотр логопеда с оценкой анамнеза речи, артикуляционного аппарата, глотания, понимания и собственной речи",
            Specialty = AssessmentSpecialty.Logopedist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 1
        };
    }

    private DocTemplate CreateLogopedistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                currentStatus = new
                {
                    type = "object",
                    title = "Текущее состояние",
                    properties = new
                    {
                        speechImprovement = new
                        {
                            type = "string",
                            title = "Динамика речи",
                            enumValues = new[] { "Улучшение", "Без изменений", "Ухудшение" },
                            defaultProperty = "Без изменений"
                        },
                        exercisesPerformed = new
                        {
                            type = "string",
                            title = "Выполняемые упражнения",
                            defaultProperty = ""
                        },
                        compliance = new
                        {
                            type = "string",
                            title = "Соблюдение рекомендаций",
                            enumValues = new[] { "Полное", "Частичное", "Не соблюдает" },
                            defaultProperty = "Полное"
                        }
                    }
                },
                articulatoryApparatus = new
                {
                    type = "object",
                    title = "Артикуляционный аппарат (динамика)",
                    properties = new
                    {
                        changes = new
                        {
                            type = "string",
                            title = "Изменения",
                            defaultProperty = ""
                        },
                        exercises = new
                        {
                            type = "string",
                            title = "Упражнения",
                            defaultProperty = ""
                        }
                    }
                },
                speechComprehension = new
                {
                    type = "object",
                    title = "Понимание речи (динамика)",
                    properties = new
                    {
                        improvement = new
                        {
                            type = "string",
                            title = "Улучшение",
                            enumValues = new[] { "Значительное", "Умеренное", "Незначительное", "Нет" },
                            defaultProperty = "Незначительное"
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                ownSpeech = new
                {
                    type = "object",
                    title = "Собственная речь (динамика)",
                    properties = new
                    {
                        improvement = new
                        {
                            type = "string",
                            title = "Улучшение",
                            enumValues = new[] { "Значительное", "Умеренное", "Незначительное", "Нет" },
                            defaultProperty = "Незначительное"
                        },
                        newPhonemes = new
                        {
                            type = "string",
                            title = "Новые освоенные фонемы",
                            defaultProperty = ""
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                },
                recommendations = new
                {
                    type = "string",
                    title = "Рекомендации",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ЛОГОПЕДА</h2>

<h3>1. Текущее состояние</h3>
<p><strong>Динамика речи:</strong> {{currentStatus.speechImprovement}}</p>
<p><strong>Выполняемые упражнения:</strong> {{currentStatus.exercisesPerformed}}</p>
<p><strong>Соблюдение рекомендаций:</strong> {{currentStatus.compliance}}</p>

<h3>2. Артикуляционный аппарат (динамика)</h3>
<p><strong>Изменения:</strong> {{articulatoryApparatus.changes}}</p>
<p><strong>Упражнения:</strong> {{articulatoryApparatus.exercises}}</p>

<h3>3. Понимание речи (динамика)</h3>
<p><strong>Улучшение:</strong> {{speechComprehension.improvement}}</p>
<p><strong>Примечания:</strong> {{speechComprehension.notes}}</p>

<h3>4. Собственная речь (динамика)</h3>
<p><strong>Улучшение:</strong> {{ownSpeech.improvement}}</p>
<p><strong>Новые освоенные фонемы:</strong> {{ownSpeech.newPhonemes}}</p>
<p><strong>Примечания:</strong> {{ownSpeech.notes}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>

<h3>Рекомендации</h3>
<p>{{recommendations}}</p>";

        return new DocTemplate
        {
            Code = "LOGO_FOLLOWUP",
            Title = "Повторный осмотр логопеда",
            Description = "Повторный осмотр логопеда с оценкой динамики",
            Specialty = AssessmentSpecialty.Logopedist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 2
        };
    }

    private DocTemplate CreateLogopedistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                finalAssessment = new
                {
                    type = "object",
                    title = "Итоговая оценка",
                    properties = new
                    {
                        speechStatus = new
                        {
                            type = "string",
                            title = "Состояние речи",
                            enumValues = new[] { "Нормализована", "Значительное улучшение", "Умеренное улучшение", "Без изменений" },
                            defaultProperty = "Умеренное улучшение"
                        },
                        achievedGoals = new
                        {
                            type = "string",
                            title = "Достигнутые цели",
                            defaultProperty = ""
                        },
                        remainingIssues = new
                        {
                            type = "string",
                            title = "Оставшиеся проблемы",
                            defaultProperty = ""
                        }
                    }
                },
                recommendations = new
                {
                    type = "object",
                    title = "Рекомендации",
                    properties = new
                    {
                        homeExercises = new
                        {
                            type = "string",
                            title = "Домашние упражнения",
                            defaultProperty = ""
                        },
                        followUp = new
                        {
                            type = "string",
                            title = "Дальнейшее наблюдение",
                            defaultProperty = ""
                        },
                        additionalTherapy = new
                        {
                            type = "string",
                            title = "Дополнительная терапия",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ЛОГОПЕДА</h2>

<h3>1. Итоговая оценка</h3>
<p><strong>Состояние речи:</strong> {{finalAssessment.speechStatus}}</p>
<p><strong>Достигнутые цели:</strong> {{finalAssessment.achievedGoals}}</p>
<p><strong>Оставшиеся проблемы:</strong> {{finalAssessment.remainingIssues}}</p>

<h3>2. Рекомендации</h3>
<p><strong>Домашние упражнения:</strong> {{recommendations.homeExercises}}</p>
<p><strong>Дальнейшее наблюдение:</strong> {{recommendations.followUp}}</p>
<p><strong>Дополнительная терапия:</strong> {{recommendations.additionalTherapy}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>";

        return new DocTemplate
        {
            Code = "LOGO_DISCHARGE",
            Title = "Заключительный осмотр логопеда",
            Description = "Заключительный осмотр логопеда с итоговой оценкой и рекомендациями",
            Specialty = AssessmentSpecialty.Logopedist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 3
        };
    }

    #endregion

    #region Психолог (Psychologist)

    private DocTemplate CreatePsychologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                complaints = new
                {
                    type = "object",
                    title = "Жалобы",
                    properties = new
                    {
                        mainComplaint = new
                        {
                            type = "string",
                            title = "Основная жалоба",
                            defaultProperty = ""
                        },
                        additionalComplaints = new
                        {
                            type = "string",
                            title = "Дополнительные жалобы",
                            defaultProperty = ""
                        },
                        duration = new
                        {
                            type = "string",
                            title = "Длительность",
                            defaultProperty = ""
                        }
                    }
                },
                emotionalStatus = new
                {
                    type = "object",
                    title = "Эмоциональный статус",
                    properties = new
                    {
                        mood = new
                        {
                            type = "string",
                            title = "Настроение",
                            enumValues = new[] { "Эйфория", "Приподнятое", "Нормальное", "Сниженное", "Подавленное", "Тревожное" },
                            defaultProperty = "Нормальное"
                        },
                        anxiety = new
                        {
                            type = "object",
                            title = "Тревога",
                            properties = new
                            {
                                level = new
                                {
                                    type = "integer",
                                    title = "Уровень тревоги (0-10)",
                                    minimum = 0,
                                    maximum = 10,
                                    defaultProperty = 0
                                },
                                description = new
                                {
                                    type = "string",
                                    title = "Описание",
                                    defaultProperty = ""
                                }
                            }
                        },
                        depression = new
                        {
                            type = "object",
                            title = "Депрессия",
                            properties = new
                            {
                                level = new
                                {
                                    type = "integer",
                                    title = "Уровень депрессии (0-10)",
                                    minimum = 0,
                                    maximum = 10,
                                    defaultProperty = 0
                                },
                                symptoms = new
                                {
                                    type = "string",
                                    title = "Симптомы",
                                    defaultProperty = ""
                                }
                            }
                        },
                        emotionalLability = new
                        {
                            type = "boolean",
                            title = "Эмоциональная лабильность",
                            defaultProperty = false
                        }
                    }
                },
                cognitiveFunctions = new
                {
                    type = "object",
                    title = "Когнитивные функции",
                    properties = new
                    {
                        memory = new
                        {
                            type = "object",
                            title = "Память",
                            properties = new
                            {
                                shortTerm = new
                                {
                                    type = "string",
                                    title = "Кратковременная память",
                                    enumValues = new[] { "Норма", "Снижена", "Нарушена" },
                                    defaultProperty = "Норма"
                                },
                                longTerm = new
                                {
                                    type = "string",
                                    title = "Долговременная память",
                                    enumValues = new[] { "Норма", "Снижена", "Нарушена" },
                                    defaultProperty = "Норма"
                                },
                                notes = new
                                {
                                    type = "string",
                                    title = "Примечания",
                                    defaultProperty = ""
                                }
                            }
                        },
                        attention = new
                        {
                            type = "object",
                            title = "Внимание",
                            properties = new
                            {
                                concentration = new
                                {
                                    type = "string",
                                    title = "Концентрация",
                                    enumValues = new[] { "Хорошая", "Средняя", "Снижена", "Нарушена" },
                                    defaultProperty = "Средняя"
                                },
                                distractibility = new
                                {
                                    type = "string",
                                    title = "Отвлекаемость",
                                    enumValues = new[] { "Низкая", "Средняя", "Высокая" },
                                    defaultProperty = "Средняя"
                                },
                                notes = new
                                {
                                    type = "string",
                                    title = "Примечания",
                                    defaultProperty = ""
                                }
                            }
                        },
                        thinking = new
                        {
                            type = "string",
                            title = "Мышление",
                            enumValues = new[] { "Логичное", "Замедленное", "Ускоренное", "Нарушено" },
                            defaultProperty = "Логичное"
                        },
                        orientation = new
                        {
                            type = "object",
                            title = "Ориентация",
                            properties = new
                            {
                                time = new
                                {
                                    type = "boolean",
                                    title = "Во времени",
                                    defaultProperty = true
                                },
                                place = new
                                {
                                    type = "boolean",
                                    title = "В месте",
                                    defaultProperty = true
                                },
                                person = new
                                {
                                    type = "boolean",
                                    title = "В собственной личности",
                                    defaultProperty = true
                                }
                            }
                        }
                    }
                },
                suicidalRisk = new
                {
                    type = "object",
                    title = "Суицидальный риск",
                    properties = new
                    {
                        riskLevel = new
                        {
                            type = "string",
                            title = "Уровень риска",
                            enumValues = new[] { "Отсутствует", "Низкий", "Средний", "Высокий", "Критический" },
                            defaultProperty = "Отсутствует"
                        },
                        suicidalThoughts = new
                        {
                            type = "boolean",
                            title = "Суицидальные мысли",
                            defaultProperty = false
                        },
                        suicidalPlans = new
                        {
                            type = "boolean",
                            title = "Суицидальные планы",
                            defaultProperty = false
                        },
                        previousAttempts = new
                        {
                            type = "boolean",
                            title = "Предыдущие попытки",
                            defaultProperty = false
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                },
                recommendations = new
                {
                    type = "string",
                    title = "Рекомендации",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ПСИХОЛОГА</h2>

<h3>1. Жалобы</h3>
<p><strong>Основная жалоба:</strong> {{complaints.mainComplaint}}</p>
<p><strong>Дополнительные жалобы:</strong> {{complaints.additionalComplaints}}</p>
<p><strong>Длительность:</strong> {{complaints.duration}}</p>

<h3>2. Эмоциональный статус</h3>
<p><strong>Настроение:</strong> {{emotionalStatus.mood}}</p>
<p><strong>Уровень тревоги (0-10):</strong> {{emotionalStatus.anxiety.level}}</p>
<p><strong>Описание тревоги:</strong> {{emotionalStatus.anxiety.description}}</p>
<p><strong>Уровень депрессии (0-10):</strong> {{emotionalStatus.depression.level}}</p>
<p><strong>Симптомы депрессии:</strong> {{emotionalStatus.depression.symptoms}}</p>
<p><strong>Эмоциональная лабильность:</strong> {{#emotionalStatus.emotionalLability}}Да{{/emotionalStatus.emotionalLability}}{{^emotionalStatus.emotionalLability}}Нет{{/emotionalStatus.emotionalLability}}</p>

<h3>3. Когнитивные функции</h3>
<h4>Память</h4>
<p><strong>Кратковременная память:</strong> {{cognitiveFunctions.memory.shortTerm}}</p>
<p><strong>Долговременная память:</strong> {{cognitiveFunctions.memory.longTerm}}</p>
<p><strong>Примечания:</strong> {{cognitiveFunctions.memory.notes}}</p>

<h4>Внимание</h4>
<p><strong>Концентрация:</strong> {{cognitiveFunctions.attention.concentration}}</p>
<p><strong>Отвлекаемость:</strong> {{cognitiveFunctions.attention.distractibility}}</p>
<p><strong>Примечания:</strong> {{cognitiveFunctions.attention.notes}}</p>

<h4>Мышление</h4>
<p><strong>Мышление:</strong> {{cognitiveFunctions.thinking}}</p>

<h4>Ориентация</h4>
<p><strong>Во времени:</strong> {{#cognitiveFunctions.orientation.time}}Да{{/cognitiveFunctions.orientation.time}}{{^cognitiveFunctions.orientation.time}}Нет{{/cognitiveFunctions.orientation.time}}</p>
<p><strong>В месте:</strong> {{#cognitiveFunctions.orientation.place}}Да{{/cognitiveFunctions.orientation.place}}{{^cognitiveFunctions.orientation.place}}Нет{{/cognitiveFunctions.orientation.place}}</p>
<p><strong>В собственной личности:</strong> {{#cognitiveFunctions.orientation.person}}Да{{/cognitiveFunctions.orientation.person}}{{^cognitiveFunctions.orientation.person}}Нет{{/cognitiveFunctions.orientation.person}}</p>

<h3>4. Суицидальный риск</h3>
<p><strong>Уровень риска:</strong> {{suicidalRisk.riskLevel}}</p>
<p><strong>Суицидальные мысли:</strong> {{#suicidalRisk.suicidalThoughts}}Да{{/suicidalRisk.suicidalThoughts}}{{^suicidalRisk.suicidalThoughts}}Нет{{/suicidalRisk.suicidalThoughts}}</p>
<p><strong>Суицидальные планы:</strong> {{#suicidalRisk.suicidalPlans}}Да{{/suicidalRisk.suicidalPlans}}{{^suicidalRisk.suicidalPlans}}Нет{{/suicidalRisk.suicidalPlans}}</p>
<p><strong>Предыдущие попытки:</strong> {{#suicidalRisk.previousAttempts}}Да{{/suicidalRisk.previousAttempts}}{{^suicidalRisk.previousAttempts}}Нет{{/suicidalRisk.previousAttempts}}</p>
<p><strong>Примечания:</strong> {{suicidalRisk.notes}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>

<h3>Рекомендации</h3>
<p>{{recommendations}}</p>";

        return new DocTemplate
        {
            Code = "PSYCH_INITIAL",
            Title = "Первичный осмотр психолога",
            Description = "Первичный осмотр психолога с оценкой жалоб, эмоционального статуса, когнитивных функций и суицидального риска",
            Specialty = AssessmentSpecialty.Psychologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 10
        };
    }

    private DocTemplate CreatePsychologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                currentStatus = new
                {
                    type = "object",
                    title = "Текущее состояние",
                    properties = new
                    {
                        moodChanges = new
                        {
                            type = "string",
                            title = "Изменения настроения",
                            enumValues = new[] { "Улучшение", "Без изменений", "Ухудшение" },
                            defaultProperty = "Без изменений"
                        },
                        therapyCompliance = new
                        {
                            type = "string",
                            title = "Соблюдение терапии",
                            enumValues = new[] { "Полное", "Частичное", "Не соблюдает" },
                            defaultProperty = "Полное"
                        }
                    }
                },
                emotionalStatus = new
                {
                    type = "object",
                    title = "Эмоциональный статус (динамика)",
                    properties = new
                    {
                        anxietyLevel = new
                        {
                            type = "integer",
                            title = "Уровень тревоги (0-10)",
                            minimum = 0,
                            maximum = 10,
                            defaultProperty = 0
                        },
                        depressionLevel = new
                        {
                            type = "integer",
                            title = "Уровень депрессии (0-10)",
                            minimum = 0,
                            maximum = 10,
                            defaultProperty = 0
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                cognitiveFunctions = new
                {
                    type = "object",
                    title = "Когнитивные функции (динамика)",
                    properties = new
                    {
                        improvement = new
                        {
                            type = "string",
                            title = "Улучшение",
                            enumValues = new[] { "Значительное", "Умеренное", "Незначительное", "Нет" },
                            defaultProperty = "Незначительное"
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                suicidalRisk = new
                {
                    type = "object",
                    title = "Суицидальный риск (динамика)",
                    properties = new
                    {
                        riskLevel = new
                        {
                            type = "string",
                            title = "Уровень риска",
                            enumValues = new[] { "Отсутствует", "Низкий", "Средний", "Высокий", "Критический" },
                            defaultProperty = "Отсутствует"
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                },
                recommendations = new
                {
                    type = "string",
                    title = "Рекомендации",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ПСИХОЛОГА</h2>

<h3>1. Текущее состояние</h3>
<p><strong>Изменения настроения:</strong> {{currentStatus.moodChanges}}</p>
<p><strong>Соблюдение терапии:</strong> {{currentStatus.therapyCompliance}}</p>

<h3>2. Эмоциональный статус (динамика)</h3>
<p><strong>Уровень тревоги (0-10):</strong> {{emotionalStatus.anxietyLevel}}</p>
<p><strong>Уровень депрессии (0-10):</strong> {{emotionalStatus.depressionLevel}}</p>
<p><strong>Примечания:</strong> {{emotionalStatus.notes}}</p>

<h3>3. Когнитивные функции (динамика)</h3>
<p><strong>Улучшение:</strong> {{cognitiveFunctions.improvement}}</p>
<p><strong>Примечания:</strong> {{cognitiveFunctions.notes}}</p>

<h3>4. Суицидальный риск (динамика)</h3>
<p><strong>Уровень риска:</strong> {{suicidalRisk.riskLevel}}</p>
<p><strong>Примечания:</strong> {{suicidalRisk.notes}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>

<h3>Рекомендации</h3>
<p>{{recommendations}}</p>";

        return new DocTemplate
        {
            Code = "PSYCH_FOLLOWUP",
            Title = "Повторный осмотр психолога",
            Description = "Повторный осмотр психолога с оценкой динамики",
            Specialty = AssessmentSpecialty.Psychologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 11
        };
    }

    private DocTemplate CreatePsychologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                finalAssessment = new
                {
                    type = "object",
                    title = "Итоговая оценка",
                    properties = new
                    {
                        emotionalStatus = new
                        {
                            type = "string",
                            title = "Эмоциональное состояние",
                            enumValues = new[] { "Нормализовано", "Значительное улучшение", "Умеренное улучшение", "Без изменений" },
                            defaultProperty = "Умеренное улучшение"
                        },
                        cognitiveStatus = new
                        {
                            type = "string",
                            title = "Когнитивное состояние",
                            enumValues = new[] { "Нормализовано", "Значительное улучшение", "Умеренное улучшение", "Без изменений" },
                            defaultProperty = "Умеренное улучшение"
                        },
                        achievedGoals = new
                        {
                            type = "string",
                            title = "Достигнутые цели",
                            defaultProperty = ""
                        }
                    }
                },
                recommendations = new
                {
                    type = "object",
                    title = "Рекомендации",
                    properties = new
                    {
                        homeExercises = new
                        {
                            type = "string",
                            title = "Домашние упражнения",
                            defaultProperty = ""
                        },
                        followUp = new
                        {
                            type = "string",
                            title = "Дальнейшее наблюдение",
                            defaultProperty = ""
                        },
                        additionalSupport = new
                        {
                            type = "string",
                            title = "Дополнительная поддержка",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ПСИХОЛОГА</h2>

<h3>1. Итоговая оценка</h3>
<p><strong>Эмоциональное состояние:</strong> {{finalAssessment.emotionalStatus}}</p>
<p><strong>Когнитивное состояние:</strong> {{finalAssessment.cognitiveStatus}}</p>
<p><strong>Достигнутые цели:</strong> {{finalAssessment.achievedGoals}}</p>

<h3>2. Рекомендации</h3>
<p><strong>Домашние упражнения:</strong> {{recommendations.homeExercises}}</p>
<p><strong>Дальнейшее наблюдение:</strong> {{recommendations.followUp}}</p>
<p><strong>Дополнительная поддержка:</strong> {{recommendations.additionalSupport}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>";

        return new DocTemplate
        {
            Code = "PSYCH_DISCHARGE",
            Title = "Заключительный осмотр психолога",
            Description = "Заключительный осмотр психолога с итоговой оценкой и рекомендациями",
            Specialty = AssessmentSpecialty.Psychologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 12
        };
    }

    #endregion

    #region Врач ФРМ (Rehab Doctor)

    private DocTemplate CreateRehabDoctorInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                complaints = new
                {
                    type = "object",
                    title = "Жалобы",
                    properties = new
                    {
                        mainComplaint = new
                        {
                            type = "string",
                            title = "Основная жалоба",
                            defaultProperty = ""
                        },
                        pain = new
                        {
                            type = "object",
                            title = "Боль",
                            properties = new
                            {
                                present = new
                                {
                                    type = "boolean",
                                    title = "Наличие боли",
                                    defaultProperty = false
                                },
                                location = new
                                {
                                    type = "string",
                                    title = "Локализация",
                                    defaultProperty = ""
                                },
                                intensity = new
                                {
                                    type = "integer",
                                    title = "Интенсивность (0-10)",
                                    minimum = 0,
                                    maximum = 10,
                                    defaultProperty = 0
                                },
                                character = new
                                {
                                    type = "string",
                                    title = "Характер",
                                    enumValues = new[] { "Ноющая", "Острая", "Жгучая", "Тупая", "Пульсирующая" },
                                    defaultProperty = ""
                                }
                            }
                        },
                        functionalLimitations = new
                        {
                            type = "string",
                            title = "Функциональные ограничения",
                            defaultProperty = ""
                        }
                    }
                },
                vitalSigns = new
                {
                    type = "object",
                    title = "Витальные показатели",
                    properties = new
                    {
                        bloodPressureSystolic = new
                        {
                            type = "integer",
                            title = "АД систолическое (мм рт.ст.)",
                            minimum = 60,
                            maximum = 250,
                            defaultProperty = 120
                        },
                        bloodPressureDiastolic = new
                        {
                            type = "integer",
                            title = "АД диастолическое (мм рт.ст.)",
                            minimum = 40,
                            maximum = 150,
                            defaultProperty = 80
                        },
                        heartRate = new
                        {
                            type = "integer",
                            title = "ЧСС (уд/мин)",
                            minimum = 40,
                            maximum = 200,
                            defaultProperty = 72
                        },
                        temperature = new
                        {
                            type = "number",
                            title = "Температура тела (°C)",
                            minimum = 35.0,
                            maximum = 42.0,
                            defaultProperty = 36.6
                        },
                        respiratoryRate = new
                        {
                            type = "integer",
                            title = "ЧДД (дых/мин)",
                            minimum = 10,
                            maximum = 40,
                            defaultProperty = 18
                        },
                        spO2 = new
                        {
                            type = "integer",
                            title = "SpO2 (%)",
                            minimum = 70,
                            maximum = 100,
                            defaultProperty = 98
                        }
                    }
                },
                neurologicalStatus = new
                {
                    type = "object",
                    title = "Неврологический статус",
                    properties = new
                    {
                        consciousness = new
                        {
                            type = "string",
                            title = "Сознание",
                            enumValues = new[] { "Ясное", "Оглушение", "Сопор", "Кома" },
                            defaultProperty = "Ясное"
                        },
                        muscleStrength = new
                        {
                            type = "object",
                            title = "Сила мышц (0-5 баллов)",
                            properties = new
                            {
                                rightArm = new
                                {
                                    type = "integer",
                                    title = "Правая рука",
                                    minimum = 0,
                                    maximum = 5,
                                    defaultProperty = 5
                                },
                                leftArm = new
                                {
                                    type = "integer",
                                    title = "Левая рука",
                                    minimum = 0,
                                    maximum = 5,
                                    defaultProperty = 5
                                },
                                rightLeg = new
                                {
                                    type = "integer",
                                    title = "Правая нога",
                                    minimum = 0,
                                    maximum = 5,
                                    defaultProperty = 5
                                },
                                leftLeg = new
                                {
                                    type = "integer",
                                    title = "Левая нога",
                                    minimum = 0,
                                    maximum = 5,
                                    defaultProperty = 5
                                }
                            }
                        },
                        reflexes = new
                        {
                            type = "string",
                            title = "Рефлексы",
                            enumValues = new[] { "Норма", "Повышены", "Снижены", "Отсутствуют" },
                            defaultProperty = "Норма"
                        },
                        sensitivity = new
                        {
                            type = "string",
                            title = "Чувствительность",
                            enumValues = new[] { "Норма", "Снижена", "Отсутствует", "Повышена" },
                            defaultProperty = "Норма"
                        },
                        coordination = new
                        {
                            type = "string",
                            title = "Координация",
                            enumValues = new[] { "Норма", "Нарушена", "Значительно нарушена" },
                            defaultProperty = "Норма"
                        }
                    }
                },
                orthopedicStatus = new
                {
                    type = "object",
                    title = "Ортопедический статус",
                    properties = new
                    {
                        rangeOfMotion = new
                        {
                            type = "object",
                            title = "Амплитуда движений",
                            properties = new
                            {
                                cervical = new
                                {
                                    type = "string",
                                    title = "Шейный отдел",
                                    defaultProperty = "Норма"
                                },
                                thoracic = new
                                {
                                    type = "string",
                                    title = "Грудной отдел",
                                    defaultProperty = "Норма"
                                },
                                lumbar = new
                                {
                                    type = "string",
                                    title = "Поясничный отдел",
                                    defaultProperty = "Норма"
                                },
                                shoulder = new
                                {
                                    type = "string",
                                    title = "Плечевой сустав",
                                    defaultProperty = "Норма"
                                },
                                elbow = new
                                {
                                    type = "string",
                                    title = "Локтевой сустав",
                                    defaultProperty = "Норма"
                                },
                                wrist = new
                                {
                                    type = "string",
                                    title = "Лучезапястный сустав",
                                    defaultProperty = "Норма"
                                },
                                hip = new
                                {
                                    type = "string",
                                    title = "Тазобедренный сустав",
                                    defaultProperty = "Норма"
                                },
                                knee = new
                                {
                                    type = "string",
                                    title = "Коленный сустав",
                                    defaultProperty = "Норма"
                                },
                                ankle = new
                                {
                                    type = "string",
                                    title = "Голеностопный сустав",
                                    defaultProperty = "Норма"
                                }
                            }
                        },
                        deformities = new
                        {
                            type = "string",
                            title = "Деформации",
                            defaultProperty = ""
                        },
                        contractures = new
                        {
                            type = "string",
                            title = "Контрактуры",
                            defaultProperty = ""
                        }
                    }
                },
                icfDiagnosis = new
                {
                    type = "object",
                    title = "МКФ-диагноз",
                    properties = new
                    {
                        bodyFunctions = new
                        {
                            type = "string",
                            title = "Функции организма (b)",
                            defaultProperty = ""
                        },
                        bodyStructures = new
                        {
                            type = "string",
                            title = "Структуры организма (s)",
                            defaultProperty = ""
                        },
                        activities = new
                        {
                            type = "string",
                            title = "Активность (d)",
                            defaultProperty = ""
                        },
                        participation = new
                        {
                            type = "string",
                            title = "Участие (d)",
                            defaultProperty = ""
                        },
                        environmentalFactors = new
                        {
                            type = "string",
                            title = "Факторы окружающей среды (e)",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                },
                recommendations = new
                {
                    type = "string",
                    title = "Рекомендации",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ВРАЧА ФРМ</h2>

<h3>1. Жалобы</h3>
<p><strong>Основная жалоба:</strong> {{complaints.mainComplaint}}</p>
<p><strong>Боль:</strong> {{#complaints.pain.present}}Да{{/complaints.pain.present}}{{^complaints.pain.present}}Нет{{/complaints.pain.present}}</p>
<p><strong>Локализация боли:</strong> {{complaints.pain.location}}</p>
<p><strong>Интенсивность боли (0-10):</strong> {{complaints.pain.intensity}}</p>
<p><strong>Характер боли:</strong> {{complaints.pain.character}}</p>
<p><strong>Функциональные ограничения:</strong> {{complaints.functionalLimitations}}</p>

<h3>2. Витальные показатели</h3>
<p><strong>АД:</strong> {{vitalSigns.bloodPressureSystolic}}/{{vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>ЧСС:</strong> {{vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{vitalSigns.temperature}} °C</p>
<p><strong>ЧДД:</strong> {{vitalSigns.respiratoryRate}} дых/мин</p>
<p><strong>SpO2:</strong> {{vitalSigns.spO2}} %</p>

<h3>3. Неврологический статус</h3>
<p><strong>Сознание:</strong> {{neurologicalStatus.consciousness}}</p>
<p><strong>Сила мышц (0-5):</strong></p>
<ul>
    <li>Правая рука: {{neurologicalStatus.muscleStrength.rightArm}}</li>
    <li>Левая рука: {{neurologicalStatus.muscleStrength.leftArm}}</li>
    <li>Правая нога: {{neurologicalStatus.muscleStrength.rightLeg}}</li>
    <li>Левая нога: {{neurologicalStatus.muscleStrength.leftLeg}}</li>
</ul>
<p><strong>Рефлексы:</strong> {{neurologicalStatus.reflexes}}</p>
<p><strong>Чувствительность:</strong> {{neurologicalStatus.sensitivity}}</p>
<p><strong>Координация:</strong> {{neurologicalStatus.coordination}}</p>

<h3>4. Ортопедический статус</h3>
<p><strong>Амплитуда движений:</strong></p>
<ul>
    <li>Шейный отдел: {{orthopedicStatus.rangeOfMotion.cervical}}</li>
    <li>Грудной отдел: {{orthopedicStatus.rangeOfMotion.thoracic}}</li>
    <li>Поясничный отдел: {{orthopedicStatus.rangeOfMotion.lumbar}}</li>
    <li>Плечевой сустав: {{orthopedicStatus.rangeOfMotion.shoulder}}</li>
    <li>Локтевой сустав: {{orthopedicStatus.rangeOfMotion.elbow}}</li>
    <li>Лучезапястный сустав: {{orthopedicStatus.rangeOfMotion.wrist}}</li>
    <li>Тазобедренный сустав: {{orthopedicStatus.rangeOfMotion.hip}}</li>
    <li>Коленный сустав: {{orthopedicStatus.rangeOfMotion.knee}}</li>
    <li>Голеностопный сустав: {{orthopedicStatus.rangeOfMotion.ankle}}</li>
</ul>
<p><strong>Деформации:</strong> {{orthopedicStatus.deformities}}</p>
<p><strong>Контрактуры:</strong> {{orthopedicStatus.contractures}}</p>

<h3>5. МКФ-диагноз</h3>
<p><strong>Функции организма (b):</strong> {{icfDiagnosis.bodyFunctions}}</p>
<p><strong>Структуры организма (s):</strong> {{icfDiagnosis.bodyStructures}}</p>
<p><strong>Активность (d):</strong> {{icfDiagnosis.activities}}</p>
<p><strong>Участие (d):</strong> {{icfDiagnosis.participation}}</p>
<p><strong>Факторы окружающей среды (e):</strong> {{icfDiagnosis.environmentalFactors}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>

<h3>Рекомендации</h3>
<p>{{recommendations}}</p>";

        return new DocTemplate
        {
            Code = "REHAB_DOCTOR_INITIAL",
            Title = "Первичный осмотр врача ФРМ",
            Description = "Первичный осмотр врача ФРМ с оценкой жалоб, витальных показателей, неврологического и ортопедического статуса, МКФ-диагноза",
            Specialty = AssessmentSpecialty.RehabDoctor,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 20
        };
    }

    private DocTemplate CreateRehabDoctorFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                currentStatus = new
                {
                    type = "object",
                    title = "Текущее состояние",
                    properties = new
                    {
                        functionalImprovement = new
                        {
                            type = "string",
                            title = "Функциональное улучшение",
                            enumValues = new[] { "Значительное", "Умеренное", "Незначительное", "Нет" },
                            defaultProperty = "Незначительное"
                        },
                        painReduction = new
                        {
                            type = "string",
                            title = "Снижение боли",
                            enumValues = new[] { "Значительное", "Умеренное", "Незначительное", "Нет" },
                            defaultProperty = "Незначительное"
                        }
                    }
                },
                vitalSigns = new
                {
                    type = "object",
                    title = "Витальные показатели",
                    properties = new
                    {
                        bloodPressureSystolic = new
                        {
                            type = "integer",
                            title = "АД систолическое (мм рт.ст.)",
                            minimum = 60,
                            maximum = 250,
                            defaultProperty = 120
                        },
                        bloodPressureDiastolic = new
                        {
                            type = "integer",
                            title = "АД диастолическое (мм рт.ст.)",
                            minimum = 40,
                            maximum = 150,
                            defaultProperty = 80
                        },
                        heartRate = new
                        {
                            type = "integer",
                            title = "ЧСС (уд/мин)",
                            minimum = 40,
                            maximum = 200,
                            defaultProperty = 72
                        }
                    }
                },
                neurologicalStatus = new
                {
                    type = "object",
                    title = "Неврологический статус (динамика)",
                    properties = new
                    {
                        muscleStrengthImprovement = new
                        {
                            type = "string",
                            title = "Улучшение силы мышц",
                            enumValues = new[] { "Значительное", "Умеренное", "Незначительное", "Нет" },
                            defaultProperty = "Незначительное"
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                orthopedicStatus = new
                {
                    type = "object",
                    title = "Ортопедический статус (динамика)",
                    properties = new
                    {
                        rangeOfMotionImprovement = new
                        {
                            type = "string",
                            title = "Улучшение амплитуды движений",
                            enumValues = new[] { "Значительное", "Умеренное", "Незначительное", "Нет" },
                            defaultProperty = "Незначительное"
                        },
                        notes = new
                        {
                            type = "string",
                            title = "Примечания",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                },
                recommendations = new
                {
                    type = "string",
                    title = "Рекомендации",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ВРАЧА ФРМ</h2>

<h3>1. Текущее состояние</h3>
<p><strong>Функциональное улучшение:</strong> {{currentStatus.functionalImprovement}}</p>
<p><strong>Снижение боли:</strong> {{currentStatus.painReduction}}</p>

<h3>2. Витальные показатели</h3>
<p><strong>АД:</strong> {{vitalSigns.bloodPressureSystolic}}/{{vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>ЧСС:</strong> {{vitalSigns.heartRate}} уд/мин</p>

<h3>3. Неврологический статус (динамика)</h3>
<p><strong>Улучшение силы мышц:</strong> {{neurologicalStatus.muscleStrengthImprovement}}</p>
<p><strong>Примечания:</strong> {{neurologicalStatus.notes}}</p>

<h3>4. Ортопедический статус (динамика)</h3>
<p><strong>Улучшение амплитуды движений:</strong> {{orthopedicStatus.rangeOfMotionImprovement}}</p>
<p><strong>Примечания:</strong> {{orthopedicStatus.notes}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>

<h3>Рекомендации</h3>
<p>{{recommendations}}</p>";

        return new DocTemplate
        {
            Code = "REHAB_DOCTOR_FOLLOWUP",
            Title = "Повторный осмотр врача ФРМ",
            Description = "Повторный осмотр врача ФРМ с оценкой динамики",
            Specialty = AssessmentSpecialty.RehabDoctor,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 21
        };
    }

    private DocTemplate CreateRehabDoctorDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                finalAssessment = new
                {
                    type = "object",
                    title = "Итоговая оценка",
                    properties = new
                    {
                        functionalStatus = new
                        {
                            type = "string",
                            title = "Функциональное состояние",
                            enumValues = new[] { "Восстановлено", "Значительное улучшение", "Умеренное улучшение", "Без изменений" },
                            defaultProperty = "Умеренное улучшение"
                        },
                        achievedGoals = new
                        {
                            type = "string",
                            title = "Достигнутые цели",
                            defaultProperty = ""
                        },
                        remainingIssues = new
                        {
                            type = "string",
                            title = "Оставшиеся проблемы",
                            defaultProperty = ""
                        }
                    }
                },
                recommendations = new
                {
                    type = "object",
                    title = "Рекомендации",
                    properties = new
                    {
                        homeExercises = new
                        {
                            type = "string",
                            title = "Домашние упражнения",
                            defaultProperty = ""
                        },
                        followUp = new
                        {
                            type = "string",
                            title = "Дальнейшее наблюдение",
                            defaultProperty = ""
                        },
                        medications = new
                        {
                            type = "string",
                            title = "Медикаментозная терапия",
                            defaultProperty = ""
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ВРАЧА ФРМ</h2>

<h3>1. Итоговая оценка</h3>
<p><strong>Функциональное состояние:</strong> {{finalAssessment.functionalStatus}}</p>
<p><strong>Достигнутые цели:</strong> {{finalAssessment.achievedGoals}}</p>
<p><strong>Оставшиеся проблемы:</strong> {{finalAssessment.remainingIssues}}</p>

<h3>2. Рекомендации</h3>
<p><strong>Домашние упражнения:</strong> {{recommendations.homeExercises}}</p>
<p><strong>Дальнейшее наблюдение:</strong> {{recommendations.followUp}}</p>
<p><strong>Медикаментозная терапия:</strong> {{recommendations.medications}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>";

        return new DocTemplate
        {
            Code = "REHAB_DOCTOR_DISCHARGE",
            Title = "Заключительный осмотр врача ФРМ",
            Description = "Заключительный осмотр врача ФРМ с итоговой оценкой и рекомендациями",
            Specialty = AssessmentSpecialty.RehabDoctor,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 22
        };
    }

    #endregion

    #region Эрготерапевт (Ergotherapist)

    private DocTemplate CreateErgotherapistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                dailyLivingActivities = new
                {
                    type = "object",
                    title = "Повседневная жизнедеятельность",
                    properties = new
                    {
                        selfCare = new
                        {
                            type = "string",
                            title = "Самообслуживание",
                            enumValues = new[] { "Независимо", "С минимальной помощью", "С помощью", "Зависим" },
                            defaultProperty = "Независимо"
                        },
                        mobility = new
                        {
                            type = "string",
                            title = "Мобильность",
                            enumValues = new[] { "Независимо", "С минимальной помощью", "С помощью", "Зависим" },
                            defaultProperty = "Независимо"
                        },
                        householdActivities = new
                        {
                            type = "string",
                            title = "Домашние дела",
                            enumValues = new[] { "Независимо", "С минимальной помощью", "С помощью", "Зависим" },
                            defaultProperty = "Независимо"
                        }
                    }
                },
                fineMotorSkills = new
                {
                    type = "object",
                    title = "Мелкая моторика",
                    properties = new
                    {
                        grip = new
                        {
                            type = "string",
                            title = "Захват",
                            enumValues = new[] { "Норма", "Снижен", "Нарушен" },
                            defaultProperty = "Норма"
                        },
                        precision = new
                        {
                            type = "string",
                            title = "Точность движений",
                            enumValues = new[] { "Норма", "Снижена", "Нарушена" },
                            defaultProperty = "Норма"
                        },
                        coordination = new
                        {
                            type = "string",
                            title = "Координация",
                            enumValues = new[] { "Норма", "Снижена", "Нарушена" },
                            defaultProperty = "Норма"
                        }
                    }
                },
                cognitiveFunctions = new
                {
                    type = "object",
                    title = "Когнитивные функции",
                    properties = new
                    {
                        planning = new
                        {
                            type = "string",
                            title = "Планирование",
                            enumValues = new[] { "Норма", "Снижено", "Нарушено" },
                            defaultProperty = "Норма"
                        },
                        problemSolving = new
                        {
                            type = "string",
                            title = "Решение проблем",
                            enumValues = new[] { "Норма", "Снижено", "Нарушено" },
                            defaultProperty = "Норма"
                        },
                        memory = new
                        {
                            type = "string",
                            title = "Память",
                            enumValues = new[] { "Норма", "Снижена", "Нарушена" },
                            defaultProperty = "Норма"
                        }
                    }
                },
                conclusion = new
                {
                    type = "string",
                    title = "Заключение",
                    defaultProperty = ""
                },
                recommendations = new
                {
                    type = "string",
                    title = "Рекомендации",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ЭРГОТЕРАПЕВТА</h2>

<h3>1. Повседневная жизнедеятельность</h3>
<p><strong>Самообслуживание:</strong> {{dailyLivingActivities.selfCare}}</p>
<p><strong>Мобильность:</strong> {{dailyLivingActivities.mobility}}</p>
<p><strong>Домашние дела:</strong> {{dailyLivingActivities.householdActivities}}</p>

<h3>2. Мелкая моторика</h3>
<p><strong>Захват:</strong> {{fineMotorSkills.grip}}</p>
<p><strong>Точность движений:</strong> {{fineMotorSkills.precision}}</p>
<p><strong>Координация:</strong> {{fineMotorSkills.coordination}}</p>

<h3>3. Когнитивные функции</h3>
<p><strong>Планирование:</strong> {{cognitiveFunctions.planning}}</p>
<p><strong>Решение проблем:</strong> {{cognitiveFunctions.problemSolving}}</p>
<p><strong>Память:</strong> {{cognitiveFunctions.memory}}</p>

<h3>Заключение</h3>
<p>{{conclusion}}</p>

<h3>Рекомендации</h3>
<p>{{recommendations}}</p>";

        return new DocTemplate
        {
            Code = "ERGO_INITIAL",
            Title = "Первичный осмотр эрготерапевта",
            Description = "Первичный осмотр эрготерапевта с оценкой повседневной жизнедеятельности, мелкой моторики и когнитивных функций",
            Specialty = AssessmentSpecialty.Ergotherapist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 30
        };
    }

    #endregion

    #region Новые шаблоны (Advanced Templates)

    private DocTemplate CreateOrthopedistPrimaryTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                visit_type = new
                {
                    type = "string",
                    title = "Вид приема",
                    enumValues = new[] { "Первичный", "Повторный" },
                    defaultProperty = "Первичный"
                },
                complaints_description = new
                {
                    type = "string",
                    title = "Жалобы",
                    defaultProperty = ""
                },
                vas_scale = new
                {
                    type = "integer",
                    title = "Уровень боли (ВАШ)",
                    minimum = 0,
                    maximum = 10,
                    defaultProperty = 0
                },
                anamnesis_notes = new
                {
                    type = "string",
                    title = "Анамнез заболевания",
                    defaultProperty = ""
                },
                objective_status = new
                {
                    type = "object",
                    title = "Объективный статус",
                    properties = new
                    {
                        gait = new
                        {
                            type = "string",
                            title = "Походка",
                            enumValues = new[] { "Норма", "Хромота", "С опорой" },
                            defaultProperty = "Норма"
                        },
                        limb_axis = new
                        {
                            type = "string",
                            title = "Ось конечности",
                            enumValues = new[] { "Правильная", "Вальгусная", "Варусная" },
                            defaultProperty = "Правильная"
                        }
                    }
                },
                rom_shoulder_flex = new
                {
                    type = "number",
                    title = "Плечо: Сгибание (град)",
                    defaultProperty = 0
                },
                rom_knee_flex = new
                {
                    type = "number",
                    title = "Колено: Сгибание (град)",
                    defaultProperty = 0
                },
                diagnosis_icd = new
                {
                    type = "string",
                    title = "Код МКБ-10",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>Осмотр ортопеда-травматолога</h2>
<h3>Жалобы</h3>
<p>{{complaints_description}}</p>
<h3>Уровень боли (ВАШ)</h3>
<p>{{vas_scale}}/10</p>
<h3>Анамнез заболевания</h3>
<p>{{anamnesis_notes}}</p>
<h3>Объективный статус</h3>
<p><strong>Походка:</strong> {{objective_status.gait}}</p>
<p><strong>Ось конечности:</strong> {{objective_status.limb_axis}}</p>
<h3>Объем движений</h3>
<p><strong>Плечо: Сгибание:</strong> {{rom_shoulder_flex}}°</p>
<p><strong>Колено: Сгибание:</strong> {{rom_knee_flex}}°</p>
<h3>Диагноз (МКБ-10)</h3>
<p>{{diagnosis_icd}}</p>";

        return new DocTemplate
        {
            Code = "ORTHO_PRIMARY",
            Title = "Первичный осмотр ортопеда-травматолога",
            Description = "Первичный осмотр ортопеда-травматолога с оценкой жалоб, анамнеза, объективного статуса, объема движений и постановкой диагноза. Соответствует федеральным стандартам РФ в области здравоохранения.",
            Specialty = AssessmentSpecialty.Orthopedist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 40
        };
    }

    private DocTemplate CreateNeurologistPrimaryTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                consciousness = new
                {
                    type = "string",
                    title = "Сознание",
                    enumValues = new[] { "Ясное", "Сопор", "Кома" },
                    defaultProperty = "Ясное"
                },
                cranial_nerves_description = new
                {
                    type = "string",
                    title = "Черепно-мозговые нервы",
                    defaultProperty = ""
                },
                motor_system = new
                {
                    type = "object",
                    title = "Двигательная система",
                    properties = new
                    {
                        muscle_strength_right = new
                        {
                            type = "integer",
                            title = "Мышечная сила справа (0-5)",
                            minimum = 0,
                            maximum = 5,
                            defaultProperty = 5
                        },
                        muscle_strength_left = new
                        {
                            type = "integer",
                            title = "Мышечная сила слева (0-5)",
                            minimum = 0,
                            maximum = 5,
                            defaultProperty = 5
                        },
                        tone_ashworth = new
                        {
                            type = "string",
                            title = "Тонус (шкала Эшворта)",
                            enumValues = new[] { "0", "1", "1+", "2", "3", "4" },
                            defaultProperty = "0"
                        }
                    }
                },
                romberg_test = new
                {
                    type = "string",
                    title = "Проба Ромберга",
                    enumValues = new[] { "Устойчив", "Неустойчив", "Падает" },
                    defaultProperty = "Устойчив"
                },
                pelvic_functions = new
                {
                    type = "string",
                    title = "Тазовые функции",
                    enumValues = new[] { "Контролирует", "Задержка", "Недержание" },
                    defaultProperty = "Контролирует"
                }
            }
        };

        var printTemplate = @"<h2>Осмотр невролога</h2>
<h3>Сознание</h3>
<p>{{consciousness}}</p>
<h3>Черепно-мозговые нервы</h3>
<p>{{cranial_nerves_description}}</p>
<h3>Двигательная система</h3>
<p><strong>Мышечная сила справа:</strong> {{motor_system.muscle_strength_right}}/5</p>
<p><strong>Мышечная сила слева:</strong> {{motor_system.muscle_strength_left}}/5</p>
<p><strong>Тонус (Эшворт):</strong> {{motor_system.tone_ashworth}}</p>
<h3>Координация</h3>
<p><strong>Проба Ромберга:</strong> {{romberg_test}}</p>
<h3>Тазовые функции</h3>
<p>{{pelvic_functions}}</p>";

        return new DocTemplate
        {
            Code = "NEURO_PRIMARY",
            Title = "Первичный осмотр невролога",
            Description = "Первичный осмотр невролога с оценкой сознания, черепно-мозговых нервов, двигательной системы, координации и тазовых функций. Соответствует федеральным стандартам РФ в области здравоохранения.",
            Specialty = AssessmentSpecialty.Neurologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 41
        };
    }

    private DocTemplate CreateFRMPrimaryTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                icf_b_domain = new
                {
                    type = "string",
                    title = "МКФ: Функции (b)",
                    defaultProperty = ""
                },
                icf_d_domain = new
                {
                    type = "string",
                    title = "МКФ: Активность (d)",
                    defaultProperty = ""
                },
                rehab_potential = new
                {
                    type = "string",
                    title = "Реабилитационный потенциал",
                    enumValues = new[] { "Высокий", "Средний", "Низкий", "Отсутствует" },
                    defaultProperty = "Средний"
                },
                goal_short_description = new
                {
                    type = "string",
                    title = "Краткосрочная цель (SMART)",
                    defaultProperty = ""
                },
                goal_long_description = new
                {
                    type = "string",
                    title = "Долгосрочная цель",
                    defaultProperty = ""
                },
                scale_rankin = new
                {
                    type = "integer",
                    title = "Шкала Рэнкина (0-6)",
                    minimum = 0,
                    maximum = 6,
                    defaultProperty = 0
                }
            }
        };

        var printTemplate = @"<h2>Осмотр врача ФРМ (расширенный)</h2>
<h3>МКФ классификация</h3>
<p><strong>Функции (b):</strong> {{icf_b_domain}}</p>
<p><strong>Активность (d):</strong> {{icf_d_domain}}</p>
<h3>Реабилитационный потенциал</h3>
<p>{{rehab_potential}}</p>
<h3>Цели реабилитации</h3>
<p><strong>Краткосрочная (SMART):</strong> {{goal_short_description}}</p>
<p><strong>Долгосрочная:</strong> {{goal_long_description}}</p>
<h3>Шкала Рэнкина</h3>
<p>{{scale_rankin}}/6</p>";

        return new DocTemplate
        {
            Code = "FRM_PRIMARY",
            Title = "Первичный осмотр врача ФРМ (расширенный)",
            Description = "Расширенный первичный осмотр врача ФРМ с МКФ классификацией, оценкой реабилитационного потенциала, постановкой SMART целей и использованием шкалы Рэнкина",
            Specialty = AssessmentSpecialty.RehabDoctor,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 42
        };
    }

    private DocTemplate CreatePediatricianPrimaryTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                birth_history_notes = new
                {
                    type = "string",
                    title = "Анамнез рождения",
                    defaultProperty = ""
                },
                vaccination_status = new
                {
                    type = "string",
                    title = "Вакцинация",
                    enumValues = new[] { "По календарю", "Медотвод", "Отказ" },
                    defaultProperty = "По календарю"
                },
                anthropometry = new
                {
                    type = "object",
                    title = "Антропометрия",
                    properties = new
                    {
                        height_cm = new
                        {
                            type = "number",
                            title = "Рост (см)",
                            defaultProperty = 0
                        },
                        weight_kg = new
                        {
                            type = "number",
                            title = "Вес (кг)",
                            defaultProperty = 0
                        },
                        head_circ_cm = new
                        {
                            type = "number",
                            title = "Окружность головы (см)",
                            defaultProperty = 0
                        }
                    }
                },
                physical_dev = new
                {
                    type = "string",
                    title = "Физическое развитие",
                    enumValues = new[] { "Соответствует", "Опережает", "Отстает" },
                    defaultProperty = "Соответствует"
                },
                skin_condition = new
                {
                    type = "string",
                    title = "Состояние кожных покровов",
                    defaultProperty = ""
                }
            }
        };

        var printTemplate = @"<h2>Осмотр педиатра</h2>
<h3>Анамнез рождения</h3>
<p>{{birth_history_notes}}</p>
<h3>Вакцинация</h3>
<p>{{vaccination_status}}</p>
<h3>Антропометрия</h3>
<p><strong>Рост:</strong> {{anthropometry.height_cm}} см</p>
<p><strong>Вес:</strong> {{anthropometry.weight_kg}} кг</p>
<p><strong>Окружность головы:</strong> {{anthropometry.head_circ_cm}} см</p>
<h3>Физическое развитие</h3>
<p>{{physical_dev}}</p>
<h3>Состояние кожных покровов</h3>
<p>{{skin_condition}}</p>";

        return new DocTemplate
        {
            Code = "PEDIATRIC_PRIMARY",
            Title = "Первичный осмотр педиатра",
            Description = "Первичный осмотр педиатра с оценкой анамнеза рождения, вакцинации, антропометрии, физического развития и состояния кожных покровов. Соответствует федеральным стандартам РФ в области здравоохранения.",
            Specialty = AssessmentSpecialty.Pediatrician,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 43
        };
    }

    private DocTemplate CreateTherapistPrimaryTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                vitals = new
                {
                    type = "object",
                    title = "Показатели жизнедеятельности",
                    properties = new
                    {
                        bp_systolic = new
                        {
                            type = "number",
                            title = "АД систолическое (мм рт.ст.)",
                            defaultProperty = 120
                        },
                        bp_diastolic = new
                        {
                            type = "number",
                            title = "АД диастолическое (мм рт.ст.)",
                            defaultProperty = 80
                        },
                        hr_bpm = new
                        {
                            type = "number",
                            title = "ЧСС (уд/мин)",
                            defaultProperty = 70
                        },
                        spo2 = new
                        {
                            type = "number",
                            title = "SpO2 (%)",
                            minimum = 0,
                            maximum = 100,
                            defaultProperty = 98
                        }
                    }
                },
                respiratory_system = new
                {
                    type = "string",
                    title = "Дыхательная система",
                    defaultProperty = ""
                },
                cardio_system = new
                {
                    type = "string",
                    title = "Сердечно-сосудистая система",
                    defaultProperty = ""
                },
                rehab_contraindications = new
                {
                    type = "boolean",
                    title = "Противопоказания к реабилитации выявлены?",
                    defaultProperty = false
                }
            }
        };

        var printTemplate = @"<h2>Осмотр терапевта</h2>
<h3>Показатели жизнедеятельности</h3>
<p><strong>АД:</strong> {{vitals.bp_systolic}}/{{vitals.bp_diastolic}} мм рт.ст.</p>
<p><strong>ЧСС:</strong> {{vitals.hr_bpm}} уд/мин</p>
<p><strong>SpO2:</strong> {{vitals.spo2}}%</p>
<h3>Дыхательная система</h3>
<p>{{respiratory_system}}</p>
<h3>Сердечно-сосудистая система</h3>
<p>{{cardio_system}}</p>
<h3>Противопоказания к реабилитации</h3>
<p>{{#rehab_contraindications}}Да{{/rehab_contraindications}}{{^rehab_contraindications}}Нет{{/rehab_contraindications}}</p>";

        return new DocTemplate
        {
            Code = "THERAPIST_PRIMARY",
            Title = "Первичный осмотр терапевта",
            Description = "Первичный осмотр терапевта с оценкой показателей жизнедеятельности, дыхательной и сердечно-сосудистой систем, выявлением противопоказаний к реабилитации. Соответствует федеральным стандартам РФ в области здравоохранения.",
            Specialty = AssessmentSpecialty.Therapist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 44
        };
    }

    private DocTemplate CreateMDTFullTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                psych_status_notes = new
                {
                    type = "string",
                    title = "Психический статус",
                    defaultProperty = ""
                },
                hads_score_anxiety = new
                {
                    type = "integer",
                    title = "HADS: Тревога (0-21)",
                    minimum = 0,
                    maximum = 21,
                    defaultProperty = 0
                },
                hads_score_depression = new
                {
                    type = "integer",
                    title = "HADS: Депрессия (0-21)",
                    minimum = 0,
                    maximum = 21,
                    defaultProperty = 0
                },
                speech_function = new
                {
                    type = "string",
                    title = "Речевая функция",
                    enumValues = new[] { "Норма", "Афазия", "Дизартрия" },
                    defaultProperty = "Норма"
                },
                swallowing = new
                {
                    type = "string",
                    title = "Глотание",
                    enumValues = new[] { "Норма", "Дисфагия" },
                    defaultProperty = "Норма"
                }
            }
        };

        var printTemplate = @"<h2>МДТ оценка (междисциплинарная команда)</h2>
<h3>Психический статус</h3>
<p>{{psych_status_notes}}</p>
<h3>Шкала HADS</h3>
<p><strong>Тревога:</strong> {{hads_score_anxiety}}/21</p>
<p><strong>Депрессия:</strong> {{hads_score_depression}}/21</p>
<h3>Речевая функция</h3>
<p>{{speech_function}}</p>
<h3>Глотание</h3>
<p>{{swallowing}}</p>";

        return new DocTemplate
        {
            Code = "MDT_FULL",
            Title = "МДТ оценка (междисциплинарная команда)",
            Description = "Комплексная междисциплинарная оценка с использованием шкалы HADS, оценкой речевой функции и глотания",
            Specialty = AssessmentSpecialty.Psychologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 45
        };
    }

    #endregion

    #region Расширенные шаблоны для всех специалистов

    // ============================================
    // НЕВРОЛОГ - ВЗРОСЛЫЙ
    // ============================================

    private DocTemplate CreateNeurologistAdultInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба", defaultProperty = "" },
                        neurologicalSymptoms = new { type = "string", title = "Неврологические симптомы", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "Перенесенные заболевания ЦНС", defaultProperty = "" },
                        familyNeurologicalHistory = new { type = "string", title = "Семейный неврологический анамнез", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые препараты (нейротропные)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (вредные привычки, образ жизни)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое", "крайне тяжелое" }, defaultProperty = "удовлетворительное" },
                                consciousness = new { type = "string", title = "Сознание", enumValues = new[] { "ясное", "оглушение", "сопор", "кома" }, defaultProperty = "ясное" },
                                mentalStatus = new { type = "string", title = "Психический статус", defaultProperty = "" }
                            }
                        },
                        neurologicalExamination = new
                        {
                            type = "object",
                            title = "Неврологический осмотр",
                            properties = new
                            {
                                speech = new { type = "string", title = "Речь", enumValues = new[] { "сохранена", "дизартрия", "афазия моторная", "афазия сенсорная", "афазия смешанная" }, defaultProperty = "сохранена" },
                                cranialNerves = new
                                {
                                    type = "object",
                                    title = "Черепно-мозговые нервы (I-XII)",
                                    properties = new
                                    {
                                        I_olfactory = new { type = "string", title = "I (обонятельный)", enumValues = new[] { "норма", "снижено", "отсутствует" }, defaultProperty = "норма" },
                                        II_visual = new { type = "string", title = "II (зрительный)", enumValues = new[] { "норма", "снижено", "отсутствует" }, defaultProperty = "норма" },
                                        III_IV_VI_oculomotor = new { type = "string", title = "III, IV, VI (глазодвигательные)", enumValues = new[] { "норма", "нарушено" }, defaultProperty = "норма" },
                                        V_trigeminal = new { type = "string", title = "V (тройничный)", enumValues = new[] { "норма", "нарушено" }, defaultProperty = "норма" },
                                        VII_facial = new { type = "string", title = "VII (лицевой)", enumValues = new[] { "норма", "парез", "паралич" }, defaultProperty = "норма" },
                                        VIII_vestibulocochlear = new { type = "string", title = "VIII (преддверно-улитковый)", enumValues = new[] { "норма", "нарушено" }, defaultProperty = "норма" },
                                        IX_X_glossopharyngeal = new { type = "string", title = "IX, X (языкоглоточный, блуждающий)", enumValues = new[] { "норма", "нарушено" }, defaultProperty = "норма" },
                                        XI_accessory = new { type = "string", title = "XI (добавочный)", enumValues = new[] { "норма", "нарушено" }, defaultProperty = "норма" },
                                        XII_hypoglossal = new { type = "string", title = "XII (подъязычный)", enumValues = new[] { "норма", "отклонение языка" }, defaultProperty = "норма" }
                                    }
                                },
                                motorFunction = new
                                {
                                    type = "object",
                                    title = "Двигательная функция",
                                    properties = new
                                    {
                                        muscleStrengthRightArm = new { type = "integer", title = "Сила мышц правой руки (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        muscleStrengthLeftArm = new { type = "integer", title = "Сила мышц левой руки (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        muscleStrengthRightLeg = new { type = "integer", title = "Сила мышц правой ноги (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        muscleStrengthLeftLeg = new { type = "integer", title = "Сила мышц левой ноги (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        muscleTone = new { type = "string", title = "Мышечный тонус", enumValues = new[] { "норма", "повышен", "снижен", "неравномерный" }, defaultProperty = "норма" },
                                        toneAshworth = new { type = "string", title = "Тонус (шкала Эшворта)", enumValues = new[] { "0", "1", "1+", "2", "3", "4" }, defaultProperty = "0" },
                                        reflexes = new { type = "string", title = "Сухожильные рефлексы", enumValues = new[] { "норма", "повышены", "снижены", "отсутствуют", "асимметрия" }, defaultProperty = "норма" },
                                        pathologicalReflexes = new { type = "string", title = "Патологические рефлексы (Бабинского, Россолимо и др.)", defaultProperty = "" }
                                    }
                                },
                                sensation = new
                                {
                                    type = "object",
                                    title = "Чувствительность",
                                    properties = new
                                    {
                                        superficial = new { type = "string", title = "Поверхностная (болевая, тактильная, температурная)", enumValues = new[] { "норма", "снижена", "отсутствует", "гиперестезия" }, defaultProperty = "норма" },
                                        deep = new { type = "string", title = "Глубокая (проприоцептивная, вибрационная)", enumValues = new[] { "норма", "снижена", "отсутствует" }, defaultProperty = "норма" },
                                        localization = new { type = "string", title = "Локализация нарушений чувствительности", defaultProperty = "" }
                                    }
                                },
                                coordination = new
                                {
                                    type = "object",
                                    title = "Координация движений",
                                    properties = new
                                    {
                                        rombergTest = new { type = "string", title = "Проба Ромберга", enumValues = new[] { "устойчив", "неустойчив", "падает" }, defaultProperty = "устойчив" },
                                        fingerNoseTest = new { type = "string", title = "Пальце-носовая проба", enumValues = new[] { "выполняет", "неточность", "не выполняет", "интенционный тремор" }, defaultProperty = "выполняет" },
                                        heelKneeTest = new { type = "string", title = "Пяточно-коленная проба", enumValues = new[] { "выполняет", "неточность", "не выполняет" }, defaultProperty = "выполняет" },
                                        gait = new { type = "string", title = "Походка", enumValues = new[] { "норма", "атактическая", "спастическая", "паретическая", "нарушена" }, defaultProperty = "норма" },
                                        balance = new { type = "string", title = "Равновесие", defaultProperty = "" }
                                    }
                                },
                                meningealSigns = new { type = "string", title = "Менингеальные знаки (ригидность затылочных мышц, симптомы Кернига, Брудзинского)", defaultProperty = "" },
                                pelvicFunctions = new { type = "string", title = "Тазовые функции", enumValues = new[] { "контролирует", "задержка", "недержание", "императивные позывы" }, defaultProperty = "контролирует" },
                                cognitiveFunctions = new
                                {
                                    type = "object",
                                    title = "Когнитивные функции",
                                    properties = new
                                    {
                                        memory = new { type = "string", title = "Память", enumValues = new[] { "норма", "снижена", "нарушена" }, defaultProperty = "норма" },
                                        attention = new { type = "string", title = "Внимание", enumValues = new[] { "норма", "снижено", "нарушено" }, defaultProperty = "норма" },
                                        orientation = new { type = "string", title = "Ориентация (времени, месте, собственной личности)", enumValues = new[] { "полная", "частичная", "дезориентация" }, defaultProperty = "полная" }
                                    }
                                }
                            }
                        },
                        additionalStudies = new
                        {
                            type = "object",
                            title = "Дополнительные исследования",
                            properties = new
                            {
                                imagingResults = new { type = "string", title = "Результаты нейровизуализации (КТ, МРТ головного/спинного мозга)", defaultProperty = "" },
                                neurophysiologicalTests = new { type = "string", title = "Нейрофизиологические исследования (ЭЭГ, ЭМГ, ЭНМГ, ВП)", defaultProperty = "" },
                                laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной неврологический диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        syndrome = new { type = "string", title = "Неврологический синдром", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План неврологического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Нейротропные препараты (название, дозировка, режим приема)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (ЛФК, массаж, физиотерапия и др.)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР НЕВРОЛОГА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Неврологические симптомы:</strong> {{subjective.neurologicalSymptoms}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>
<p><strong>Перенесенные заболевания ЦНС:</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Семейный неврологический анамнез:</strong> {{subjective.familyNeurologicalHistory}}</p>
<p><strong>Принимаемые препараты (нейротропные):</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Сознание:</strong> {{objective.generalExamination.consciousness}}</p>
<p><strong>Психический статус:</strong> {{objective.generalExamination.mentalStatus}}</p>

<h4>Неврологический осмотр</h4>
<p><strong>Речь:</strong> {{objective.neurologicalExamination.speech}}</p>

<h5>Черепно-мозговые нервы (I-XII)</h5>
<p><strong>I (обонятельный):</strong> {{objective.neurologicalExamination.cranialNerves.I_olfactory}}</p>
<p><strong>II (зрительный):</strong> {{objective.neurologicalExamination.cranialNerves.II_visual}}</p>
<p><strong>III, IV, VI (глазодвигательные):</strong> {{objective.neurologicalExamination.cranialNerves.III_IV_VI_oculomotor}}</p>
<p><strong>V (тройничный):</strong> {{objective.neurologicalExamination.cranialNerves.V_trigeminal}}</p>
<p><strong>VII (лицевой):</strong> {{objective.neurologicalExamination.cranialNerves.VII_facial}}</p>
<p><strong>VIII (преддверно-улитковый):</strong> {{objective.neurologicalExamination.cranialNerves.VIII_vestibulocochlear}}</p>
<p><strong>IX, X (языкоглоточный, блуждающий):</strong> {{objective.neurologicalExamination.cranialNerves.IX_X_glossopharyngeal}}</p>
<p><strong>XI (добавочный):</strong> {{objective.neurologicalExamination.cranialNerves.XI_accessory}}</p>
<p><strong>XII (подъязычный):</strong> {{objective.neurologicalExamination.cranialNerves.XII_hypoglossal}}</p>

<h5>Двигательная функция</h5>
<p><strong>Сила мышц:</strong> Правая рука {{objective.neurologicalExamination.motorFunction.muscleStrengthRightArm}}/5, Левая рука {{objective.neurologicalExamination.motorFunction.muscleStrengthLeftArm}}/5</p>
<p><strong>Сила мышц:</strong> Правая нога {{objective.neurologicalExamination.motorFunction.muscleStrengthRightLeg}}/5, Левая нога {{objective.neurologicalExamination.motorFunction.muscleStrengthLeftLeg}}/5</p>
<p><strong>Мышечный тонус:</strong> {{objective.neurologicalExamination.motorFunction.muscleTone}}</p>
<p><strong>Тонус (шкала Эшворта):</strong> {{objective.neurologicalExamination.motorFunction.toneAshworth}}</p>
<p><strong>Сухожильные рефлексы:</strong> {{objective.neurologicalExamination.motorFunction.reflexes}}</p>
<p><strong>Патологические рефлексы:</strong> {{objective.neurologicalExamination.motorFunction.pathologicalReflexes}}</p>

<h5>Чувствительность</h5>
<p><strong>Поверхностная:</strong> {{objective.neurologicalExamination.sensation.superficial}}</p>
<p><strong>Глубокая:</strong> {{objective.neurologicalExamination.sensation.deep}}</p>
<p><strong>Локализация нарушений:</strong> {{objective.neurologicalExamination.sensation.localization}}</p>

<h5>Координация движений</h5>
<p><strong>Проба Ромберга:</strong> {{objective.neurologicalExamination.coordination.rombergTest}}</p>
<p><strong>Пальце-носовая проба:</strong> {{objective.neurologicalExamination.coordination.fingerNoseTest}}</p>
<p><strong>Пяточно-коленная проба:</strong> {{objective.neurologicalExamination.coordination.heelKneeTest}}</p>
<p><strong>Походка:</strong> {{objective.neurologicalExamination.coordination.gait}}</p>
<p><strong>Равновесие:</strong> {{objective.neurologicalExamination.coordination.balance}}</p>

<p><strong>Менингеальные знаки:</strong> {{objective.neurologicalExamination.meningealSigns}}</p>
<p><strong>Тазовые функции:</strong> {{objective.neurologicalExamination.pelvicFunctions}}</p>

<h5>Когнитивные функции</h5>
<p><strong>Память:</strong> {{objective.neurologicalExamination.cognitiveFunctions.memory}}</p>
<p><strong>Внимание:</strong> {{objective.neurologicalExamination.cognitiveFunctions.attention}}</p>
<p><strong>Ориентация:</strong> {{objective.neurologicalExamination.cognitiveFunctions.orientation}}</p>

<h4>Дополнительные исследования</h4>
<p><strong>Результаты нейровизуализации (КТ, МРТ):</strong> {{objective.additionalStudies.imagingResults}}</p>
<p><strong>Нейрофизиологические исследования (ЭЭГ, ЭМГ, ЭНМГ, ВП):</strong> {{objective.additionalStudies.neurophysiologicalTests}}</p>
<p><strong>Результаты лабораторных исследований:</strong> {{objective.additionalStudies.laboratoryResults}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной неврологический диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Неврологический синдром:</strong> {{assessment.syndrome}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План неврологического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Нейротропные препараты:</strong> {{plan.medications}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "NEURO_ADULT_INITIAL",
            Title = "Первичный осмотр невролога (взрослый)",
            Description = "Первичный осмотр невролога для взрослых пациентов. Соответствует федеральным стандартам РФ. Включает оценку черепно-мозговых нервов, двигательной системы, чувствительности, координации, когнитивных функций.",
            Specialty = AssessmentSpecialty.Neurologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 50
        };
    }

    private DocTemplate CreateNeurologistAdultFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        sideEffects = new { type = "string", title = "Побочные эффекты от лечения", defaultProperty = "" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        neurologicalStatusChanges = new { type = "string", title = "Динамика неврологического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        motorSystemCurrent = new
                        {
                            type = "object",
                            title = "Двигательная система (текущее состояние)",
                            properties = new
                            {
                                muscleStrengthRightArm = new { type = "integer", title = "Сила мышц правой руки (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                muscleStrengthLeftArm = new { type = "integer", title = "Сила мышц левой руки (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                muscleStrengthRightLeg = new { type = "integer", title = "Сила мышц правой ноги (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                muscleStrengthLeftLeg = new { type = "integer", title = "Сила мышц левой ноги (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                toneAshworth = new { type = "string", title = "Тонус (шкала Эшворта)", enumValues = new[] { "0", "1", "1+", "2", "3", "4" }, defaultProperty = "0" },
                                reflexes = new { type = "string", title = "Сухожильные рефлексы", enumValues = new[] { "норма", "повышены", "снижены", "отсутствуют" }, defaultProperty = "норма" }
                            }
                        },
                        cognitiveFunctionsCurrent = new
                        {
                            type = "object",
                            title = "Когнитивные функции (текущее состояние)",
                            properties = new
                            {
                                memory = new { type = "string", title = "Память", enumValues = new[] { "норма", "снижена", "нарушена", "улучшение", "ухудшение" }, defaultProperty = "норма" },
                                attention = new { type = "string", title = "Внимание", enumValues = new[] { "норма", "снижено", "нарушено", "улучшение", "ухудшение" }, defaultProperty = "норма" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР НЕВРОЛОГА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Побочные эффекты от лечения:</strong> {{subjective.sideEffects}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Динамика неврологического статуса</h4>
<p>{{objective.neurologicalStatusChanges}}</p>

<h4>Двигательная система (текущее состояние)</h4>
<p><strong>Сила мышц:</strong> Правая рука {{objective.motorSystemCurrent.muscleStrengthRightArm}}/5, Левая рука {{objective.motorSystemCurrent.muscleStrengthLeftArm}}/5</p>
<p><strong>Сила мышц:</strong> Правая нога {{objective.motorSystemCurrent.muscleStrengthRightLeg}}/5, Левая нога {{objective.motorSystemCurrent.muscleStrengthLeftLeg}}/5</p>
<p><strong>Тонус (шкала Эшворта):</strong> {{objective.motorSystemCurrent.toneAshworth}}</p>
<p><strong>Сухожильные рефлексы:</strong> {{objective.motorSystemCurrent.reflexes}}</p>

<h4>Когнитивные функции (текущее состояние)</h4>
<p><strong>Память:</strong> {{objective.cognitiveFunctionsCurrent.memory}}</p>
<p><strong>Внимание:</strong> {{objective.cognitiveFunctionsCurrent.attention}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "NEURO_ADULT_FOLLOWUP",
            Title = "Повторный осмотр невролога (взрослый)",
            Description = "Повторный осмотр невролога для взрослых пациентов. Оценка динамики состояния и эффективности лечения.",
            Specialty = AssessmentSpecialty.Neurologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 51
        };
    }

    private DocTemplate CreateNeurologistAdultDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы пациента", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        finalNeurologicalStatus = new { type = "string", title = "Итоговый неврологический статус (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new { type = "string", title = "Функциональный исход (улучшение, стабилизация, ухудшение)", enumValues = new[] { "значительное улучшение", "умеренное улучшение", "стабилизация", "ухудшение" }, defaultProperty = "умеренное улучшение" }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (ЛФК, массаж, физиотерапия и др.)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР НЕВРОЛОГА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы пациента:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Итоговый неврологический статус</h4>
<p>{{objective.finalNeurologicalStatus}}</p>
<p><strong>Функциональный исход:</strong> {{objective.functionalOutcome}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "NEURO_ADULT_DISCHARGE",
            Title = "Заключительный осмотр невролога (взрослый)",
            Description = "Заключительный осмотр невролога для взрослых пациентов. Итоговая оценка и рекомендации при выписке.",
            Specialty = AssessmentSpecialty.Neurologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 52
        };
    }

    // ============================================
    // НЕВРОЛОГ - ДЕТСКИЙ
    // ============================================

    private DocTemplate CreateNeurologistPediatricInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (со слов родителей/ребенка)", defaultProperty = "" },
                        neurologicalSymptoms = new { type = "string", title = "Неврологические симптомы", defaultProperty = "" },
                        birthHistory = new { type = "string", title = "Анамнез беременности и родов (течение беременности, роды, масса при рождении, оценка по Апгар)", defaultProperty = "" },
                        earlyDevelopment = new { type = "string", title = "Анамнез раннего развития (первые месяцы жизни)", defaultProperty = "" },
                        motorDevelopment = new { type = "string", title = "Моторное развитие", enumValues = new[] { "соответствует возрасту", "опережает", "отстает" }, defaultProperty = "соответствует возрасту" },
                        speechDevelopment = new { type = "string", title = "Речевое развитие", enumValues = new[] { "соответствует возрасту", "опережает", "отстает" }, defaultProperty = "соответствует возрасту" },
                        pastMedicalHistory = new { type = "string", title = "Перенесенные заболевания ЦНС, травмы головы", defaultProperty = "" },
                        familyNeurologicalHistory = new { type = "string", title = "Семейный неврологический анамнез", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые препараты (нейротропные)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое" }, defaultProperty = "удовлетворительное" },
                                consciousness = new { type = "string", title = "Сознание", enumValues = new[] { "ясное", "оглушение", "сопор", "кома" }, defaultProperty = "ясное" },
                                physicalDevelopment = new { type = "string", title = "Физическое развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" }
                            }
                        },
                        neurologicalExamination = new
                        {
                            type = "object",
                            title = "Неврологический осмотр",
                            properties = new
                            {
                                cranialNerves = new { type = "string", title = "Черепно-мозговые нервы (I-XII) - детальная оценка", defaultProperty = "" },
                                motorSystem = new
                                {
                                    type = "object",
                                    title = "Двигательная система",
                                    properties = new
                                    {
                                        muscleTone = new { type = "string", title = "Мышечный тонус", enumValues = new[] { "норма", "повышен", "снижен", "неравномерный", "дистония" }, defaultProperty = "норма" },
                                        reflexes = new { type = "string", title = "Сухожильные рефлексы", enumValues = new[] { "норма", "повышены", "снижены", "отсутствуют", "асимметрия" }, defaultProperty = "норма" },
                                        pathologicalReflexes = new { type = "string", title = "Патологические рефлексы (Бабинского и др.)", defaultProperty = "" },
                                        motorSkills = new { type = "string", title = "Двигательные навыки (соответствие возрасту)", defaultProperty = "" }
                                    }
                                },
                                coordination = new
                                {
                                    type = "object",
                                    title = "Координация движений",
                                    properties = new
                                    {
                                        fingerNoseTest = new { type = "string", title = "Пальце-носовая проба", enumValues = new[] { "выполняет", "неточность", "не выполняет" }, defaultProperty = "выполняет" },
                                        heelKneeTest = new { type = "string", title = "Пяточно-коленная проба", enumValues = new[] { "выполняет", "неточность", "не выполняет" }, defaultProperty = "выполняет" },
                                        gait = new { type = "string", title = "Походка", defaultProperty = "" },
                                        balance = new { type = "string", title = "Равновесие", defaultProperty = "" }
                                    }
                                },
                                cognitiveFunctions = new
                                {
                                    type = "object",
                                    title = "Когнитивные функции (соответствие возрасту)",
                                    properties = new
                                    {
                                        attention = new { type = "string", title = "Внимание", enumValues = new[] { "норма", "снижено", "нарушено" }, defaultProperty = "норма" },
                                        memory = new { type = "string", title = "Память", enumValues = new[] { "норма", "снижена", "нарушена" }, defaultProperty = "норма" },
                                        speech = new { type = "string", title = "Речь", enumValues = new[] { "норма", "задержка речевого развития", "нарушена" }, defaultProperty = "норма" }
                                    }
                                },
                                sensoryFunctions = new { type = "string", title = "Чувствительность", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new
                        {
                            type = "object",
                            title = "Дополнительные исследования",
                            properties = new
                            {
                                imagingResults = new { type = "string", title = "Результаты нейровизуализации (НСГ, КТ, МРТ головного мозга)", defaultProperty = "" },
                                neurophysiologicalTests = new { type = "string", title = "Нейрофизиологические исследования (ЭЭГ, ЭМГ, ВП)", defaultProperty = "" },
                                laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной неврологический диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        syndrome = new { type = "string", title = "Неврологический синдром", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        developmentalDelay = new { type = "string", title = "Задержка развития (если есть)", defaultProperty = "" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План неврологического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Нейротропные препараты (название, дозировка, режим приема)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (ЛФК, массаж, физиотерапия, логопедия и др.)", defaultProperty = "" },
                        developmentalSupport = new { type = "string", title = "Мероприятия по развитию (для детей с задержкой развития)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР НЕВРОЛОГА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Неврологические симптомы:</strong> {{subjective.neurologicalSymptoms}}</p>
<p><strong>Анамнез беременности и родов:</strong> {{subjective.birthHistory}}</p>
<p><strong>Анамнез раннего развития:</strong> {{subjective.earlyDevelopment}}</p>
<p><strong>Моторное развитие:</strong> {{subjective.motorDevelopment}}</p>
<p><strong>Речевое развитие:</strong> {{subjective.speechDevelopment}}</p>
<p><strong>Перенесенные заболевания ЦНС:</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Семейный неврологический анамнез:</strong> {{subjective.familyNeurologicalHistory}}</p>
<p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Сознание:</strong> {{objective.generalExamination.consciousness}}</p>
<p><strong>Физическое развитие:</strong> {{objective.generalExamination.physicalDevelopment}}</p>

<h4>Неврологический осмотр</h4>
<p><strong>Черепно-мозговые нервы (I-XII):</strong> {{objective.neurologicalExamination.cranialNerves}}</p>

<h5>Двигательная система</h5>
<p><strong>Мышечный тонус:</strong> {{objective.neurologicalExamination.motorSystem.muscleTone}}</p>
<p><strong>Сухожильные рефлексы:</strong> {{objective.neurologicalExamination.motorSystem.reflexes}}</p>
<p><strong>Патологические рефлексы:</strong> {{objective.neurologicalExamination.motorSystem.pathologicalReflexes}}</p>
<p><strong>Двигательные навыки:</strong> {{objective.neurologicalExamination.motorSystem.motorSkills}}</p>

<h5>Координация движений</h5>
<p><strong>Пальце-носовая проба:</strong> {{objective.neurologicalExamination.coordination.fingerNoseTest}}</p>
<p><strong>Пяточно-коленная проба:</strong> {{objective.neurologicalExamination.coordination.heelKneeTest}}</p>
<p><strong>Походка:</strong> {{objective.neurologicalExamination.coordination.gait}}</p>
<p><strong>Равновесие:</strong> {{objective.neurologicalExamination.coordination.balance}}</p>

<h5>Когнитивные функции</h5>
<p><strong>Внимание:</strong> {{objective.neurologicalExamination.cognitiveFunctions.attention}}</p>
<p><strong>Память:</strong> {{objective.neurologicalExamination.cognitiveFunctions.memory}}</p>
<p><strong>Речь:</strong> {{objective.neurologicalExamination.cognitiveFunctions.speech}}</p>

<p><strong>Чувствительность:</strong> {{objective.neurologicalExamination.sensoryFunctions}}</p>

<h4>Дополнительные исследования</h4>
<p><strong>Результаты нейровизуализации:</strong> {{objective.additionalStudies.imagingResults}}</p>
<p><strong>Нейрофизиологические исследования:</strong> {{objective.additionalStudies.neurophysiologicalTests}}</p>
<p><strong>Результаты лабораторных исследований:</strong> {{objective.additionalStudies.laboratoryResults}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной неврологический диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Неврологический синдром:</strong> {{assessment.syndrome}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Задержка развития:</strong> {{assessment.developmentalDelay}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План неврологического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Нейротропные препараты:</strong> {{plan.medications}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Мероприятия по развитию:</strong> {{plan.developmentalSupport}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "NEURO_PEDIATRIC_INITIAL",
            Title = "Первичный осмотр невролога (детский)",
            Description = "Первичный осмотр невролога для детей. Соответствует федеральным стандартам РФ. Включает оценку анамнеза рождения, моторного и речевого развития, неврологического статуса.",
            Specialty = AssessmentSpecialty.Neurologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 53
        };
    }

    private DocTemplate CreateNeurologistPediatricFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        developmentDynamics = new { type = "string", title = "Динамика развития (моторного, речевого, когнитивного)", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        sideEffects = new { type = "string", title = "Побочные эффекты от лечения", defaultProperty = "" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        neurologicalStatusChanges = new { type = "string", title = "Динамика неврологического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        motorSystemCurrent = new
                        {
                            type = "object",
                            title = "Двигательная система (текущее состояние)",
                            properties = new
                            {
                                muscleTone = new { type = "string", title = "Мышечный тонус", enumValues = new[] { "норма", "повышен", "снижен", "неравномерный" }, defaultProperty = "норма" },
                                reflexes = new { type = "string", title = "Сухожильные рефлексы", enumValues = new[] { "норма", "повышены", "снижены", "отсутствуют" }, defaultProperty = "норма" },
                                motorSkills = new { type = "string", title = "Двигательные навыки (динамика)", defaultProperty = "" }
                            }
                        },
                        cognitiveFunctionsCurrent = new
                        {
                            type = "object",
                            title = "Когнитивные функции (текущее состояние)",
                            properties = new
                            {
                                attention = new { type = "string", title = "Внимание", enumValues = new[] { "норма", "снижено", "нарушено", "улучшение", "ухудшение" }, defaultProperty = "норма" },
                                memory = new { type = "string", title = "Память", enumValues = new[] { "норма", "снижена", "нарушена", "улучшение", "ухудшение" }, defaultProperty = "норма" },
                                speech = new { type = "string", title = "Речь", enumValues = new[] { "норма", "задержка речевого развития", "нарушена", "улучшение", "ухудшение" }, defaultProperty = "норма" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        developmentalProgress = new { type = "string", title = "Динамика развития (прогресс/регресс)", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий", defaultProperty = "" },
                        developmentalSupportAdjustment = new { type = "string", title = "Коррекция мероприятий по развитию", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР НЕВРОЛОГА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Динамика развития:</strong> {{subjective.developmentDynamics}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Побочные эффекты от лечения:</strong> {{subjective.sideEffects}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Динамика неврологического статуса</h4>
<p>{{objective.neurologicalStatusChanges}}</p>

<h4>Двигательная система (текущее состояние)</h4>
<p><strong>Мышечный тонус:</strong> {{objective.motorSystemCurrent.muscleTone}}</p>
<p><strong>Сухожильные рефлексы:</strong> {{objective.motorSystemCurrent.reflexes}}</p>
<p><strong>Двигательные навыки:</strong> {{objective.motorSystemCurrent.motorSkills}}</p>

<h4>Когнитивные функции (текущее состояние)</h4>
<p><strong>Внимание:</strong> {{objective.cognitiveFunctionsCurrent.attention}}</p>
<p><strong>Память:</strong> {{objective.cognitiveFunctionsCurrent.memory}}</p>
<p><strong>Речь:</strong> {{objective.cognitiveFunctionsCurrent.speech}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Динамика развития:</strong> {{assessment.developmentalProgress}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Коррекция мероприятий по развитию:</strong> {{plan.developmentalSupportAdjustment}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "NEURO_PEDIATRIC_FOLLOWUP",
            Title = "Повторный осмотр невролога (детский)",
            Description = "Повторный осмотр невролога для детей. Оценка динамики состояния и развития.",
            Specialty = AssessmentSpecialty.Neurologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 54
        };
    }

    private DocTemplate CreateNeurologistPediatricDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы (со слов родителей/ребенка)", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        parentalSatisfaction = new { type = "string", title = "Удовлетворенность родителей лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        finalNeurologicalStatus = new { type = "string", title = "Итоговый неврологический статус (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new { type = "string", title = "Функциональный исход (улучшение, стабилизация, ухудшение)", enumValues = new[] { "значительное улучшение", "умеренное улучшение", "стабилизация", "ухудшение" }, defaultProperty = "умеренное улучшение" },
                        developmentalOutcome = new { type = "string", title = "Исход по развитию (динамика моторного, речевого, когнитивного развития)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния ребенка", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" },
                        developmentalPrognosis = new { type = "string", title = "Прогноз по развитию", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (ЛФК, массаж, физиотерапия, логопедия и др.)", defaultProperty = "" },
                        developmentalSupport = new { type = "string", title = "Рекомендации по развитию (для детей с задержкой развития)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям (детальная инструкция)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР НЕВРОЛОГА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность родителей лечением:</strong> {{subjective.parentalSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Итоговый неврологический статус</h4>
<p>{{objective.finalNeurologicalStatus}}</p>
<p><strong>Функциональный исход:</strong> {{objective.functionalOutcome}}</p>
<p><strong>Исход по развитию:</strong> {{objective.developmentalOutcome}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния ребенка:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>
<p><strong>Прогноз по развитию:</strong> {{assessment.developmentalPrognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по развитию:</strong> {{plan.developmentalSupport}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "NEURO_PEDIATRIC_DISCHARGE",
            Title = "Заключительный осмотр невролога (детский)",
            Description = "Заключительный осмотр невролога для детей. Итоговая оценка и рекомендации при выписке.",
            Specialty = AssessmentSpecialty.Neurologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 55
        };
    }

    // ============================================
    // ТЕРАПЕВТ - ВЗРОСЛЫЙ
    // ============================================

    private DocTemplate CreateTherapistAdultInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные заболевания)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые лекарства", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (образ жизни, вредные привычки)", defaultProperty = "" },
                        familyHistory = new { type = "string", title = "Семейный анамнез (заболевания родственников)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (обязательно)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое", "крайне тяжелое" }, defaultProperty = "удовлетворительное" },
                                consciousness = new { type = "string", title = "Сознание", enumValues = new[] { "ясное", "спутанное", "сопор", "кома" }, defaultProperty = "ясное" },
                                physicalExamination = new { type = "string", title = "Физикальное обследование (общий вид, телосложение, питание)", defaultProperty = "" }
                            }
                        },
                        systemsExamination = new
                        {
                            type = "object",
                            title = "Осмотр систем органов",
                            properties = new
                            {
                                respiratorySystem = new { type = "string", title = "Дыхательная система (перкуссия, аускультация, частота дыхания, одышка)", defaultProperty = "" },
                                cardiovascularSystem = new { type = "string", title = "Сердечно-сосудистая система (границы сердца, тоны, шумы, пульс, отеки)", defaultProperty = "" },
                                digestiveSystem = new { type = "string", title = "Пищеварительная система (живот, печень, селезенка, стул)", defaultProperty = "" },
                                urinarySystem = new { type = "string", title = "Мочевыделительная система (почки, мочевой пузырь, мочеиспускание)", defaultProperty = "" },
                                musculoskeletalSystem = new { type = "string", title = "Опорно-двигательная система (суставы, позвоночник, мышцы)", defaultProperty = "" },
                                skinAndAppendages = new { type = "string", title = "Кожа и придатки (цвет, влажность, высыпания)", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new
                        {
                            type = "object",
                            title = "Дополнительные исследования",
                            properties = new
                            {
                                laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований (ОАК, ОАМ, биохимия и др.)", defaultProperty = "" },
                                instrumentalStudies = new { type = "string", title = "Инструментальные исследования (ЭКГ, рентген, УЗИ и др.)", defaultProperty = "" }
                            }
                        },
                        rehabilitationContraindications = new
                        {
                            type = "object",
                            title = "Противопоказания к реабилитации",
                            properties = new
                            {
                                hasContraindications = new { type = "boolean", title = "Есть противопоказания", defaultProperty = false },
                                contraindicationsDescription = new { type = "string", title = "Описание противопоказаний", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План терапевтического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (название, дозировка, режим приема)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (ЛФК, физиотерапия и др.)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (диета, режим, вредные привычки)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ТЕРАПЕВТА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>
<p><strong>История болезни (перенесенные заболевания):</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Принимаемые лекарства:</strong> {{subjective.medications}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>
<p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Сознание:</strong> {{objective.generalExamination.consciousness}}</p>
<p><strong>Физикальное обследование:</strong> {{objective.generalExamination.physicalExamination}}</p>

<h4>Осмотр систем органов</h4>
<p><strong>Дыхательная система:</strong> {{objective.systemsExamination.respiratorySystem}}</p>
<p><strong>Сердечно-сосудистая система:</strong> {{objective.systemsExamination.cardiovascularSystem}}</p>
<p><strong>Пищеварительная система:</strong> {{objective.systemsExamination.digestiveSystem}}</p>
<p><strong>Мочевыделительная система:</strong> {{objective.systemsExamination.urinarySystem}}</p>
<p><strong>Опорно-двигательная система:</strong> {{objective.systemsExamination.musculoskeletalSystem}}</p>
<p><strong>Кожа и придатки:</strong> {{objective.systemsExamination.skinAndAppendages}}</p>

<h4>Дополнительные исследования</h4>
<p><strong>Результаты лабораторных исследований:</strong> {{objective.additionalStudies.laboratoryResults}}</p>
<p><strong>Инструментальные исследования:</strong> {{objective.additionalStudies.instrumentalStudies}}</p>

<h4>Противопоказания к реабилитации</h4>
<p><strong>Есть противопоказания:</strong> {{#objective.rehabilitationContraindications.hasContraindications}}Да{{/objective.rehabilitationContraindications.hasContraindications}}{{^objective.rehabilitationContraindications.hasContraindications}}Нет{{/objective.rehabilitationContraindications.hasContraindications}}</p>
<p><strong>Описание противопоказаний:</strong> {{objective.rehabilitationContraindications.contraindicationsDescription}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План терапевтического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "THERAPIST_ADULT_INITIAL",
            Title = "Первичный осмотр терапевта (взрослый)",
            Description = "Первичный осмотр терапевта для взрослых пациентов. Соответствует федеральным стандартам РФ. Включает оценку показателей жизнедеятельности, систем органов, противопоказаний к реабилитации.",
            Specialty = AssessmentSpecialty.Therapist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 60
        };
    }

    private DocTemplate CreateTherapistAdultFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        sideEffects = new { type = "string", title = "Побочные эффекты от лечения", defaultProperty = "" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        systemsExaminationCurrent = new
                        {
                            type = "object",
                            title = "Осмотр систем органов (текущее состояние)",
                            properties = new
                            {
                                respiratorySystem = new { type = "string", title = "Дыхательная система", defaultProperty = "" },
                                cardiovascularSystem = new { type = "string", title = "Сердечно-сосудистая система", defaultProperty = "" },
                                digestiveSystem = new { type = "string", title = "Пищеварительная система", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Коррекция рекомендаций по образу жизни", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ТЕРАПЕВТА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Побочные эффекты от лечения:</strong> {{subjective.sideEffects}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>

<h4>Осмотр систем органов (текущее состояние)</h4>
<p><strong>Дыхательная система:</strong> {{objective.systemsExaminationCurrent.respiratorySystem}}</p>
<p><strong>Сердечно-сосудистая система:</strong> {{objective.systemsExaminationCurrent.cardiovascularSystem}}</p>
<p><strong>Пищеварительная система:</strong> {{objective.systemsExaminationCurrent.digestiveSystem}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Коррекция рекомендаций по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "THERAPIST_ADULT_FOLLOWUP",
            Title = "Повторный осмотр терапевта (взрослый)",
            Description = "Повторный осмотр терапевта для взрослых пациентов. Оценка динамики состояния.",
            Specialty = AssessmentSpecialty.Therapist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 61
        };
    }

    private DocTemplate CreateTherapistAdultDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы пациента", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        finalClinicalStatus = new { type = "string", title = "Итоговый клинический статус (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new { type = "string", title = "Функциональный исход (улучшение, стабилизация, ухудшение)", enumValues = new[] { "значительное улучшение", "умеренное улучшение", "стабилизация", "ухудшение" }, defaultProperty = "умеренное улучшение" }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (ЛФК, физиотерапия и др.)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ТЕРАПЕВТА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы пациента:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Итоговый клинический статус</h4>
<p>{{objective.finalClinicalStatus}}</p>
<p><strong>Функциональный исход:</strong> {{objective.functionalOutcome}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "THERAPIST_ADULT_DISCHARGE",
            Title = "Заключительный осмотр терапевта (взрослый)",
            Description = "Заключительный осмотр терапевта для взрослых пациентов.",
            Specialty = AssessmentSpecialty.Therapist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 62
        };
    }

    // ============================================
    // ТЕРАПЕВТ - ДЕТСКИЙ
    // ============================================

    private DocTemplate CreateTherapistPediatricInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (со слов родителей/ребенка)", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" },
                        birthHistory = new { type = "string", title = "Анамнез беременности и родов (течение беременности, роды, масса при рождении, оценка по Апгар)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные заболевания)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые лекарства", defaultProperty = "" },
                        familyHistory = new { type = "string", title = "Семейный анамнез (заболевания родственников)", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (условия жизни, питание)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (обязательно)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое" }, defaultProperty = "удовлетворительное" },
                                consciousness = new { type = "string", title = "Сознание", enumValues = new[] { "ясное", "оглушение", "сопор", "кома" }, defaultProperty = "ясное" },
                                physicalDevelopment = new { type = "string", title = "Физическое развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                physicalExamination = new { type = "string", title = "Физикальное обследование (общий вид, телосложение, питание)", defaultProperty = "" }
                            }
                        },
                        systemsExamination = new
                        {
                            type = "object",
                            title = "Осмотр систем органов",
                            properties = new
                            {
                                respiratorySystem = new { type = "string", title = "Дыхательная система (перкуссия, аускультация, частота дыхания, одышка)", defaultProperty = "" },
                                cardiovascularSystem = new { type = "string", title = "Сердечно-сосудистая система (границы сердца, тоны, шумы, пульс, отеки)", defaultProperty = "" },
                                digestiveSystem = new { type = "string", title = "Пищеварительная система (живот, печень, селезенка, стул)", defaultProperty = "" },
                                urinarySystem = new { type = "string", title = "Мочевыделительная система (почки, мочевой пузырь, мочеиспускание)", defaultProperty = "" },
                                musculoskeletalSystem = new { type = "string", title = "Опорно-двигательная система (суставы, позвоночник, мышцы)", defaultProperty = "" },
                                skinAndAppendages = new { type = "string", title = "Кожа и придатки (цвет, влажность, высыпания)", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new
                        {
                            type = "object",
                            title = "Дополнительные исследования",
                            properties = new
                            {
                                laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований (ОАК, ОАМ, биохимия и др.)", defaultProperty = "" },
                                instrumentalStudies = new { type = "string", title = "Инструментальные исследования (ЭКГ, рентген, УЗИ и др.)", defaultProperty = "" }
                            }
                        },
                        rehabilitationContraindications = new
                        {
                            type = "object",
                            title = "Противопоказания к реабилитации",
                            properties = new
                            {
                                hasContraindications = new { type = "boolean", title = "Есть противопоказания", defaultProperty = false },
                                contraindicationsDescription = new { type = "string", title = "Описание противопоказаний", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План терапевтического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (название, дозировка, режим приема)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (ЛФК, физиотерапия и др.)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (диета, режим)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ТЕРАПЕВТА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>
<p><strong>Анамнез беременности и родов:</strong> {{subjective.birthHistory}}</p>
<p><strong>История болезни (перенесенные заболевания):</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Принимаемые лекарства:</strong> {{subjective.medications}}</p>
<p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Сознание:</strong> {{objective.generalExamination.consciousness}}</p>
<p><strong>Физическое развитие:</strong> {{objective.generalExamination.physicalDevelopment}}</p>
<p><strong>Физикальное обследование:</strong> {{objective.generalExamination.physicalExamination}}</p>

<h4>Осмотр систем органов</h4>
<p><strong>Дыхательная система:</strong> {{objective.systemsExamination.respiratorySystem}}</p>
<p><strong>Сердечно-сосудистая система:</strong> {{objective.systemsExamination.cardiovascularSystem}}</p>
<p><strong>Пищеварительная система:</strong> {{objective.systemsExamination.digestiveSystem}}</p>
<p><strong>Мочевыделительная система:</strong> {{objective.systemsExamination.urinarySystem}}</p>
<p><strong>Опорно-двигательная система:</strong> {{objective.systemsExamination.musculoskeletalSystem}}</p>
<p><strong>Кожа и придатки:</strong> {{objective.systemsExamination.skinAndAppendages}}</p>

<h4>Дополнительные исследования</h4>
<p><strong>Результаты лабораторных исследований:</strong> {{objective.additionalStudies.laboratoryResults}}</p>
<p><strong>Инструментальные исследования:</strong> {{objective.additionalStudies.instrumentalStudies}}</p>

<h4>Противопоказания к реабилитации</h4>
<p><strong>Есть противопоказания:</strong> {{#objective.rehabilitationContraindications.hasContraindications}}Да{{/objective.rehabilitationContraindications.hasContraindications}}{{^objective.rehabilitationContraindications.hasContraindications}}Нет{{/objective.rehabilitationContraindications.hasContraindications}}</p>
<p><strong>Описание противопоказаний:</strong> {{objective.rehabilitationContraindications.contraindicationsDescription}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План терапевтического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "THERAPIST_PEDIATRIC_INITIAL",
            Title = "Первичный осмотр терапевта (детский)",
            Description = "Первичный осмотр терапевта для детей. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Therapist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 63
        };
    }

    private DocTemplate CreateTherapistPediatricFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        sideEffects = new { type = "string", title = "Побочные эффекты от лечения", defaultProperty = "" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        systemsExaminationCurrent = new
                        {
                            type = "object",
                            title = "Осмотр систем органов (текущее состояние)",
                            properties = new
                            {
                                respiratorySystem = new { type = "string", title = "Дыхательная система", defaultProperty = "" },
                                cardiovascularSystem = new { type = "string", title = "Сердечно-сосудистая система", defaultProperty = "" },
                                digestiveSystem = new { type = "string", title = "Пищеварительная система", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Коррекция рекомендаций по образу жизни", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ТЕРАПЕВТА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Побочные эффекты от лечения:</strong> {{subjective.sideEffects}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>

<h4>Осмотр систем органов (текущее состояние)</h4>
<p><strong>Дыхательная система:</strong> {{objective.systemsExaminationCurrent.respiratorySystem}}</p>
<p><strong>Сердечно-сосудистая система:</strong> {{objective.systemsExaminationCurrent.cardiovascularSystem}}</p>
<p><strong>Пищеварительная система:</strong> {{objective.systemsExaminationCurrent.digestiveSystem}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Коррекция рекомендаций по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "THERAPIST_PEDIATRIC_FOLLOWUP",
            Title = "Повторный осмотр терапевта (детский)",
            Description = "Повторный осмотр терапевта для детей.",
            Specialty = AssessmentSpecialty.Therapist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 64
        };
    }

    private DocTemplate CreateTherapistPediatricDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы (со слов родителей/ребенка)", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        parentalSatisfaction = new { type = "string", title = "Удовлетворенность родителей лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        finalClinicalStatus = new { type = "string", title = "Итоговый клинический статус (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new { type = "string", title = "Функциональный исход (улучшение, стабилизация, ухудшение)", enumValues = new[] { "значительное улучшение", "умеренное улучшение", "стабилизация", "ухудшение" }, defaultProperty = "умеренное улучшение" }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния ребенка", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (ЛФК, физиотерапия и др.)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям (детальная инструкция)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ТЕРАПЕВТА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность родителей лечением:</strong> {{subjective.parentalSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Итоговый клинический статус</h4>
<p>{{objective.finalClinicalStatus}}</p>
<p><strong>Функциональный исход:</strong> {{objective.functionalOutcome}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния ребенка:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "THERAPIST_PEDIATRIC_DISCHARGE",
            Title = "Заключительный осмотр терапевта (детский)",
            Description = "Заключительный осмотр терапевта для детей.",
            Specialty = AssessmentSpecialty.Therapist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 65
        };
    }

    // ============================================
    // ПЕДИАТР
    // ============================================

    private DocTemplate CreatePediatricianInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (со слов родителей/ребенка)", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" },
                        birthHistory = new { type = "string", title = "Анамнез беременности и родов (течение беременности, роды, масса при рождении, оценка по Апгар)", defaultProperty = "" },
                        earlyDevelopment = new { type = "string", title = "Анамнез раннего развития (первые месяцы жизни, вскармливание)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные заболевания, операции, травмы)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые лекарства", defaultProperty = "" },
                        vaccinations = new { type = "string", title = "Вакцинация (календарь прививок, реакции на прививки)", defaultProperty = "" },
                        familyHistory = new { type = "string", title = "Семейный анамнез (заболевания родственников, наследственность)", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (условия жизни, питание, режим дня)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (обязательно)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        anthropometry = new
                        {
                            type = "object",
                            title = "Антропометрия",
                            properties = new
                            {
                                heightCm = new { type = "number", title = "Рост (см)", minimum = 0, maximum = 250, defaultProperty = 0 },
                                weightKg = new { type = "number", title = "Вес (кг)", minimum = 0, maximum = 200, defaultProperty = 0 },
                                headCircumferenceCm = new { type = "number", title = "Окружность головы (см)", minimum = 0, maximum = 100, defaultProperty = 0 },
                                chestCircumferenceCm = new { type = "number", title = "Окружность груди (см)", minimum = 0, maximum = 150, defaultProperty = 0 },
                                bodyMassIndex = new { type = "number", title = "ИМТ (индекс массы тела)", minimum = 0, maximum = 50, defaultProperty = 0 },
                                percentileHeight = new { type = "string", title = "Перцентиль роста", defaultProperty = "" },
                                percentileWeight = new { type = "string", title = "Перцентиль веса", defaultProperty = "" }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое" }, defaultProperty = "удовлетворительное" },
                                consciousness = new { type = "string", title = "Сознание", enumValues = new[] { "ясное", "оглушение", "сопор", "кома" }, defaultProperty = "ясное" },
                                physicalDevelopment = new { type = "string", title = "Физическое развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                physicalExamination = new { type = "string", title = "Физикальное обследование (общий вид, телосложение, питание, кожные покровы)", defaultProperty = "" }
                            }
                        },
                        systemsExamination = new
                        {
                            type = "object",
                            title = "Осмотр систем органов",
                            properties = new
                            {
                                respiratorySystem = new { type = "string", title = "Дыхательная система (перкуссия, аускультация, частота дыхания, одышка)", defaultProperty = "" },
                                cardiovascularSystem = new { type = "string", title = "Сердечно-сосудистая система (границы сердца, тоны, шумы, пульс, отеки)", defaultProperty = "" },
                                digestiveSystem = new { type = "string", title = "Пищеварительная система (живот, печень, селезенка, стул)", defaultProperty = "" },
                                urinarySystem = new { type = "string", title = "Мочевыделительная система (почки, мочевой пузырь, мочеиспускание)", defaultProperty = "" },
                                musculoskeletalSystem = new { type = "string", title = "Опорно-двигательная система (суставы, позвоночник, мышцы)", defaultProperty = "" },
                                nervousSystem = new { type = "string", title = "Нервная система (рефлексы, мышечный тонус, координация)", defaultProperty = "" },
                                skinAndAppendages = new { type = "string", title = "Кожа и придатки (цвет, влажность, высыпания, лимфоузлы)", defaultProperty = "" }
                            }
                        },
                        developmentAssessment = new
                        {
                            type = "object",
                            title = "Оценка развития",
                            properties = new
                            {
                                motorDevelopment = new { type = "string", title = "Моторное развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                speechDevelopment = new { type = "string", title = "Речевое развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                cognitiveDevelopment = new { type = "string", title = "Когнитивное развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                socialDevelopment = new { type = "string", title = "Социальное развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                developmentDetails = new { type = "string", title = "Детальная оценка развития (достигнутые навыки, особенности)", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new
                        {
                            type = "object",
                            title = "Дополнительные исследования",
                            properties = new
                            {
                                laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований (ОАК, ОАМ, биохимия и др.)", defaultProperty = "" },
                                instrumentalStudies = new { type = "string", title = "Инструментальные исследования (ЭКГ, рентген, УЗИ и др.)", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        developmentalDelay = new { type = "string", title = "Задержка развития (если есть)", defaultProperty = "" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План педиатрического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (название, дозировка, режим приема)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (ЛФК, физиотерапия и др.)", defaultProperty = "" },
                        developmentalSupport = new { type = "string", title = "Мероприятия по развитию (для детей с задержкой развития)", defaultProperty = "" },
                        nutritionRecommendations = new { type = "string", title = "Рекомендации по питанию", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим дня, физическая активность)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ПЕДИАТРА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>
<p><strong>Анамнез беременности и родов:</strong> {{subjective.birthHistory}}</p>
<p><strong>Анамнез раннего развития:</strong> {{subjective.earlyDevelopment}}</p>
<p><strong>История болезни (перенесенные заболевания):</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Принимаемые лекарства:</strong> {{subjective.medications}}</p>
<p><strong>Вакцинация:</strong> {{subjective.vaccinations}}</p>
<p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Антропометрия</h4>
<p><strong>Рост:</strong> {{objective.anthropometry.heightCm}} см</p>
<p><strong>Вес:</strong> {{objective.anthropometry.weightKg}} кг</p>
<p><strong>Окружность головы:</strong> {{objective.anthropometry.headCircumferenceCm}} см</p>
<p><strong>Окружность груди:</strong> {{objective.anthropometry.chestCircumferenceCm}} см</p>
<p><strong>ИМТ:</strong> {{objective.anthropometry.bodyMassIndex}}</p>
<p><strong>Перцентиль роста:</strong> {{objective.anthropometry.percentileHeight}}</p>
<p><strong>Перцентиль веса:</strong> {{objective.anthropometry.percentileWeight}}</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Сознание:</strong> {{objective.generalExamination.consciousness}}</p>
<p><strong>Физическое развитие:</strong> {{objective.generalExamination.physicalDevelopment}}</p>
<p><strong>Физикальное обследование:</strong> {{objective.generalExamination.physicalExamination}}</p>

<h4>Осмотр систем органов</h4>
<p><strong>Дыхательная система:</strong> {{objective.systemsExamination.respiratorySystem}}</p>
<p><strong>Сердечно-сосудистая система:</strong> {{objective.systemsExamination.cardiovascularSystem}}</p>
<p><strong>Пищеварительная система:</strong> {{objective.systemsExamination.digestiveSystem}}</p>
<p><strong>Мочевыделительная система:</strong> {{objective.systemsExamination.urinarySystem}}</p>
<p><strong>Опорно-двигательная система:</strong> {{objective.systemsExamination.musculoskeletalSystem}}</p>
<p><strong>Нервная система:</strong> {{objective.systemsExamination.nervousSystem}}</p>
<p><strong>Кожа и придатки:</strong> {{objective.systemsExamination.skinAndAppendages}}</p>

<h4>Оценка развития</h4>
<p><strong>Моторное развитие:</strong> {{objective.developmentAssessment.motorDevelopment}}</p>
<p><strong>Речевое развитие:</strong> {{objective.developmentAssessment.speechDevelopment}}</p>
<p><strong>Когнитивное развитие:</strong> {{objective.developmentAssessment.cognitiveDevelopment}}</p>
<p><strong>Социальное развитие:</strong> {{objective.developmentAssessment.socialDevelopment}}</p>
<p><strong>Детальная оценка развития:</strong> {{objective.developmentAssessment.developmentDetails}}</p>

<h4>Дополнительные исследования</h4>
<p><strong>Результаты лабораторных исследований:</strong> {{objective.additionalStudies.laboratoryResults}}</p>
<p><strong>Инструментальные исследования:</strong> {{objective.additionalStudies.instrumentalStudies}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Задержка развития:</strong> {{assessment.developmentalDelay}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План педиатрического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Мероприятия по развитию:</strong> {{plan.developmentalSupport}}</p>
<p><strong>Рекомендации по питанию:</strong> {{plan.nutritionRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "PEDIATRIC_INITIAL",
            Title = "Первичный осмотр педиатра",
            Description = "Первичный осмотр педиатра. Полная оценка состояния ребенка, антропометрия, оценка развития.",
            Specialty = AssessmentSpecialty.Pediatrician,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 69
        };
    }

    private DocTemplate CreatePediatricianFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        sideEffects = new { type = "string", title = "Побочные эффекты от лечения", defaultProperty = "" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        anthropometryCurrent = new
                        {
                            type = "object",
                            title = "Антропометрия (текущая)",
                            properties = new
                            {
                                heightCm = new { type = "number", title = "Рост (см)", minimum = 0, maximum = 250, defaultProperty = 0 },
                                weightKg = new { type = "number", title = "Вес (кг)", minimum = 0, maximum = 200, defaultProperty = 0 },
                                headCircumferenceCm = new { type = "number", title = "Окружность головы (см)", minimum = 0, maximum = 100, defaultProperty = 0 },
                                bodyMassIndex = new { type = "number", title = "ИМТ (индекс массы тела)", minimum = 0, maximum = 50, defaultProperty = 0 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        developmentDynamics = new
                        {
                            type = "object",
                            title = "Динамика развития",
                            properties = new
                            {
                                motorDevelopment = new { type = "string", title = "Моторное развитие (динамика)", enumValues = new[] { "улучшение", "стабильно", "ухудшение" }, defaultProperty = "стабильно" },
                                speechDevelopment = new { type = "string", title = "Речевое развитие (динамика)", enumValues = new[] { "улучшение", "стабильно", "ухудшение" }, defaultProperty = "стабильно" },
                                cognitiveDevelopment = new { type = "string", title = "Когнитивное развитие (динамика)", enumValues = new[] { "улучшение", "стабильно", "ухудшение" }, defaultProperty = "стабильно" },
                                developmentDetails = new { type = "string", title = "Детальная динамика развития", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий", defaultProperty = "" },
                        developmentalSupportAdjustment = new { type = "string", title = "Коррекция мероприятий по развитию", defaultProperty = "" },
                        nutritionRecommendations = new { type = "string", title = "Коррекция рекомендаций по питанию", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ПЕДИАТРА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Побочные эффекты от лечения:</strong> {{subjective.sideEffects}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Антропометрия (текущая)</h4>
<p><strong>Рост:</strong> {{objective.anthropometryCurrent.heightCm}} см</p>
<p><strong>Вес:</strong> {{objective.anthropometryCurrent.weightKg}} кг</p>
<p><strong>Окружность головы:</strong> {{objective.anthropometryCurrent.headCircumferenceCm}} см</p>
<p><strong>ИМТ:</strong> {{objective.anthropometryCurrent.bodyMassIndex}}</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>

<h4>Динамика развития</h4>
<p><strong>Моторное развитие:</strong> {{objective.developmentDynamics.motorDevelopment}}</p>
<p><strong>Речевое развитие:</strong> {{objective.developmentDynamics.speechDevelopment}}</p>
<p><strong>Когнитивное развитие:</strong> {{objective.developmentDynamics.cognitiveDevelopment}}</p>
<p><strong>Детальная динамика развития:</strong> {{objective.developmentDynamics.developmentDetails}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Коррекция мероприятий по развитию:</strong> {{plan.developmentalSupportAdjustment}}</p>
<p><strong>Коррекция рекомендаций по питанию:</strong> {{plan.nutritionRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "PEDIATRIC_FOLLOWUP",
            Title = "Повторный осмотр педиатра",
            Description = "Повторный осмотр педиатра. Оценка динамики развития и состояния.",
            Specialty = AssessmentSpecialty.Pediatrician,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 70
        };
    }

    private DocTemplate CreatePediatricianDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы (со слов родителей/ребенка)", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        parentalSatisfaction = new { type = "string", title = "Удовлетворенность родителей лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 100 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 60 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        anthropometryFinal = new
                        {
                            type = "object",
                            title = "Антропометрия (при выписке)",
                            properties = new
                            {
                                heightCm = new { type = "number", title = "Рост (см)", minimum = 0, maximum = 250, defaultProperty = 0 },
                                weightKg = new { type = "number", title = "Вес (кг)", minimum = 0, maximum = 200, defaultProperty = 0 },
                                headCircumferenceCm = new { type = "number", title = "Окружность головы (см)", minimum = 0, maximum = 100, defaultProperty = 0 },
                                bodyMassIndex = new { type = "number", title = "ИМТ (индекс массы тела)", minimum = 0, maximum = 50, defaultProperty = 0 }
                            }
                        },
                        finalClinicalStatus = new { type = "string", title = "Итоговый клинический статус (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new { type = "string", title = "Функциональный исход (улучшение, стабилизация, ухудшение)", enumValues = new[] { "значительное улучшение", "умеренное улучшение", "стабилизация", "ухудшение" }, defaultProperty = "умеренное улучшение" },
                        developmentalOutcome = new { type = "string", title = "Исход по развитию (динамика моторного, речевого, когнитивного развития)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния ребенка", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" },
                        developmentalPrognosis = new { type = "string", title = "Прогноз по развитию", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (ЛФК, физиотерапия и др.)", defaultProperty = "" },
                        developmentalSupport = new { type = "string", title = "Рекомендации по развитию (для детей с задержкой развития)", defaultProperty = "" },
                        nutritionRecommendations = new { type = "string", title = "Рекомендации по питанию", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим дня, физическая активность)", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям (детальная инструкция)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ПЕДИАТРА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность родителей лечением:</strong> {{subjective.parentalSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Антропометрия (при выписке)</h4>
<p><strong>Рост:</strong> {{objective.anthropometryFinal.heightCm}} см</p>
<p><strong>Вес:</strong> {{objective.anthropometryFinal.weightKg}} кг</p>
<p><strong>Окружность головы:</strong> {{objective.anthropometryFinal.headCircumferenceCm}} см</p>
<p><strong>ИМТ:</strong> {{objective.anthropometryFinal.bodyMassIndex}}</p>

<h4>Итоговый клинический статус</h4>
<p>{{objective.finalClinicalStatus}}</p>
<p><strong>Функциональный исход:</strong> {{objective.functionalOutcome}}</p>
<p><strong>Исход по развитию:</strong> {{objective.developmentalOutcome}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния ребенка:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>
<p><strong>Прогноз по развитию:</strong> {{assessment.developmentalPrognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по развитию:</strong> {{plan.developmentalSupport}}</p>
<p><strong>Рекомендации по питанию:</strong> {{plan.nutritionRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "PEDIATRIC_DISCHARGE",
            Title = "Заключительный осмотр педиатра",
            Description = "Заключительный осмотр педиатра. Итоговая оценка и рекомендации при выписке.",
            Specialty = AssessmentSpecialty.Pediatrician,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 71
        };
    }

    // ============================================
    // ТРАВМАТОЛОГ-ОРТОПЕД - ВЗРОСЛЫЙ
    // ============================================

    private DocTemplate CreateOrthopedistAdultInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (боль, ограничение движений, деформация и др.)", defaultProperty = "" },
                        painLocation = new { type = "string", title = "Локализация боли/нарушений", defaultProperty = "" },
                        painCharacter = new { type = "string", title = "Характер боли", enumValues = new[] { "острая", "тупая", "ноющая", "жгучая", "стреляющая", "нет боли" }, defaultProperty = "" },
                        painScaleVAS = new { type = "integer", title = "Интенсивность боли (ВАШ, 0-10)", minimum = 0, maximum = 10, defaultProperty = 0 },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания (когда началось, как развивалось)", defaultProperty = "" },
                        injuryMechanism = new { type = "string", title = "Механизм травмы (если была травма: когда, при каких обстоятельствах)", defaultProperty = "" },
                        functionalLimitations = new { type = "string", title = "Функциональные ограничения (что не может делать, что затрудняет)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные травмы, операции, заболевания ОДА)", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые препараты (обезболивающие, противовоспалительные и др.)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (профессия, физическая активность, вредные привычки)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое" }, defaultProperty = "удовлетворительное" },
                                posture = new { type = "string", title = "Осанка", enumValues = new[] { "нормальная", "нарушена", "сколиоз", "кифоз", "лордоз" }, defaultProperty = "нормальная" },
                                gait = new { type = "string", title = "Походка", enumValues = new[] { "нормальная", "хромота", "с опорой", "не ходит" }, defaultProperty = "нормальная" },
                                limbLengthDiscrepancy = new { type = "string", title = "Разница длины конечностей", defaultProperty = "" }
                            }
                        },
                        musculoskeletalExamination = new
                        {
                            type = "object",
                            title = "Осмотр опорно-двигательной системы",
                            properties = new
                            {
                                inspection = new { type = "string", title = "Осмотр (деформации, отеки, гематомы, рубцы, атрофия мышц)", defaultProperty = "" },
                                palpation = new { type = "string", title = "Пальпация (болезненность, крепитация, температура, тонус мышц)", defaultProperty = "" },
                                rangeOfMotion = new
                                {
                                    type = "object",
                                    title = "Объем движений (активные и пассивные)",
                                    properties = new
                                    {
                                        affectedJoint = new { type = "string", title = "Пораженный сустав/сегмент", defaultProperty = "" },
                                        activeROM = new { type = "string", title = "Активные движения (объем, ограничения)", defaultProperty = "" },
                                        passiveROM = new { type = "string", title = "Пассивные движения (объем, ограничения)", defaultProperty = "" },
                                        contractures = new { type = "string", title = "Контрактуры (если есть)", defaultProperty = "" }
                                    }
                                },
                                muscleStrength = new
                                {
                                    type = "object",
                                    title = "Мышечная сила (по шкале 0-5)",
                                    properties = new
                                    {
                                        affectedMuscleGroup = new { type = "string", title = "Пораженная группа мышц", defaultProperty = "" },
                                        strengthRight = new { type = "integer", title = "Сила справа (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        strengthLeft = new { type = "integer", title = "Сила слева (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 }
                                    }
                                },
                                neurologicalStatus = new { type = "string", title = "Неврологический статус (чувствительность, рефлексы, симптомы натяжения)", defaultProperty = "" },
                                stability = new { type = "string", title = "Стабильность суставов (тесты на нестабильность)", defaultProperty = "" }
                            }
                        },
                        imagingStudies = new
                        {
                            type = "object",
                            title = "Инструментальные исследования",
                            properties = new
                            {
                                xray = new { type = "string", title = "Рентгенография (результаты)", defaultProperty = "" },
                                ct = new { type = "string", title = "КТ (результаты)", defaultProperty = "" },
                                mri = new { type = "string", title = "МРТ (результаты)", defaultProperty = "" },
                                ultrasound = new { type = "string", title = "УЗИ (результаты)", defaultProperty = "" },
                                otherStudies = new { type = "string", title = "Другие исследования (денситометрия, артроскопия и др.)", defaultProperty = "" }
                            }
                        },
                        laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        functionalImpairment = new { type = "string", title = "Степень функциональных нарушений", enumValues = new[] { "легкая", "средняя", "тяжелая", "критическая" }, defaultProperty = "средняя" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План ортопедического лечения (консервативное/оперативное)", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (обезболивающие, противовоспалительные, хондропротекторы и др.)", defaultProperty = "" },
                        immobilization = new { type = "string", title = "Иммобилизация (гипс, ортез, бандаж и др.)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (ЛФК, физиотерапия, массаж, механотерапия)", defaultProperty = "" },
                        surgicalIndications = new { type = "string", title = "Показания к оперативному лечению (если есть)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим физической активности, ограничения)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ТРАВМАТОЛОГА-ОРТОПЕДА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Локализация боли/нарушений:</strong> {{subjective.painLocation}}</p>
<p><strong>Характер боли:</strong> {{subjective.painCharacter}}</p>
<p><strong>Интенсивность боли (ВАШ):</strong> {{subjective.painScaleVAS}}/10</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>
<p><strong>Механизм травмы:</strong> {{subjective.injuryMechanism}}</p>
<p><strong>Функциональные ограничения:</strong> {{subjective.functionalLimitations}}</p>
<p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Осанка:</strong> {{objective.generalExamination.posture}}</p>
<p><strong>Походка:</strong> {{objective.generalExamination.gait}}</p>
<p><strong>Разница длины конечностей:</strong> {{objective.generalExamination.limbLengthDiscrepancy}}</p>

<h4>Осмотр опорно-двигательной системы</h4>
<p><strong>Осмотр:</strong> {{objective.musculoskeletalExamination.inspection}}</p>
<p><strong>Пальпация:</strong> {{objective.musculoskeletalExamination.palpation}}</p>

<h4>Объем движений</h4>
<p><strong>Пораженный сустав/сегмент:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.affectedJoint}}</p>
<p><strong>Активные движения:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.activeROM}}</p>
<p><strong>Пассивные движения:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.passiveROM}}</p>
<p><strong>Контрактуры:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.contractures}}</p>

<h4>Мышечная сила</h4>
<p><strong>Пораженная группа мышц:</strong> {{objective.musculoskeletalExamination.muscleStrength.affectedMuscleGroup}}</p>
<p><strong>Сила справа:</strong> {{objective.musculoskeletalExamination.muscleStrength.strengthRight}}/5</p>
<p><strong>Сила слева:</strong> {{objective.musculoskeletalExamination.muscleStrength.strengthLeft}}/5</p>

<p><strong>Неврологический статус:</strong> {{objective.musculoskeletalExamination.neurologicalStatus}}</p>
<p><strong>Стабильность суставов:</strong> {{objective.musculoskeletalExamination.stability}}</p>

<h4>Инструментальные исследования</h4>
<p><strong>Рентгенография:</strong> {{objective.imagingStudies.xray}}</p>
<p><strong>КТ:</strong> {{objective.imagingStudies.ct}}</p>
<p><strong>МРТ:</strong> {{objective.imagingStudies.mri}}</p>
<p><strong>УЗИ:</strong> {{objective.imagingStudies.ultrasound}}</p>
<p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p>

<p><strong>Результаты лабораторных исследований:</strong> {{objective.laboratoryResults}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Степень функциональных нарушений:</strong> {{assessment.functionalImpairment}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План ортопедического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Иммобилизация:</strong> {{plan.immobilization}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Показания к оперативному лечению:</strong> {{plan.surgicalIndications}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "ORTHO_ADULT_INITIAL",
            Title = "Первичный осмотр травматолога-ортопеда (взрослый)",
            Description = "Первичный осмотр травматолога-ортопеда для взрослых пациентов. Полная оценка опорно-двигательного аппарата.",
            Specialty = AssessmentSpecialty.Orthopedist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 50
        };
    }

    private DocTemplate CreateOrthopedistAdultFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        painScaleVAS = new { type = "integer", title = "Интенсивность боли (ВАШ, 0-10)", minimum = 0, maximum = 10, defaultProperty = 0 },
                        functionalChanges = new { type = "string", title = "Изменение функциональных возможностей", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        musculoskeletalExaminationCurrent = new
                        {
                            type = "object",
                            title = "Осмотр опорно-двигательной системы (текущее состояние)",
                            properties = new
                            {
                                inspection = new { type = "string", title = "Осмотр (динамика деформаций, отеков, гематом)", defaultProperty = "" },
                                palpation = new { type = "string", title = "Пальпация (динамика болезненности, крепитации)", defaultProperty = "" },
                                rangeOfMotionCurrent = new
                                {
                                    type = "object",
                                    title = "Объем движений (текущий)",
                                    properties = new
                                    {
                                        affectedJoint = new { type = "string", title = "Пораженный сустав/сегмент", defaultProperty = "" },
                                        activeROM = new { type = "string", title = "Активные движения (объем, динамика)", defaultProperty = "" },
                                        passiveROM = new { type = "string", title = "Пассивные движения (объем, динамика)", defaultProperty = "" }
                                    }
                                },
                                muscleStrengthCurrent = new
                                {
                                    type = "object",
                                    title = "Мышечная сила (текущая, по шкале 0-5)",
                                    properties = new
                                    {
                                        affectedMuscleGroup = new { type = "string", title = "Пораженная группа мышц", defaultProperty = "" },
                                        strengthRight = new { type = "integer", title = "Сила справа (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        strengthLeft = new { type = "integer", title = "Сила слева (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 }
                                    }
                                },
                                gait = new { type = "string", title = "Походка (динамика)", enumValues = new[] { "нормальная", "хромота", "с опорой", "не ходит", "улучшение", "ухудшение" }, defaultProperty = "нормальная" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        functionalImprovement = new { type = "string", title = "Функциональное улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        immobilizationAdjustment = new { type = "string", title = "Коррекция иммобилизации (изменение режима, смена ортеза и др.)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий (ЛФК, физиотерапия, массаж)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Коррекция рекомендаций по образу жизни", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ТРАВМАТОЛОГА-ОРТОПЕДА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Интенсивность боли (ВАШ):</strong> {{subjective.painScaleVAS}}/10</p>
<p><strong>Изменение функциональных возможностей:</strong> {{subjective.functionalChanges}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>

<h4>Осмотр опорно-двигательной системы (текущее состояние)</h4>
<p><strong>Осмотр:</strong> {{objective.musculoskeletalExaminationCurrent.inspection}}</p>
<p><strong>Пальпация:</strong> {{objective.musculoskeletalExaminationCurrent.palpation}}</p>

<h4>Объем движений (текущий)</h4>
<p><strong>Пораженный сустав/сегмент:</strong> {{objective.musculoskeletalExaminationCurrent.rangeOfMotionCurrent.affectedJoint}}</p>
<p><strong>Активные движения:</strong> {{objective.musculoskeletalExaminationCurrent.rangeOfMotionCurrent.activeROM}}</p>
<p><strong>Пассивные движения:</strong> {{objective.musculoskeletalExaminationCurrent.rangeOfMotionCurrent.passiveROM}}</p>

<h4>Мышечная сила (текущая)</h4>
<p><strong>Пораженная группа мышц:</strong> {{objective.musculoskeletalExaminationCurrent.muscleStrengthCurrent.affectedMuscleGroup}}</p>
<p><strong>Сила справа:</strong> {{objective.musculoskeletalExaminationCurrent.muscleStrengthCurrent.strengthRight}}/5</p>
<p><strong>Сила слева:</strong> {{objective.musculoskeletalExaminationCurrent.muscleStrengthCurrent.strengthLeft}}/5</p>

<p><strong>Походка:</strong> {{objective.musculoskeletalExaminationCurrent.gait}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Функциональное улучшение:</strong> {{assessment.functionalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция иммобилизации:</strong> {{plan.immobilizationAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Коррекция рекомендаций по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "ORTHO_ADULT_FOLLOWUP",
            Title = "Повторный осмотр травматолога-ортопеда (взрослый)",
            Description = "Повторный осмотр травматолога-ортопеда для взрослых пациентов.",
            Specialty = AssessmentSpecialty.Orthopedist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 80
        };
    }

    private DocTemplate CreateOrthopedistAdultDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы пациента", defaultProperty = "" },
                        painScaleVASFinal = new { type = "integer", title = "Интенсивность боли при выписке (ВАШ, 0-10)", minimum = 0, maximum = 10, defaultProperty = 0 },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        finalMusculoskeletalStatus = new { type = "string", title = "Итоговый статус опорно-двигательной системы (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new
                        {
                            type = "object",
                            title = "Функциональный исход",
                            properties = new
                            {
                                rangeOfMotionFinal = new { type = "string", title = "Объем движений (итоговый)", defaultProperty = "" },
                                muscleStrengthFinal = new { type = "string", title = "Мышечная сила (итоговая)", defaultProperty = "" },
                                gaitFinal = new { type = "string", title = "Походка (итоговая)", enumValues = new[] { "нормальная", "хромота", "с опорой", "не ходит" }, defaultProperty = "нормальная" },
                                functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        immobilizationRecommendations = new { type = "string", title = "Рекомендации по иммобилизации (ортез, бандаж и др.)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (ЛФК, физиотерапия, массаж, механотерапия)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим физической активности, ограничения)", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ТРАВМАТОЛОГА-ОРТОПЕДА (ВЗРОСЛЫЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Интенсивность боли при выписке (ВАШ):</strong> {{subjective.painScaleVASFinal}}/10</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Итоговый статус опорно-двигательной системы</h4>
<p>{{objective.finalMusculoskeletalStatus}}</p>

<h4>Функциональный исход</h4>
<p><strong>Объем движений (итоговый):</strong> {{objective.functionalOutcome.rangeOfMotionFinal}}</p>
<p><strong>Мышечная сила (итоговая):</strong> {{objective.functionalOutcome.muscleStrengthFinal}}</p>
<p><strong>Походка (итоговая):</strong> {{objective.functionalOutcome.gaitFinal}}</p>
<p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по иммобилизации:</strong> {{plan.immobilizationRecommendations}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "ORTHO_ADULT_DISCHARGE",
            Title = "Заключительный осмотр травматолога-ортопеда (взрослый)",
            Description = "Заключительный осмотр травматолога-ортопеда для взрослых пациентов.",
            Specialty = AssessmentSpecialty.Orthopedist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 81
        };
    }

    // ============================================
    // ТРАВМАТОЛОГ-ОРТОПЕД - ДЕТСКИЙ
    // ============================================

    private DocTemplate CreateOrthopedistPediatricInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (со слов родителей/ребенка)", defaultProperty = "" },
                        painLocation = new { type = "string", title = "Локализация боли/нарушений", defaultProperty = "" },
                        painScaleVAS = new { type = "integer", title = "Интенсивность боли (ВАШ, 0-10, если ребенок может оценить)", minimum = 0, maximum = 10, defaultProperty = 0 },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания (когда началось, как развивалось)", defaultProperty = "" },
                        injuryMechanism = new { type = "string", title = "Механизм травмы (если была травма)", defaultProperty = "" },
                        functionalLimitations = new { type = "string", title = "Функциональные ограничения (что не может делать ребенок)", defaultProperty = "" },
                        birthHistory = new { type = "string", title = "Анамнез беременности и родов (течение беременности, роды, масса при рождении)", defaultProperty = "" },
                        earlyDevelopment = new { type = "string", title = "Анамнез раннего развития (первые месяцы жизни, когда начал сидеть, ползать, ходить)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные травмы, операции, заболевания ОДА)", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые препараты", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        familyHistory = new { type = "string", title = "Семейный анамнез (заболевания ОДА у родственников)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое" }, defaultProperty = "удовлетворительное" },
                                physicalDevelopment = new { type = "string", title = "Физическое развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                motorDevelopment = new { type = "string", title = "Моторное развитие (соответствие возрасту)", enumValues = new[] { "соответствует", "опережает", "отстает" }, defaultProperty = "соответствует" },
                                posture = new { type = "string", title = "Осанка", enumValues = new[] { "нормальная", "нарушена", "сколиоз", "кифоз", "лордоз" }, defaultProperty = "нормальная" },
                                gait = new { type = "string", title = "Походка", enumValues = new[] { "нормальная", "хромота", "с опорой", "не ходит" }, defaultProperty = "нормальная" },
                                limbLengthDiscrepancy = new { type = "string", title = "Разница длины конечностей", defaultProperty = "" },
                                limbAxis = new { type = "string", title = "Ось конечности", enumValues = new[] { "правильная", "вальгусная", "варусная" }, defaultProperty = "правильная" }
                            }
                        },
                        musculoskeletalExamination = new
                        {
                            type = "object",
                            title = "Осмотр опорно-двигательной системы",
                            properties = new
                            {
                                inspection = new { type = "string", title = "Осмотр (деформации, отеки, гематомы, асимметрия, атрофия мышц)", defaultProperty = "" },
                                palpation = new { type = "string", title = "Пальпация (болезненность, крепитация, температура, тонус мышц)", defaultProperty = "" },
                                rangeOfMotion = new
                                {
                                    type = "object",
                                    title = "Объем движений (активные и пассивные)",
                                    properties = new
                                    {
                                        affectedJoint = new { type = "string", title = "Пораженный сустав/сегмент", defaultProperty = "" },
                                        activeROM = new { type = "string", title = "Активные движения (объем, ограничения)", defaultProperty = "" },
                                        passiveROM = new { type = "string", title = "Пассивные движения (объем, ограничения)", defaultProperty = "" },
                                        contractures = new { type = "string", title = "Контрактуры (если есть)", defaultProperty = "" }
                                    }
                                },
                                muscleStrength = new
                                {
                                    type = "object",
                                    title = "Мышечная сила (по шкале 0-5, с учетом возраста)",
                                    properties = new
                                    {
                                        affectedMuscleGroup = new { type = "string", title = "Пораженная группа мышц", defaultProperty = "" },
                                        strengthRight = new { type = "integer", title = "Сила справа (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        strengthLeft = new { type = "integer", title = "Сила слева (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 }
                                    }
                                },
                                neurologicalStatus = new { type = "string", title = "Неврологический статус (чувствительность, рефлексы, симптомы натяжения)", defaultProperty = "" }
                            }
                        },
                        imagingStudies = new
                        {
                            type = "object",
                            title = "Инструментальные исследования",
                            properties = new
                            {
                                xray = new { type = "string", title = "Рентгенография (результаты)", defaultProperty = "" },
                                ct = new { type = "string", title = "КТ (результаты)", defaultProperty = "" },
                                mri = new { type = "string", title = "МРТ (результаты)", defaultProperty = "" },
                                ultrasound = new { type = "string", title = "УЗИ (результаты)", defaultProperty = "" },
                                otherStudies = new { type = "string", title = "Другие исследования", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        functionalImpairment = new { type = "string", title = "Степень функциональных нарушений", enumValues = new[] { "легкая", "средняя", "тяжелая", "критическая" }, defaultProperty = "средняя" },
                        developmentalDelay = new { type = "string", title = "Задержка моторного развития (если есть)", defaultProperty = "" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План ортопедического лечения (консервативное/оперативное)", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (обезболивающие, противовоспалительные и др.)", defaultProperty = "" },
                        immobilization = new { type = "string", title = "Иммобилизация (гипс, ортез, бандаж и др.)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (ЛФК, физиотерапия, массаж, механотерапия)", defaultProperty = "" },
                        developmentalSupport = new { type = "string", title = "Мероприятия по развитию (для детей с задержкой моторного развития)", defaultProperty = "" },
                        surgicalIndications = new { type = "string", title = "Показания к оперативному лечению (если есть)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим физической активности, ограничения)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ТРАВМАТОЛОГА-ОРТОПЕДА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Локализация боли/нарушений:</strong> {{subjective.painLocation}}</p>
<p><strong>Интенсивность боли (ВАШ):</strong> {{subjective.painScaleVAS}}/10</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>
<p><strong>Механизм травмы:</strong> {{subjective.injuryMechanism}}</p>
<p><strong>Функциональные ограничения:</strong> {{subjective.functionalLimitations}}</p>
<p><strong>Анамнез беременности и родов:</strong> {{subjective.birthHistory}}</p>
<p><strong>Анамнез раннего развития:</strong> {{subjective.earlyDevelopment}}</p>
<p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Физическое развитие:</strong> {{objective.generalExamination.physicalDevelopment}}</p>
<p><strong>Моторное развитие:</strong> {{objective.generalExamination.motorDevelopment}}</p>
<p><strong>Осанка:</strong> {{objective.generalExamination.posture}}</p>
<p><strong>Походка:</strong> {{objective.generalExamination.gait}}</p>
<p><strong>Разница длины конечностей:</strong> {{objective.generalExamination.limbLengthDiscrepancy}}</p>
<p><strong>Ось конечности:</strong> {{objective.generalExamination.limbAxis}}</p>

<h4>Осмотр опорно-двигательной системы</h4>
<p><strong>Осмотр:</strong> {{objective.musculoskeletalExamination.inspection}}</p>
<p><strong>Пальпация:</strong> {{objective.musculoskeletalExamination.palpation}}</p>

<h4>Объем движений</h4>
<p><strong>Пораженный сустав/сегмент:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.affectedJoint}}</p>
<p><strong>Активные движения:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.activeROM}}</p>
<p><strong>Пассивные движения:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.passiveROM}}</p>
<p><strong>Контрактуры:</strong> {{objective.musculoskeletalExamination.rangeOfMotion.contractures}}</p>

<h4>Мышечная сила</h4>
<p><strong>Пораженная группа мышц:</strong> {{objective.musculoskeletalExamination.muscleStrength.affectedMuscleGroup}}</p>
<p><strong>Сила справа:</strong> {{objective.musculoskeletalExamination.muscleStrength.strengthRight}}/5</p>
<p><strong>Сила слева:</strong> {{objective.musculoskeletalExamination.muscleStrength.strengthLeft}}/5</p>

<p><strong>Неврологический статус:</strong> {{objective.musculoskeletalExamination.neurologicalStatus}}</p>

<h4>Инструментальные исследования</h4>
<p><strong>Рентгенография:</strong> {{objective.imagingStudies.xray}}</p>
<p><strong>КТ:</strong> {{objective.imagingStudies.ct}}</p>
<p><strong>МРТ:</strong> {{objective.imagingStudies.mri}}</p>
<p><strong>УЗИ:</strong> {{objective.imagingStudies.ultrasound}}</p>
<p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Степень функциональных нарушений:</strong> {{assessment.functionalImpairment}}</p>
<p><strong>Задержка моторного развития:</strong> {{assessment.developmentalDelay}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План ортопедического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Иммобилизация:</strong> {{plan.immobilization}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Мероприятия по развитию:</strong> {{plan.developmentalSupport}}</p>
<p><strong>Показания к оперативному лечению:</strong> {{plan.surgicalIndications}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "ORTHO_PEDIATRIC_INITIAL",
            Title = "Первичный осмотр травматолога-ортопеда (детский)",
            Description = "Первичный осмотр травматолога-ортопеда для детей. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Orthopedist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 82
        };
    }

    private DocTemplate CreateOrthopedistPediatricFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы (со слов родителей/ребенка)", defaultProperty = "" },
                        painScaleVAS = new { type = "integer", title = "Интенсивность боли (ВАШ, 0-10)", minimum = 0, maximum = 10, defaultProperty = 0 },
                        functionalChanges = new { type = "string", title = "Изменение функциональных возможностей", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения/рекомендаций", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        musculoskeletalExaminationCurrent = new
                        {
                            type = "object",
                            title = "Осмотр опорно-двигательной системы (текущее состояние)",
                            properties = new
                            {
                                inspection = new { type = "string", title = "Осмотр (динамика деформаций, отеков)", defaultProperty = "" },
                                palpation = new { type = "string", title = "Пальпация (динамика болезненности)", defaultProperty = "" },
                                rangeOfMotionCurrent = new
                                {
                                    type = "object",
                                    title = "Объем движений (текущий)",
                                    properties = new
                                    {
                                        affectedJoint = new { type = "string", title = "Пораженный сустав/сегмент", defaultProperty = "" },
                                        activeROM = new { type = "string", title = "Активные движения (объем, динамика)", defaultProperty = "" },
                                        passiveROM = new { type = "string", title = "Пассивные движения (объем, динамика)", defaultProperty = "" }
                                    }
                                },
                                muscleStrengthCurrent = new
                                {
                                    type = "object",
                                    title = "Мышечная сила (текущая, по шкале 0-5)",
                                    properties = new
                                    {
                                        affectedMuscleGroup = new { type = "string", title = "Пораженная группа мышц", defaultProperty = "" },
                                        strengthRight = new { type = "integer", title = "Сила справа (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 },
                                        strengthLeft = new { type = "integer", title = "Сила слева (0-5)", minimum = 0, maximum = 5, defaultProperty = 5 }
                                    }
                                },
                                gait = new { type = "string", title = "Походка (динамика)", enumValues = new[] { "нормальная", "хромота", "с опорой", "не ходит", "улучшение", "ухудшение" }, defaultProperty = "нормальная" }
                            }
                        },
                        developmentDynamics = new
                        {
                            type = "object",
                            title = "Динамика развития",
                            properties = new
                            {
                                motorDevelopment = new { type = "string", title = "Моторное развитие (динамика)", enumValues = new[] { "улучшение", "стабильно", "ухудшение" }, defaultProperty = "стабильно" },
                                developmentDetails = new { type = "string", title = "Детальная динамика развития (достигнутые навыки)", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        functionalImprovement = new { type = "string", title = "Функциональное улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        immobilizationAdjustment = new { type = "string", title = "Коррекция иммобилизации (изменение режима, смена ортеза и др.)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий (ЛФК, физиотерапия, массаж)", defaultProperty = "" },
                        developmentalSupportAdjustment = new { type = "string", title = "Коррекция мероприятий по развитию", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Коррекция рекомендаций по образу жизни", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ТРАВМАТОЛОГА-ОРТОПЕДА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Интенсивность боли (ВАШ):</strong> {{subjective.painScaleVAS}}/10</p>
<p><strong>Изменение функциональных возможностей:</strong> {{subjective.functionalChanges}}</p>
<p><strong>Соблюдение лечения/рекомендаций:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>

<h4>Осмотр опорно-двигательной системы (текущее состояние)</h4>
<p><strong>Осмотр:</strong> {{objective.musculoskeletalExaminationCurrent.inspection}}</p>
<p><strong>Пальпация:</strong> {{objective.musculoskeletalExaminationCurrent.palpation}}</p>

<h4>Объем движений (текущий)</h4>
<p><strong>Пораженный сустав/сегмент:</strong> {{objective.musculoskeletalExaminationCurrent.rangeOfMotionCurrent.affectedJoint}}</p>
<p><strong>Активные движения:</strong> {{objective.musculoskeletalExaminationCurrent.rangeOfMotionCurrent.activeROM}}</p>
<p><strong>Пассивные движения:</strong> {{objective.musculoskeletalExaminationCurrent.rangeOfMotionCurrent.passiveROM}}</p>

<h4>Мышечная сила (текущая)</h4>
<p><strong>Пораженная группа мышц:</strong> {{objective.musculoskeletalExaminationCurrent.muscleStrengthCurrent.affectedMuscleGroup}}</p>
<p><strong>Сила справа:</strong> {{objective.musculoskeletalExaminationCurrent.muscleStrengthCurrent.strengthRight}}/5</p>
<p><strong>Сила слева:</strong> {{objective.musculoskeletalExaminationCurrent.muscleStrengthCurrent.strengthLeft}}/5</p>

<p><strong>Походка:</strong> {{objective.musculoskeletalExaminationCurrent.gait}}</p>

<h4>Динамика развития</h4>
<p><strong>Моторное развитие:</strong> {{objective.developmentDynamics.motorDevelopment}}</p>
<p><strong>Детальная динамика развития:</strong> {{objective.developmentDynamics.developmentDetails}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Функциональное улучшение:</strong> {{assessment.functionalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция иммобилизации:</strong> {{plan.immobilizationAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Коррекция мероприятий по развитию:</strong> {{plan.developmentalSupportAdjustment}}</p>
<p><strong>Коррекция рекомендаций по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "ORTHO_PEDIATRIC_FOLLOWUP",
            Title = "Повторный осмотр травматолога-ортопеда (детский)",
            Description = "Повторный осмотр травматолога-ортопеда для детей.",
            Specialty = AssessmentSpecialty.Orthopedist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 83
        };
    }

    private DocTemplate CreateOrthopedistPediatricDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы (со слов родителей/ребенка)", defaultProperty = "" },
                        painScaleVASFinal = new { type = "integer", title = "Интенсивность боли при выписке (ВАШ, 0-10)", minimum = 0, maximum = 10, defaultProperty = 0 },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        parentalSatisfaction = new { type = "string", title = "Удовлетворенность родителей лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 60, maximum = 200, defaultProperty = 100 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 15, maximum = 40, defaultProperty = 24 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 90, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        finalMusculoskeletalStatus = new { type = "string", title = "Итоговый статус опорно-двигательной системы (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new
                        {
                            type = "object",
                            title = "Функциональный исход",
                            properties = new
                            {
                                rangeOfMotionFinal = new { type = "string", title = "Объем движений (итоговый)", defaultProperty = "" },
                                muscleStrengthFinal = new { type = "string", title = "Мышечная сила (итоговая)", defaultProperty = "" },
                                gaitFinal = new { type = "string", title = "Походка (итоговая)", enumValues = new[] { "нормальная", "хромота", "с опорой", "не ходит" }, defaultProperty = "нормальная" },
                                functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" }
                            }
                        },
                        developmentalOutcome = new { type = "string", title = "Исход по моторному развитию (динамика)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния ребенка", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" },
                        developmentalPrognosis = new { type = "string", title = "Прогноз по моторному развитию", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        immobilizationRecommendations = new { type = "string", title = "Рекомендации по иммобилизации (ортез, бандаж и др.)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (ЛФК, физиотерапия, массаж, механотерапия)", defaultProperty = "" },
                        developmentalSupport = new { type = "string", title = "Рекомендации по развитию (для детей с задержкой моторного развития)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим физической активности, ограничения)", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" },
                        parentalGuidance = new { type = "string", title = "Рекомендации родителям (детальная инструкция)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ТРАВМАТОЛОГА-ОРТОПЕДА (ДЕТСКИЙ)</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Интенсивность боли при выписке (ВАШ):</strong> {{subjective.painScaleVASFinal}}/10</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность родителей лечением:</strong> {{subjective.parentalSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Итоговый статус опорно-двигательной системы</h4>
<p>{{objective.finalMusculoskeletalStatus}}</p>

<h4>Функциональный исход</h4>
<p><strong>Объем движений (итоговый):</strong> {{objective.functionalOutcome.rangeOfMotionFinal}}</p>
<p><strong>Мышечная сила (итоговая):</strong> {{objective.functionalOutcome.muscleStrengthFinal}}</p>
<p><strong>Походка (итоговая):</strong> {{objective.functionalOutcome.gaitFinal}}</p>
<p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p>

<h4>Исход по моторному развитию</h4>
<p>{{objective.developmentalOutcome}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния ребенка:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>
<p><strong>Прогноз по моторному развитию:</strong> {{assessment.developmentalPrognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по иммобилизации:</strong> {{plan.immobilizationRecommendations}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по развитию:</strong> {{plan.developmentalSupport}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>
<p><strong>Рекомендации родителям:</strong> {{plan.parentalGuidance}}</p>";

        return new DocTemplate
        {
            Code = "ORTHO_PEDIATRIC_DISCHARGE",
            Title = "Заключительный осмотр травматолога-ортопеда (детский)",
            Description = "Заключительный осмотр травматолога-ортопеда для детей.",
            Specialty = AssessmentSpecialty.Orthopedist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 84
        };
    }

    // ============================================
    // ПУЛЬМОНОЛОГ
    // ============================================

    private DocTemplate CreatePulmonologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (кашель, одышка, боль в груди, кровохарканье и др.)", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания (когда началось, как развивалось)", defaultProperty = "" },
                        cough = new
                        {
                            type = "object",
                            title = "Кашель",
                            properties = new
                            {
                                presence = new { type = "string", title = "Наличие кашля", enumValues = new[] { "нет", "сухой", "влажный", "приступообразный" }, defaultProperty = "нет" },
                                duration = new { type = "string", title = "Длительность кашля", defaultProperty = "" },
                                timeOfDay = new { type = "string", title = "Время суток (когда усиливается)", defaultProperty = "" },
                                triggers = new { type = "string", title = "Провоцирующие факторы", defaultProperty = "" }
                            }
                        },
                        dyspnea = new
                        {
                            type = "object",
                            title = "Одышка",
                            properties = new
                            {
                                presence = new { type = "string", title = "Наличие одышки", enumValues = new[] { "нет", "при нагрузке", "в покое", "ночная" }, defaultProperty = "нет" },
                                severity = new { type = "string", title = "Степень одышки (по шкале mMRC)", enumValues = new[] { "0", "1", "2", "3", "4" }, defaultProperty = "0" }
                            }
                        },
                        sputum = new
                        {
                            type = "object",
                            title = "Мокрота",
                            properties = new
                            {
                                presence = new { type = "string", title = "Наличие мокроты", enumValues = new[] { "нет", "слизистая", "гнойная", "с кровью" }, defaultProperty = "нет" },
                                amount = new { type = "string", title = "Количество мокроты", enumValues = new[] { "скудная", "умеренная", "обильная" }, defaultProperty = "скудная" },
                                color = new { type = "string", title = "Цвет мокроты", defaultProperty = "" }
                            }
                        },
                        chestPain = new { type = "string", title = "Боль в груди (характер, локализация, связь с дыханием)", defaultProperty = "" },
                        hemoptysis = new { type = "string", title = "Кровохарканье (если есть)", defaultProperty = "" },
                        smokingHistory = new
                        {
                            type = "object",
                            title = "Анамнез курения",
                            properties = new
                            {
                                smokingStatus = new { type = "string", title = "Статус курения", enumValues = new[] { "не курит", "курит", "бросил курить" }, defaultProperty = "не курит" },
                                packYears = new { type = "number", title = "Пачко-лет (если курит/курил)", minimum = 0, maximum = 200, defaultProperty = 0 },
                                quitDate = new { type = "string", title = "Дата отказа от курения (если бросил)", defaultProperty = "" }
                            }
                        },
                        occupationalExposure = new { type = "string", title = "Профессиональные вредности (пыль, газы, химические вещества)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные заболевания легких, операции, травмы)", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые препараты (бронхолитики, ингаляторы, антибиотики и др.)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции (особенно на лекарства, пыль, пыльцу)", defaultProperty = "" },
                        familyHistory = new { type = "string", title = "Семейный анамнез (заболевания легких у родственников)", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (условия жизни, вредные привычки)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (обязательно)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое", "крайне тяжелое" }, defaultProperty = "удовлетворительное" },
                                consciousness = new { type = "string", title = "Сознание", enumValues = new[] { "ясное", "оглушение", "сопор", "кома" }, defaultProperty = "ясное" },
                                position = new { type = "string", title = "Положение пациента", enumValues = new[] { "активное", "вынужденное", "ортопноэ" }, defaultProperty = "активное" },
                                cyanosis = new { type = "string", title = "Цианоз", enumValues = new[] { "нет", "периферический", "центральный", "смешанный" }, defaultProperty = "нет" },
                                clubbing = new { type = "string", title = "Барабанные палочки (пальцы Гиппократа)", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" }
                            }
                        },
                        chestExamination = new
                        {
                            type = "object",
                            title = "Осмотр грудной клетки",
                            properties = new
                            {
                                shape = new { type = "string", title = "Форма грудной клетки", enumValues = new[] { "нормальная", "бочкообразная", "воронкообразная", "килевидная", "асимметрия" }, defaultProperty = "нормальная" },
                                symmetry = new { type = "string", title = "Симметричность участия в дыхании", enumValues = new[] { "симметрично", "асимметрично" }, defaultProperty = "симметрично" },
                                retractions = new { type = "string", title = "Втяжения межреберий, надключичных ямок", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" },
                                accessoryMuscles = new { type = "string", title = "Участие вспомогательных мышц в дыхании", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" }
                            }
                        },
                        percussion = new
                        {
                            type = "object",
                            title = "Перкуссия легких",
                            properties = new
                            {
                                rightLung = new { type = "string", title = "Правое легкое", enumValues = new[] { "ясный легочный звук", "притупление", "тупой звук", "коробочный звук", "тимпанит" }, defaultProperty = "ясный легочный звук" },
                                leftLung = new { type = "string", title = "Левое легкое", enumValues = new[] { "ясный легочный звук", "притупление", "тупой звук", "коробочный звук", "тимпанит" }, defaultProperty = "ясный легочный звук" },
                                borders = new { type = "string", title = "Границы легких (верхние, нижние)", defaultProperty = "" }
                            }
                        },
                        auscultation = new
                        {
                            type = "object",
                            title = "Аускультация легких",
                            properties = new
                            {
                                rightLung = new { type = "string", title = "Правое легкое", enumValues = new[] { "дыхание везикулярное", "жесткое", "ослабленное", "бронхиальное", "отсутствует" }, defaultProperty = "дыхание везикулярное" },
                                leftLung = new { type = "string", title = "Левое легкое", enumValues = new[] { "дыхание везикулярное", "жесткое", "ослабленное", "бронхиальное", "отсутствует" }, defaultProperty = "дыхание везикулярное" },
                                wheezes = new { type = "string", title = "Хрипы (сухие, влажные, мелкопузырчатые, крупнопузырчатые)", defaultProperty = "" },
                                rales = new { type = "string", title = "Крепитация", defaultProperty = "" },
                                pleuralRub = new { type = "string", title = "Шум трения плевры", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" },
                                localization = new { type = "string", title = "Локализация патологических звуков", defaultProperty = "" }
                            }
                        },
                        pulmonaryFunctionTests = new
                        {
                            type = "object",
                            title = "Функция внешнего дыхания (если проводилась)",
                            properties = new
                            {
                                fev1 = new { type = "number", title = "ОФВ1 (л)", minimum = 0, maximum = 10, defaultProperty = 0 },
                                fvc = new { type = "number", title = "ФЖЕЛ (л)", minimum = 0, maximum = 10, defaultProperty = 0 },
                                fev1Fvc = new { type = "number", title = "ОФВ1/ФЖЕЛ (%)", minimum = 0, maximum = 100, defaultProperty = 0 },
                                interpretation = new { type = "string", title = "Интерпретация (норма, обструкция, рестрикция)", defaultProperty = "" }
                            }
                        },
                        imagingStudies = new
                        {
                            type = "object",
                            title = "Инструментальные исследования",
                            properties = new
                            {
                                chestXray = new { type = "string", title = "Рентгенография органов грудной клетки (результаты)", defaultProperty = "" },
                                ct = new { type = "string", title = "КТ органов грудной клетки (результаты)", defaultProperty = "" },
                                otherStudies = new { type = "string", title = "Другие исследования (бронхоскопия, биопсия и др.)", defaultProperty = "" }
                            }
                        },
                        laboratoryResults = new
                        {
                            type = "object",
                            title = "Результаты лабораторных исследований",
                            properties = new
                            {
                                sputumAnalysis = new { type = "string", title = "Анализ мокроты (микроскопия, посев)", defaultProperty = "" },
                                bloodTests = new { type = "string", title = "Анализы крови (ОАК, биохимия, газовый состав)", defaultProperty = "" },
                                otherTests = new { type = "string", title = "Другие анализы", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" },
                        functionalClass = new { type = "string", title = "Функциональный класс (для ХОБЛ, БА и др.)", defaultProperty = "" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План пульмонологического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (бронхолитики, ингаляторы, антибиотики, муколитики и др.)", defaultProperty = "" },
                        oxygenTherapy = new { type = "string", title = "Кислородная терапия (если показана)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (дыхательная гимнастика, ЛФК, физиотерапия)", defaultProperty = "" },
                        smokingCessation = new { type = "string", title = "Рекомендации по отказу от курения (если применимо)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (избегание провоцирующих факторов, диета)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ПУЛЬМОНОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>

<h4>Кашель</h4>
<p><strong>Наличие кашля:</strong> {{subjective.cough.presence}}</p>
<p><strong>Длительность кашля:</strong> {{subjective.cough.duration}}</p>
<p><strong>Время суток:</strong> {{subjective.cough.timeOfDay}}</p>
<p><strong>Провоцирующие факторы:</strong> {{subjective.cough.triggers}}</p>

<h4>Одышка</h4>
<p><strong>Наличие одышки:</strong> {{subjective.dyspnea.presence}}</p>
<p><strong>Степень одышки (mMRC):</strong> {{subjective.dyspnea.severity}}</p>

<h4>Мокрота</h4>
<p><strong>Наличие мокроты:</strong> {{subjective.sputum.presence}}</p>
<p><strong>Количество:</strong> {{subjective.sputum.amount}}</p>
<p><strong>Цвет:</strong> {{subjective.sputum.color}}</p>

<p><strong>Боль в груди:</strong> {{subjective.chestPain}}</p>
<p><strong>Кровохарканье:</strong> {{subjective.hemoptysis}}</p>

<h4>Анамнез курения</h4>
<p><strong>Статус курения:</strong> {{subjective.smokingHistory.smokingStatus}}</p>
<p><strong>Пачко-лет:</strong> {{subjective.smokingHistory.packYears}}</p>
<p><strong>Дата отказа от курения:</strong> {{subjective.smokingHistory.quitDate}}</p>

<p><strong>Профессиональные вредности:</strong> {{subjective.occupationalExposure}}</p>
<p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Сознание:</strong> {{objective.generalExamination.consciousness}}</p>
<p><strong>Положение пациента:</strong> {{objective.generalExamination.position}}</p>
<p><strong>Цианоз:</strong> {{objective.generalExamination.cyanosis}}</p>
<p><strong>Барабанные палочки:</strong> {{objective.generalExamination.clubbing}}</p>

<h4>Осмотр грудной клетки</h4>
<p><strong>Форма:</strong> {{objective.chestExamination.shape}}</p>
<p><strong>Симметричность:</strong> {{objective.chestExamination.symmetry}}</p>
<p><strong>Втяжения:</strong> {{objective.chestExamination.retractions}}</p>
<p><strong>Вспомогательные мышцы:</strong> {{objective.chestExamination.accessoryMuscles}}</p>

<h4>Перкуссия легких</h4>
<p><strong>Правое легкое:</strong> {{objective.percussion.rightLung}}</p>
<p><strong>Левое легкое:</strong> {{objective.percussion.leftLung}}</p>
<p><strong>Границы легких:</strong> {{objective.percussion.borders}}</p>

<h4>Аускультация легких</h4>
<p><strong>Правое легкое:</strong> {{objective.auscultation.rightLung}}</p>
<p><strong>Левое легкое:</strong> {{objective.auscultation.leftLung}}</p>
<p><strong>Хрипы:</strong> {{objective.auscultation.wheezes}}</p>
<p><strong>Крепитация:</strong> {{objective.auscultation.rales}}</p>
<p><strong>Шум трения плевры:</strong> {{objective.auscultation.pleuralRub}}</p>
<p><strong>Локализация патологических звуков:</strong> {{objective.auscultation.localization}}</p>

<h4>Функция внешнего дыхания</h4>
<p><strong>ОФВ1:</strong> {{objective.pulmonaryFunctionTests.fev1}} л</p>
<p><strong>ФЖЕЛ:</strong> {{objective.pulmonaryFunctionTests.fvc}} л</p>
<p><strong>ОФВ1/ФЖЕЛ:</strong> {{objective.pulmonaryFunctionTests.fev1Fvc}}%</p>
<p><strong>Интерпретация:</strong> {{objective.pulmonaryFunctionTests.interpretation}}</p>

<h4>Инструментальные исследования</h4>
<p><strong>Рентгенография ОГК:</strong> {{objective.imagingStudies.chestXray}}</p>
<p><strong>КТ ОГК:</strong> {{objective.imagingStudies.ct}}</p>
<p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p>

<h4>Результаты лабораторных исследований</h4>
<p><strong>Анализ мокроты:</strong> {{objective.laboratoryResults.sputumAnalysis}}</p>
<p><strong>Анализы крови:</strong> {{objective.laboratoryResults.bloodTests}}</p>
<p><strong>Другие анализы:</strong> {{objective.laboratoryResults.otherTests}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Функциональный класс:</strong> {{assessment.functionalClass}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План пульмонологического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Кислородная терапия:</strong> {{plan.oxygenTherapy}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Рекомендации по отказу от курения:</strong> {{plan.smokingCessation}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "PULMO_INITIAL",
            Title = "Первичный осмотр пульмонолога",
            Description = "Первичный осмотр пульмонолога с оценкой дыхательной системы, аускультации, перкуссии. Соответствует федеральным стандартам РФ в области здравоохранения.",
            Specialty = AssessmentSpecialty.Pulmonologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 100
        };
    }

    private DocTemplate CreatePulmonologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        coughChanges = new { type = "string", title = "Динамика кашля", defaultProperty = "" },
                        dyspneaChanges = new { type = "string", title = "Динамика одышки", defaultProperty = "" },
                        sputumChanges = new { type = "string", title = "Динамика мокроты", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" },
                        smokingStatus = new { type = "string", title = "Статус курения (динамика)", enumValues = new[] { "не курит", "курит", "бросил курить", "уменьшил" }, defaultProperty = "не курит" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        chestExaminationCurrent = new
                        {
                            type = "object",
                            title = "Осмотр грудной клетки (текущее состояние)",
                            properties = new
                            {
                                shape = new { type = "string", title = "Форма грудной клетки", enumValues = new[] { "нормальная", "бочкообразная", "асимметрия" }, defaultProperty = "нормальная" },
                                symmetry = new { type = "string", title = "Симметричность участия в дыхании", enumValues = new[] { "симметрично", "асимметрично" }, defaultProperty = "симметрично" }
                            }
                        },
                        auscultationCurrent = new
                        {
                            type = "object",
                            title = "Аускультация легких (текущее состояние)",
                            properties = new
                            {
                                rightLung = new { type = "string", title = "Правое легкое", enumValues = new[] { "дыхание везикулярное", "жесткое", "ослабленное", "бронхиальное" }, defaultProperty = "дыхание везикулярное" },
                                leftLung = new { type = "string", title = "Левое легкое", enumValues = new[] { "дыхание везикулярное", "жесткое", "ослабленное", "бронхиальное" }, defaultProperty = "дыхание везикулярное" },
                                wheezes = new { type = "string", title = "Хрипы (динамика)", defaultProperty = "" },
                                rales = new { type = "string", title = "Крепитация (динамика)", defaultProperty = "" }
                            }
                        },
                        pulmonaryFunctionTestsCurrent = new
                        {
                            type = "object",
                            title = "Функция внешнего дыхания (текущая, если проводилась)",
                            properties = new
                            {
                                fev1 = new { type = "number", title = "ОФВ1 (л)", minimum = 0, maximum = 10, defaultProperty = 0 },
                                fvc = new { type = "number", title = "ФЖЕЛ (л)", minimum = 0, maximum = 10, defaultProperty = 0 },
                                fev1Fvc = new { type = "number", title = "ОФВ1/ФЖЕЛ (%)", minimum = 0, maximum = 100, defaultProperty = 0 },
                                interpretation = new { type = "string", title = "Интерпретация (динамика)", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        functionalImprovement = new { type = "string", title = "Функциональное улучшение (по ФВД, одышке)", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        oxygenTherapyAdjustment = new { type = "string", title = "Коррекция кислородной терапии (если применимо)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий", defaultProperty = "" },
                        smokingCessation = new { type = "string", title = "Рекомендации по отказу от курения (если применимо)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Коррекция рекомендаций по образу жизни", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ПУЛЬМОНОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Динамика кашля:</strong> {{subjective.coughChanges}}</p>
<p><strong>Динамика одышки:</strong> {{subjective.dyspneaChanges}}</p>
<p><strong>Динамика мокроты:</strong> {{subjective.sputumChanges}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>
<p><strong>Статус курения:</strong> {{subjective.smokingStatus}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>

<h4>Осмотр грудной клетки (текущее состояние)</h4>
<p><strong>Форма:</strong> {{objective.chestExaminationCurrent.shape}}</p>
<p><strong>Симметричность:</strong> {{objective.chestExaminationCurrent.symmetry}}</p>

<h4>Аускультация легких (текущее состояние)</h4>
<p><strong>Правое легкое:</strong> {{objective.auscultationCurrent.rightLung}}</p>
<p><strong>Левое легкое:</strong> {{objective.auscultationCurrent.leftLung}}</p>
<p><strong>Хрипы:</strong> {{objective.auscultationCurrent.wheezes}}</p>
<p><strong>Крепитация:</strong> {{objective.auscultationCurrent.rales}}</p>

<h4>Функция внешнего дыхания (текущая)</h4>
<p><strong>ОФВ1:</strong> {{objective.pulmonaryFunctionTestsCurrent.fev1}} л</p>
<p><strong>ФЖЕЛ:</strong> {{objective.pulmonaryFunctionTestsCurrent.fvc}} л</p>
<p><strong>ОФВ1/ФЖЕЛ:</strong> {{objective.pulmonaryFunctionTestsCurrent.fev1Fvc}}%</p>
<p><strong>Интерпретация:</strong> {{objective.pulmonaryFunctionTestsCurrent.interpretation}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Функциональное улучшение:</strong> {{assessment.functionalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция кислородной терапии:</strong> {{plan.oxygenTherapyAdjustment}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Рекомендации по отказу от курения:</strong> {{plan.smokingCessation}}</p>
<p><strong>Коррекция рекомендаций по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "PULMO_FOLLOWUP",
            Title = "Повторный осмотр пульмонолога",
            Description = "Повторный осмотр пульмонолога. Оценка динамики состояния.",
            Specialty = AssessmentSpecialty.Pulmonologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 101
        };
    }

    private DocTemplate CreatePulmonologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы пациента", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" },
                        smokingStatusFinal = new { type = "string", title = "Статус курения при выписке", enumValues = new[] { "не курит", "курит", "бросил курить" }, defaultProperty = "не курит" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        finalRespiratoryStatus = new { type = "string", title = "Итоговый статус дыхательной системы (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new
                        {
                            type = "object",
                            title = "Функциональный исход",
                            properties = new
                            {
                                pulmonaryFunctionFinal = new { type = "string", title = "Функция внешнего дыхания (итоговая)", defaultProperty = "" },
                                dyspneaLevel = new { type = "string", title = "Уровень одышки (итоговый, по шкале mMRC)", enumValues = new[] { "0", "1", "2", "3", "4" }, defaultProperty = "0" },
                                functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        oxygenTherapyRecommendations = new { type = "string", title = "Рекомендации по кислородной терапии (если показана)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (дыхательная гимнастика, ЛФК, физиотерапия)", defaultProperty = "" },
                        smokingCessation = new { type = "string", title = "Рекомендации по отказу от курения (если применимо)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (избегание провоцирующих факторов, диета)", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ПУЛЬМОНОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p>
<p><strong>Статус курения при выписке:</strong> {{subjective.smokingStatusFinal}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Итоговый статус дыхательной системы</h4>
<p>{{objective.finalRespiratoryStatus}}</p>

<h4>Функциональный исход</h4>
<p><strong>Функция внешнего дыхания (итоговая):</strong> {{objective.functionalOutcome.pulmonaryFunctionFinal}}</p>
<p><strong>Уровень одышки (итоговый, mMRC):</strong> {{objective.functionalOutcome.dyspneaLevel}}</p>
<p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по кислородной терапии:</strong> {{plan.oxygenTherapyRecommendations}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по отказу от курения:</strong> {{plan.smokingCessation}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "PULMO_DISCHARGE",
            Title = "Заключительный осмотр пульмонолога",
            Description = "Заключительный осмотр пульмонолога.",
            Specialty = AssessmentSpecialty.Pulmonologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 102
        };
    }

    // ============================================
    // КАРДИОЛОГ
    // ============================================

    private DocTemplate CreateCardiologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (боль в груди, одышка, сердцебиение, головокружение, отеки и др.)", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания (когда началось, как развивалось)", defaultProperty = "" },
                        chestPain = new
                        {
                            type = "object",
                            title = "Боль в груди",
                            properties = new
                            {
                                presence = new { type = "string", title = "Наличие боли", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" },
                                character = new { type = "string", title = "Характер боли", enumValues = new[] { "давящая", "сжимающая", "жгучая", "колющая", "ноющая" }, defaultProperty = "" },
                                location = new { type = "string", title = "Локализация", defaultProperty = "" },
                                radiation = new { type = "string", title = "Иррадиация (в руку, челюсть, спину и др.)", defaultProperty = "" },
                                triggers = new { type = "string", title = "Провоцирующие факторы (физическая нагрузка, стресс и др.)", defaultProperty = "" },
                                duration = new { type = "string", title = "Длительность", defaultProperty = "" }
                            }
                        },
                        dyspnea = new
                        {
                            type = "object",
                            title = "Одышка",
                            properties = new
                            {
                                presence = new { type = "string", title = "Наличие одышки", enumValues = new[] { "нет", "при нагрузке", "в покое", "ночная" }, defaultProperty = "нет" },
                                severity = new { type = "string", title = "Степень одышки (по NYHA)", enumValues = new[] { "I", "II", "III", "IV" }, defaultProperty = "" }
                            }
                        },
                        palpitations = new { type = "string", title = "Сердцебиение (перебои, ощущение замирания сердца)", defaultProperty = "" },
                        dizziness = new { type = "string", title = "Головокружение, обмороки", defaultProperty = "" },
                        edema = new { type = "string", title = "Отеки (локализация, время появления)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные заболевания ССС, операции, инфаркты, инсульты)", defaultProperty = "" },
                        riskFactors = new
                        {
                            type = "object",
                            title = "Факторы риска ССЗ",
                            properties = new
                            {
                                hypertension = new { type = "boolean", title = "Артериальная гипертензия", defaultProperty = false },
                                diabetes = new { type = "boolean", title = "Сахарный диабет", defaultProperty = false },
                                smoking = new { type = "boolean", title = "Курение", defaultProperty = false },
                                hyperlipidemia = new { type = "boolean", title = "Гиперлипидемия", defaultProperty = false },
                                familyHistory = new { type = "string", title = "Семейный анамнез ССЗ", defaultProperty = "" }
                            }
                        },
                        medications = new { type = "string", title = "Принимаемые препараты (антигипертензивные, антиаритмические, антикоагулянты и др.)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (образ жизни, физическая активность, вредные привычки)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (обязательно)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "ЧСС (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                pulseRhythm = new { type = "string", title = "Ритм пульса", enumValues = new[] { "регулярный", "нерегулярный", "мерцательная аритмия", "экстрасистолия" }, defaultProperty = "регулярный" },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое", "крайне тяжелое" }, defaultProperty = "удовлетворительное" },
                                consciousness = new { type = "string", title = "Сознание", enumValues = new[] { "ясное", "оглушение", "сопор", "кома" }, defaultProperty = "ясное" },
                                skinColor = new { type = "string", title = "Цвет кожных покровов", enumValues = new[] { "нормальный", "бледный", "цианотичный", "гиперемия" }, defaultProperty = "нормальный" },
                                edema = new { type = "string", title = "Отеки (локализация, выраженность)", defaultProperty = "" },
                                jugularVeinDistention = new { type = "string", title = "Набухание шейных вен", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" }
                            }
                        },
                        cardiovascularExamination = new
                        {
                            type = "object",
                            title = "Осмотр сердечно-сосудистой системы",
                            properties = new
                            {
                                heartBorders = new { type = "string", title = "Границы сердца (перкуссия)", defaultProperty = "" },
                                apexBeat = new { type = "string", title = "Верхушечный толчок (локализация, характер)", defaultProperty = "" },
                                heartSounds = new
                                {
                                    type = "object",
                                    title = "Тоны сердца",
                                    properties = new
                                    {
                                        firstSound = new { type = "string", title = "I тон", enumValues = new[] { "ясный", "приглушен", "глухой", "усилен", "расщеплен" }, defaultProperty = "ясный" },
                                        secondSound = new { type = "string", title = "II тон", enumValues = new[] { "ясный", "приглушен", "глухой", "усилен", "расщеплен" }, defaultProperty = "ясный" },
                                        additionalSounds = new { type = "string", title = "Дополнительные тоны (III, IV тон, щелчок открытия митрального клапана)", defaultProperty = "" }
                                    }
                                },
                                murmurs = new
                                {
                                    type = "object",
                                    title = "Шумы сердца",
                                    properties = new
                                    {
                                        presence = new { type = "string", title = "Наличие шумов", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" },
                                        location = new { type = "string", title = "Локализация (точка выслушивания)", defaultProperty = "" },
                                        timing = new { type = "string", title = "Фаза (систолический, диастолический)", defaultProperty = "" },
                                        character = new { type = "string", title = "Характер (дующий, грубый, музыкальный)", defaultProperty = "" },
                                        intensity = new { type = "string", title = "Интенсивность (I-VI)", defaultProperty = "" },
                                        radiation = new { type = "string", title = "Иррадиация", defaultProperty = "" }
                                    }
                                },
                                peripheralPulses = new
                                {
                                    type = "object",
                                    title = "Периферический пульс",
                                    properties = new
                                    {
                                        radial = new { type = "string", title = "Лучевой", enumValues = new[] { "удовлетворительный", "слабый", "отсутствует", "асимметрия" }, defaultProperty = "удовлетворительный" },
                                        femoral = new { type = "string", title = "Бедренный", enumValues = new[] { "удовлетворительный", "слабый", "отсутствует" }, defaultProperty = "удовлетворительный" },
                                        pedal = new { type = "string", title = "Педальный", enumValues = new[] { "удовлетворительный", "слабый", "отсутствует" }, defaultProperty = "удовлетворительный" }
                                    }
                                }
                            }
                        },
                        ecg = new
                        {
                            type = "object",
                            title = "Электрокардиография",
                            properties = new
                            {
                                rhythm = new { type = "string", title = "Ритм", enumValues = new[] { "синусовый", "мерцательная аритмия", "трепетание предсердий", "экстрасистолия", "другое" }, defaultProperty = "синусовый" },
                                heartRate = new { type = "integer", title = "ЧСС по ЭКГ (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                axis = new { type = "string", title = "Электрическая ось сердца", enumValues = new[] { "нормальная", "отклонена влево", "отклонена вправо", "резко отклонена" }, defaultProperty = "нормальная" },
                                intervals = new { type = "string", title = "Интервалы (PQ, QRS, QT)", defaultProperty = "" },
                                stSegment = new { type = "string", title = "Сегмент ST (элевация, депрессия, изоэлектричен)", defaultProperty = "" },
                                tWave = new { type = "string", title = "Зубец T (нормальный, инвертированный, высокий)", defaultProperty = "" },
                                findings = new { type = "string", title = "Другие находки на ЭКГ (блокады, гипертрофии, ишемия и др.)", defaultProperty = "" }
                            }
                        },
                        imagingStudies = new
                        {
                            type = "object",
                            title = "Инструментальные исследования",
                            properties = new
                            {
                                echocardiography = new { type = "string", title = "Эхокардиография (результаты)", defaultProperty = "" },
                                stressTest = new { type = "string", title = "Нагрузочные пробы (велоэргометрия, тредмил и др.)", defaultProperty = "" },
                                holter = new { type = "string", title = "Холтеровское мониторирование (результаты)", defaultProperty = "" },
                                coronaryAngiography = new { type = "string", title = "Коронарография (результаты)", defaultProperty = "" },
                                otherStudies = new { type = "string", title = "Другие исследования (КТ, МРТ сердца и др.)", defaultProperty = "" }
                            }
                        },
                        laboratoryResults = new
                        {
                            type = "object",
                            title = "Результаты лабораторных исследований",
                            properties = new
                            {
                                troponin = new { type = "string", title = "Тропонин (если определялся)", defaultProperty = "" },
                                bnp = new { type = "string", title = "BNP/NT-proBNP (если определялся)", defaultProperty = "" },
                                lipidProfile = new { type = "string", title = "Липидный профиль (холестерин, ЛПНП, ЛПВП, триглицериды)", defaultProperty = "" },
                                bloodTests = new { type = "string", title = "Другие анализы крови (ОАК, биохимия, коагулограмма)", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" },
                        functionalClass = new { type = "string", title = "Функциональный класс (NYHA для СН, CCS для ИБС)", defaultProperty = "" },
                        riskStratification = new { type = "string", title = "Стратификация риска (низкий, средний, высокий, очень высокий)", defaultProperty = "" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План кардиологического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (антигипертензивные, антиаритмические, антикоагулянты, статины и др.)", defaultProperty = "" },
                        interventionalProcedures = new { type = "string", title = "Интервенционные процедуры (стентирование, абляция и др., если показаны)", defaultProperty = "" },
                        rehabilitation = new { type = "string", title = "Реабилитационные мероприятия (кардиореабилитация, ЛФК, физиотерапия)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (диета, физическая активность, отказ от курения)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР КАРДИОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>

<h4>Боль в груди</h4>
<p><strong>Наличие боли:</strong> {{subjective.chestPain.presence}}</p>
<p><strong>Характер боли:</strong> {{subjective.chestPain.character}}</p>
<p><strong>Локализация:</strong> {{subjective.chestPain.location}}</p>
<p><strong>Иррадиация:</strong> {{subjective.chestPain.radiation}}</p>
<p><strong>Провоцирующие факторы:</strong> {{subjective.chestPain.triggers}}</p>
<p><strong>Длительность:</strong> {{subjective.chestPain.duration}}</p>

<h4>Одышка</h4>
<p><strong>Наличие одышки:</strong> {{subjective.dyspnea.presence}}</p>
<p><strong>Степень одышки (NYHA):</strong> {{subjective.dyspnea.severity}}</p>

<p><strong>Сердцебиение:</strong> {{subjective.palpitations}}</p>
<p><strong>Головокружение, обмороки:</strong> {{subjective.dizziness}}</p>
<p><strong>Отеки:</strong> {{subjective.edema}}</p>
<p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p>

<h4>Факторы риска ССЗ</h4>
<p><strong>Артериальная гипертензия:</strong> {{#subjective.riskFactors.hypertension}}Да{{/subjective.riskFactors.hypertension}}{{^subjective.riskFactors.hypertension}}Нет{{/subjective.riskFactors.hypertension}}</p>
<p><strong>Сахарный диабет:</strong> {{#subjective.riskFactors.diabetes}}Да{{/subjective.riskFactors.diabetes}}{{^subjective.riskFactors.diabetes}}Нет{{/subjective.riskFactors.diabetes}}</p>
<p><strong>Курение:</strong> {{#subjective.riskFactors.smoking}}Да{{/subjective.riskFactors.smoking}}{{^subjective.riskFactors.smoking}}Нет{{/subjective.riskFactors.smoking}}</p>
<p><strong>Гиперлипидемия:</strong> {{#subjective.riskFactors.hyperlipidemia}}Да{{/subjective.riskFactors.hyperlipidemia}}{{^subjective.riskFactors.hyperlipidemia}}Нет{{/subjective.riskFactors.hyperlipidemia}}</p>
<p><strong>Семейный анамнез ССЗ:</strong> {{subjective.riskFactors.familyHistory}}</p>

<p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>ЧСС:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Ритм пульса:</strong> {{objective.vitalSigns.pulseRhythm}}</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Сознание:</strong> {{objective.generalExamination.consciousness}}</p>
<p><strong>Цвет кожных покровов:</strong> {{objective.generalExamination.skinColor}}</p>
<p><strong>Отеки:</strong> {{objective.generalExamination.edema}}</p>
<p><strong>Набухание шейных вен:</strong> {{objective.generalExamination.jugularVeinDistention}}</p>

<h4>Осмотр сердечно-сосудистой системы</h4>
<p><strong>Границы сердца:</strong> {{objective.cardiovascularExamination.heartBorders}}</p>
<p><strong>Верхушечный толчок:</strong> {{objective.cardiovascularExamination.apexBeat}}</p>

<h4>Тоны сердца</h4>
<p><strong>I тон:</strong> {{objective.cardiovascularExamination.heartSounds.firstSound}}</p>
<p><strong>II тон:</strong> {{objective.cardiovascularExamination.heartSounds.secondSound}}</p>
<p><strong>Дополнительные тоны:</strong> {{objective.cardiovascularExamination.heartSounds.additionalSounds}}</p>

<h4>Шумы сердца</h4>
<p><strong>Наличие шумов:</strong> {{objective.cardiovascularExamination.murmurs.presence}}</p>
<p><strong>Локализация:</strong> {{objective.cardiovascularExamination.murmurs.location}}</p>
<p><strong>Фаза:</strong> {{objective.cardiovascularExamination.murmurs.timing}}</p>
<p><strong>Характер:</strong> {{objective.cardiovascularExamination.murmurs.character}}</p>
<p><strong>Интенсивность:</strong> {{objective.cardiovascularExamination.murmurs.intensity}}</p>
<p><strong>Иррадиация:</strong> {{objective.cardiovascularExamination.murmurs.radiation}}</p>

<h4>Периферический пульс</h4>
<p><strong>Лучевой:</strong> {{objective.cardiovascularExamination.peripheralPulses.radial}}</p>
<p><strong>Бедренный:</strong> {{objective.cardiovascularExamination.peripheralPulses.femoral}}</p>
<p><strong>Педальный:</strong> {{objective.cardiovascularExamination.peripheralPulses.pedal}}</p>

<h4>Электрокардиография</h4>
<p><strong>Ритм:</strong> {{objective.ecg.rhythm}}</p>
<p><strong>ЧСС по ЭКГ:</strong> {{objective.ecg.heartRate}} уд/мин</p>
<p><strong>Электрическая ось сердца:</strong> {{objective.ecg.axis}}</p>
<p><strong>Интервалы:</strong> {{objective.ecg.intervals}}</p>
<p><strong>Сегмент ST:</strong> {{objective.ecg.stSegment}}</p>
<p><strong>Зубец T:</strong> {{objective.ecg.tWave}}</p>
<p><strong>Другие находки:</strong> {{objective.ecg.findings}}</p>

<h4>Инструментальные исследования</h4>
<p><strong>Эхокардиография:</strong> {{objective.imagingStudies.echocardiography}}</p>
<p><strong>Нагрузочные пробы:</strong> {{objective.imagingStudies.stressTest}}</p>
<p><strong>Холтеровское мониторирование:</strong> {{objective.imagingStudies.holter}}</p>
<p><strong>Коронарография:</strong> {{objective.imagingStudies.coronaryAngiography}}</p>
<p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p>

<h4>Результаты лабораторных исследований</h4>
<p><strong>Тропонин:</strong> {{objective.laboratoryResults.troponin}}</p>
<p><strong>BNP/NT-proBNP:</strong> {{objective.laboratoryResults.bnp}}</p>
<p><strong>Липидный профиль:</strong> {{objective.laboratoryResults.lipidProfile}}</p>
<p><strong>Другие анализы крови:</strong> {{objective.laboratoryResults.bloodTests}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Функциональный класс:</strong> {{assessment.functionalClass}}</p>
<p><strong>Стратификация риска:</strong> {{assessment.riskStratification}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План кардиологического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Интервенционные процедуры:</strong> {{plan.interventionalProcedures}}</p>
<p><strong>Реабилитационные мероприятия:</strong> {{plan.rehabilitation}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "CARDIO_INITIAL",
            Title = "Первичный осмотр кардиолога",
            Description = "Первичный осмотр кардиолога с оценкой сердечно-сосудистой системы, ЭКГ. Соответствует федеральным стандартам РФ в области здравоохранения.",
            Specialty = AssessmentSpecialty.Cardiologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 110
        };
    }

    private DocTemplate CreateCardiologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        chestPainChanges = new { type = "string", title = "Динамика боли в груди", defaultProperty = "" },
                        dyspneaChanges = new { type = "string", title = "Динамика одышки", defaultProperty = "" },
                        palpitationsChanges = new { type = "string", title = "Динамика сердцебиения", defaultProperty = "" },
                        edemaChanges = new { type = "string", title = "Динамика отеков", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "ЧСС (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                pulseRhythm = new { type = "string", title = "Ритм пульса", enumValues = new[] { "регулярный", "нерегулярный", "мерцательная аритмия", "экстрасистолия" }, defaultProperty = "регулярный" },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса (сравнение с предыдущим осмотром)", defaultProperty = "" },
                        cardiovascularExaminationCurrent = new
                        {
                            type = "object",
                            title = "Осмотр ССС (текущее состояние)",
                            properties = new
                            {
                                heartSounds = new { type = "string", title = "Тоны сердца (динамика)", defaultProperty = "" },
                                murmurs = new { type = "string", title = "Шумы сердца (динамика)", defaultProperty = "" },
                                peripheralPulses = new { type = "string", title = "Периферический пульс (динамика)", defaultProperty = "" },
                                edema = new { type = "string", title = "Отеки (динамика)", defaultProperty = "" }
                            }
                        },
                        ecgCurrent = new
                        {
                            type = "object",
                            title = "ЭКГ (текущая, если проводилась)",
                            properties = new
                            {
                                rhythm = new { type = "string", title = "Ритм", enumValues = new[] { "синусовый", "мерцательная аритмия", "трепетание предсердий", "экстрасистолия", "другое" }, defaultProperty = "синусовый" },
                                heartRate = new { type = "integer", title = "ЧСС по ЭКГ (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                stSegment = new { type = "string", title = "Сегмент ST (динамика)", defaultProperty = "" },
                                findings = new { type = "string", title = "Другие находки (динамика)", defaultProperty = "" }
                            }
                        },
                        additionalStudies = new { type = "string", title = "Результаты дополнительных исследований (если проводились)", defaultProperty = "" }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        functionalImprovement = new { type = "string", title = "Функциональное улучшение (по функциональному классу, переносимости нагрузки)", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" },
                        currentSeverity = new { type = "string", title = "Текущая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения (изменения в терапии)", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии (изменение дозировок, добавление/отмена препаратов)", defaultProperty = "" },
                        interventionalProcedures = new { type = "string", title = "Интервенционные процедуры (если показаны)", defaultProperty = "" },
                        rehabilitationAdjustment = new { type = "string", title = "Коррекция реабилитационных мероприятий", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Коррекция рекомендаций по образу жизни", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки следующего осмотра)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР КАРДИОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Динамика боли в груди:</strong> {{subjective.chestPainChanges}}</p>
<p><strong>Динамика одышки:</strong> {{subjective.dyspneaChanges}}</p>
<p><strong>Динамика сердцебиения:</strong> {{subjective.palpitationsChanges}}</p>
<p><strong>Динамика отеков:</strong> {{subjective.edemaChanges}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>ЧСС:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Ритм пульса:</strong> {{objective.vitalSigns.pulseRhythm}}</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>

<h4>Осмотр ССС (текущее состояние)</h4>
<p><strong>Тоны сердца:</strong> {{objective.cardiovascularExaminationCurrent.heartSounds}}</p>
<p><strong>Шумы сердца:</strong> {{objective.cardiovascularExaminationCurrent.murmurs}}</p>
<p><strong>Периферический пульс:</strong> {{objective.cardiovascularExaminationCurrent.peripheralPulses}}</p>
<p><strong>Отеки:</strong> {{objective.cardiovascularExaminationCurrent.edema}}</p>

<h4>ЭКГ (текущая)</h4>
<p><strong>Ритм:</strong> {{objective.ecgCurrent.rhythm}}</p>
<p><strong>ЧСС по ЭКГ:</strong> {{objective.ecgCurrent.heartRate}} уд/мин</p>
<p><strong>Сегмент ST:</strong> {{objective.ecgCurrent.stSegment}}</p>
<p><strong>Другие находки:</strong> {{objective.ecgCurrent.findings}}</p>

<p><strong>Результаты дополнительных исследований:</strong> {{objective.additionalStudies}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Функциональное улучшение:</strong> {{assessment.functionalImprovement}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Текущая степень тяжести:</strong> {{assessment.currentSeverity}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Интервенционные процедуры:</strong> {{plan.interventionalProcedures}}</p>
<p><strong>Коррекция реабилитационных мероприятий:</strong> {{plan.rehabilitationAdjustment}}</p>
<p><strong>Коррекция рекомендаций по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "CARDIO_FOLLOWUP",
            Title = "Повторный осмотр кардиолога",
            Description = "Повторный осмотр кардиолога.",
            Specialty = AssessmentSpecialty.Cardiologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 111
        };
    }

    private DocTemplate CreateCardiologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы пациента", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "ЧСС (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                pulseRhythm = new { type = "string", title = "Ритм пульса", enumValues = new[] { "регулярный", "нерегулярный", "мерцательная аритмия", "экстрасистолия" }, defaultProperty = "регулярный" },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 },
                                spO2 = new { type = "integer", title = "SpO2 (%)", minimum = 70, maximum = 100, defaultProperty = 98 }
                            }
                        },
                        finalCardiovascularStatus = new { type = "string", title = "Итоговый статус сердечно-сосудистой системы (краткое описание)", defaultProperty = "" },
                        functionalOutcome = new
                        {
                            type = "object",
                            title = "Функциональный исход",
                            properties = new
                            {
                                functionalClass = new { type = "string", title = "Функциональный класс при выписке (NYHA для СН, CCS для ИБС)", defaultProperty = "" },
                                exerciseTolerance = new { type = "string", title = "Переносимость физической нагрузки (динамика)", defaultProperty = "" },
                                functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" },
                        riskStratification = new { type = "string", title = "Итоговая стратификация риска", defaultProperty = "" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        rehabilitationRecommendations = new { type = "string", title = "Рекомендации по реабилитации (кардиореабилитация, ЛФК, физиотерапия)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (диета, физическая активность, отказ от курения)", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР КАРДИОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>ЧСС:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Ритм пульса:</strong> {{objective.vitalSigns.pulseRhythm}}</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>
<p><strong>SpO2:</strong> {{objective.vitalSigns.spO2}}%</p>

<h4>Итоговый статус сердечно-сосудистой системы</h4>
<p>{{objective.finalCardiovascularStatus}}</p>

<h4>Функциональный исход</h4>
<p><strong>Функциональный класс при выписке:</strong> {{objective.functionalOutcome.functionalClass}}</p>
<p><strong>Переносимость физической нагрузки:</strong> {{objective.functionalOutcome.exerciseTolerance}}</p>
<p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Итоговая стратификация риска:</strong> {{assessment.riskStratification}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по реабилитации:</strong> {{plan.rehabilitationRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "CARDIO_DISCHARGE",
            Title = "Заключительный осмотр кардиолога",
            Description = "Заключительный осмотр кардиолога.",
            Specialty = AssessmentSpecialty.Cardiologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 112
        };
    }

    // Продолжение для остальных специалистов - добавлю компактные версии для экономии места
    // Эндокринолог, Ревматолог, Офтальмолог, ЛОР, Уролог, Гинеколог, Психиатр, Диетолог, Соцработник

    private DocTemplate CreateEndocrinologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (изменение веса, жажда, полиурия, утомляемость, изменения настроения, нарушения менструального цикла и др.)", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания (когда началось, как развивалось)", defaultProperty = "" },
                        weightChanges = new { type = "string", title = "Изменения веса (динамика, скорость изменения)", defaultProperty = "" },
                        appetite = new { type = "string", title = "Аппетит (повышен, снижен, нормальный)", enumValues = new[] { "нормальный", "повышен", "снижен", "отсутствует" }, defaultProperty = "нормальный" },
                        thirst = new { type = "string", title = "Жажда (интенсивность, постоянная/периодическая)", defaultProperty = "" },
                        polyuria = new { type = "string", title = "Полиурия (частота мочеиспусканий, объем мочи)", defaultProperty = "" },
                        fatigue = new { type = "string", title = "Утомляемость, слабость", defaultProperty = "" },
                        moodChanges = new { type = "string", title = "Изменения настроения (раздражительность, депрессия, тревога)", defaultProperty = "" },
                        menstrualCycle = new { type = "string", title = "Менструальный цикл (для женщин: регулярность, длительность, обильность)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные эндокринные заболевания, операции, диабет, заболевания щитовидной железы)", defaultProperty = "" },
                        familyHistory = new { type = "string", title = "Семейный анамнез (эндокринные заболевания у родственников, диабет, заболевания щитовидной железы)", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые препараты (гормоны, сахароснижающие, тиреостатики и др.)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" },
                        socialHistory = new { type = "string", title = "Социальный анамнез (образ жизни, физическая активность, питание, вредные привычки)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (обязательно)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 },
                                respiratoryRate = new { type = "integer", title = "Частота дыхания (в мин)", minimum = 10, maximum = 50, defaultProperty = 18 }
                            }
                        },
                        anthropometry = new
                        {
                            type = "object",
                            title = "Антропометрия",
                            properties = new
                            {
                                weight = new { type = "number", title = "Вес (кг)", minimum = 10, maximum = 300, defaultProperty = 70 },
                                height = new { type = "number", title = "Рост (см)", minimum = 50, maximum = 250, defaultProperty = 170 },
                                bmi = new { type = "number", title = "ИМТ (кг/м²)", minimum = 10, maximum = 60, defaultProperty = 24 },
                                waistCircumference = new { type = "number", title = "Окружность талии (см)", minimum = 40, maximum = 200, defaultProperty = 0 },
                                hipCircumference = new { type = "number", title = "Окружность бедер (см)", minimum = 50, maximum = 200, defaultProperty = 0 },
                                waistToHipRatio = new { type = "number", title = "Соотношение талия/бедра", minimum = 0.5, maximum = 2.0, defaultProperty = 0 }
                            }
                        },
                        generalExamination = new
                        {
                            type = "object",
                            title = "Общий осмотр",
                            properties = new
                            {
                                generalCondition = new { type = "string", title = "Общее состояние", enumValues = new[] { "удовлетворительное", "средней тяжести", "тяжелое" }, defaultProperty = "удовлетворительное" },
                                skin = new { type = "string", title = "Кожные покровы (сухость, влажность, цвет, стрии, пигментация)", defaultProperty = "" },
                                hair = new { type = "string", title = "Волосы (выпадение, ломкость, сухость)", defaultProperty = "" },
                                nails = new { type = "string", title = "Ногти (изменения)", defaultProperty = "" },
                                distribution = new { type = "string", title = "Распределение подкожно-жировой клетчатки (тип ожирения)", defaultProperty = "" }
                            }
                        },
                        thyroidExamination = new
                        {
                            type = "object",
                            title = "Осмотр щитовидной железы",
                            properties = new
                            {
                                size = new { type = "string", title = "Размер", enumValues = new[] { "не увеличена", "I степень", "II степень", "III степень", "IV степень", "V степень" }, defaultProperty = "не увеличена" },
                                consistency = new { type = "string", title = "Консистенция", enumValues = new[] { "мягкая", "плотная", "каменистая" }, defaultProperty = "мягкая" },
                                surface = new { type = "string", title = "Поверхность", enumValues = new[] { "гладкая", "бугристая", "узлы" }, defaultProperty = "гладкая" },
                                mobility = new { type = "string", title = "Подвижность", enumValues = new[] { "подвижна", "ограничена", "неподвижна" }, defaultProperty = "подвижна" },
                                tenderness = new { type = "string", title = "Болезненность", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" },
                                pulsation = new { type = "string", title = "Пульсация", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" }
                            }
                        },
                        laboratoryResults = new
                        {
                            type = "object",
                            title = "Результаты лабораторных исследований",
                            properties = new
                            {
                                glucose = new { type = "number", title = "Глюкоза крови (ммоль/л)", minimum = 2.0, maximum = 30.0, defaultProperty = 5.5 },
                                hba1c = new { type = "number", title = "HbA1c (%)", minimum = 3.0, maximum = 20.0, defaultProperty = 0 },
                                thyroidFunction = new { type = "string", title = "Функция щитовидной железы (ТТГ, Т4 свободный, Т3 свободный)", defaultProperty = "" },
                                lipidProfile = new { type = "string", title = "Липидный профиль (холестерин, ЛПНП, ЛПВП, триглицериды)", defaultProperty = "" },
                                hormones = new { type = "string", title = "Другие гормоны (кортизол, АКТГ, пролактин, половые гормоны и др.)", defaultProperty = "" },
                                otherTests = new { type = "string", title = "Другие анализы (ОАК, биохимия, электролиты)", defaultProperty = "" }
                            }
                        },
                        imagingStudies = new
                        {
                            type = "object",
                            title = "Инструментальные исследования",
                            properties = new
                            {
                                thyroidUltrasound = new { type = "string", title = "УЗИ щитовидной железы (результаты)", defaultProperty = "" },
                                thyroidScintigraphy = new { type = "string", title = "Сцинтиграфия щитовидной железы (если проводилась)", defaultProperty = "" },
                                otherStudies = new { type = "string", title = "Другие исследования (КТ, МРТ гипофиза, надпочечников и др.)", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной эндокринный диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" },
                        compensation = new { type = "string", title = "Степень компенсации (для диабета, тиреотоксикоза и др.)", enumValues = new[] { "компенсированное", "субкомпенсированное", "декомпенсированное" }, defaultProperty = "субкомпенсированное" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План эндокринологического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (гормоны, сахароснижающие, тиреостатики, заместительная терапия и др.)", defaultProperty = "" },
                        diet = new { type = "string", title = "Диетотерапия (режим питания, ограничения, рекомендации)", defaultProperty = "" },
                        physicalActivity = new { type = "string", title = "Физическая активность (рекомендации)", defaultProperty = "" },
                        monitoring = new { type = "string", title = "Мониторинг (самоконтроль глюкозы, контроль веса, регулярные осмотры)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ЭНДОКРИНОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>
<p><strong>Изменения веса:</strong> {{subjective.weightChanges}}</p>
<p><strong>Аппетит:</strong> {{subjective.appetite}}</p>
<p><strong>Жажда:</strong> {{subjective.thirst}}</p>
<p><strong>Полиурия:</strong> {{subjective.polyuria}}</p>
<p><strong>Утомляемость, слабость:</strong> {{subjective.fatigue}}</p>
<p><strong>Изменения настроения:</strong> {{subjective.moodChanges}}</p>
<p><strong>Менструальный цикл:</strong> {{subjective.menstrualCycle}}</p>
<p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p>
<p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>
<p><strong>Социальный анамнез:</strong> {{subjective.socialHistory}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>
<p><strong>Частота дыхания:</strong> {{objective.vitalSigns.respiratoryRate}} в мин</p>

<h4>Антропометрия</h4>
<p><strong>Вес:</strong> {{objective.anthropometry.weight}} кг</p>
<p><strong>Рост:</strong> {{objective.anthropometry.height}} см</p>
<p><strong>ИМТ:</strong> {{objective.anthropometry.bmi}} кг/м²</p>
<p><strong>Окружность талии:</strong> {{objective.anthropometry.waistCircumference}} см</p>
<p><strong>Окружность бедер:</strong> {{objective.anthropometry.hipCircumference}} см</p>
<p><strong>Соотношение талия/бедра:</strong> {{objective.anthropometry.waistToHipRatio}}</p>

<h4>Общий осмотр</h4>
<p><strong>Общее состояние:</strong> {{objective.generalExamination.generalCondition}}</p>
<p><strong>Кожные покровы:</strong> {{objective.generalExamination.skin}}</p>
<p><strong>Волосы:</strong> {{objective.generalExamination.hair}}</p>
<p><strong>Ногти:</strong> {{objective.generalExamination.nails}}</p>
<p><strong>Распределение подкожно-жировой клетчатки:</strong> {{objective.generalExamination.distribution}}</p>

<h4>Осмотр щитовидной железы</h4>
<p><strong>Размер:</strong> {{objective.thyroidExamination.size}}</p>
<p><strong>Консистенция:</strong> {{objective.thyroidExamination.consistency}}</p>
<p><strong>Поверхность:</strong> {{objective.thyroidExamination.surface}}</p>
<p><strong>Подвижность:</strong> {{objective.thyroidExamination.mobility}}</p>
<p><strong>Болезненность:</strong> {{objective.thyroidExamination.tenderness}}</p>
<p><strong>Пульсация:</strong> {{objective.thyroidExamination.pulsation}}</p>

<h4>Результаты лабораторных исследований</h4>
<p><strong>Глюкоза крови:</strong> {{objective.laboratoryResults.glucose}} ммоль/л</p>
<p><strong>HbA1c:</strong> {{objective.laboratoryResults.hba1c}}%</p>
<p><strong>Функция щитовидной железы:</strong> {{objective.laboratoryResults.thyroidFunction}}</p>
<p><strong>Липидный профиль:</strong> {{objective.laboratoryResults.lipidProfile}}</p>
<p><strong>Другие гормоны:</strong> {{objective.laboratoryResults.hormones}}</p>
<p><strong>Другие анализы:</strong> {{objective.laboratoryResults.otherTests}}</p>

<h4>Инструментальные исследования</h4>
<p><strong>УЗИ щитовидной железы:</strong> {{objective.imagingStudies.thyroidUltrasound}}</p>
<p><strong>Сцинтиграфия щитовидной железы:</strong> {{objective.imagingStudies.thyroidScintigraphy}}</p>
<p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной эндокринный диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Степень компенсации:</strong> {{assessment.compensation}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План эндокринологического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Диетотерапия:</strong> {{plan.diet}}</p>
<p><strong>Физическая активность:</strong> {{plan.physicalActivity}}</p>
<p><strong>Мониторинг:</strong> {{plan.monitoring}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "ENDO_INITIAL",
            Title = "Первичный осмотр эндокринолога",
            Description = "Первичный осмотр эндокринолога. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Endocrinologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 120
        };
    }

    private DocTemplate CreateEndocrinologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (динамика)",
                    properties = new
                    {
                        complaintsChanges = new { type = "string", title = "Динамика жалоб (изменение с предыдущего осмотра)", defaultProperty = "" },
                        currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" },
                        weightChanges = new { type = "string", title = "Динамика веса", defaultProperty = "" },
                        treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" },
                        medicationsCurrent = new { type = "string", title = "Текущие препараты (изменения в дозировке, режиме)", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (динамика)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        anthropometryCurrent = new
                        {
                            type = "object",
                            title = "Антропометрия (текущая)",
                            properties = new
                            {
                                weight = new { type = "number", title = "Вес (кг)", minimum = 10, maximum = 300, defaultProperty = 70 },
                                bmi = new { type = "number", title = "ИМТ (кг/м²)", minimum = 10, maximum = 60, defaultProperty = 24 },
                                waistCircumference = new { type = "number", title = "Окружность талии (см)", minimum = 40, maximum = 200, defaultProperty = 0 }
                            }
                        },
                        clinicalStatusChanges = new { type = "string", title = "Динамика клинического статуса", defaultProperty = "" },
                        thyroidExaminationCurrent = new { type = "string", title = "Осмотр щитовидной железы (текущее состояние, динамика)", defaultProperty = "" },
                        laboratoryResultsCurrent = new
                        {
                            type = "object",
                            title = "Лабораторные исследования (текущие)",
                            properties = new
                            {
                                glucose = new { type = "number", title = "Глюкоза крови (ммоль/л)", minimum = 2.0, maximum = 30.0, defaultProperty = 5.5 },
                                hba1c = new { type = "number", title = "HbA1c (%)", minimum = 3.0, maximum = 20.0, defaultProperty = 0 },
                                thyroidFunction = new { type = "string", title = "Функция щитовидной железы (динамика)", defaultProperty = "" },
                                otherTests = new { type = "string", title = "Другие анализы (динамика)", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (динамика)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (динамика)",
                    properties = new
                    {
                        treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" },
                        clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" },
                        compensationStatus = new { type = "string", title = "Степень компенсации (динамика)", enumValues = new[] { "компенсированное", "субкомпенсированное", "декомпенсированное" }, defaultProperty = "субкомпенсированное" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10) - подтверждение/коррекция", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (коррекция)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (коррекция)",
                    properties = new
                    {
                        treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" },
                        medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии", defaultProperty = "" },
                        dietAdjustment = new { type = "string", title = "Коррекция диетотерапии", defaultProperty = "" },
                        monitoringAdjustment = new { type = "string", title = "Коррекция мониторинга", defaultProperty = "" },
                        followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ЭНДОКРИНОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p>
<p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p>
<p><strong>Динамика веса:</strong> {{subjective.weightChanges}}</p>
<p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p>
<p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Антропометрия (текущая)</h4>
<p><strong>Вес:</strong> {{objective.anthropometryCurrent.weight}} кг</p>
<p><strong>ИМТ:</strong> {{objective.anthropometryCurrent.bmi}} кг/м²</p>
<p><strong>Окружность талии:</strong> {{objective.anthropometryCurrent.waistCircumference}} см</p>

<h4>Динамика клинического статуса</h4>
<p>{{objective.clinicalStatusChanges}}</p>
<p><strong>Осмотр щитовидной железы:</strong> {{objective.thyroidExaminationCurrent}}</p>

<h4>Лабораторные исследования (текущие)</h4>
<p><strong>Глюкоза крови:</strong> {{objective.laboratoryResultsCurrent.glucose}} ммоль/л</p>
<p><strong>HbA1c:</strong> {{objective.laboratoryResultsCurrent.hba1c}}%</p>
<p><strong>Функция щитовидной железы:</strong> {{objective.laboratoryResultsCurrent.thyroidFunction}}</p>
<p><strong>Другие анализы:</strong> {{objective.laboratoryResultsCurrent.otherTests}}</p>

<h3>A - ОЦЕНКА (динамика)</h3>
<p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p>
<p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p>
<p><strong>Степень компенсации:</strong> {{assessment.compensationStatus}}</p>
<p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3>
<p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p>
<p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p>
<p><strong>Коррекция диетотерапии:</strong> {{plan.dietAdjustment}}</p>
<p><strong>Коррекция мониторинга:</strong> {{plan.monitoringAdjustment}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "ENDO_FOLLOWUP",
            Title = "Повторный осмотр эндокринолога",
            Description = "Повторный осмотр эндокринолога.",
            Specialty = AssessmentSpecialty.Endocrinologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 121
        };
    }

    private DocTemplate CreateEndocrinologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные (итоговые)",
                    properties = new
                    {
                        finalComplaints = new { type = "string", title = "Итоговые жалобы пациента", defaultProperty = "" },
                        treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" },
                        patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные (итоговые)",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели (при выписке)",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        anthropometryFinal = new
                        {
                            type = "object",
                            title = "Антропометрия (при выписке)",
                            properties = new
                            {
                                weight = new { type = "number", title = "Вес (кг)", minimum = 10, maximum = 300, defaultProperty = 70 },
                                bmi = new { type = "number", title = "ИМТ (кг/м²)", minimum = 10, maximum = 60, defaultProperty = 24 }
                            }
                        },
                        finalEndocrineStatus = new { type = "string", title = "Итоговый статус эндокринной системы", defaultProperty = "" },
                        functionalOutcome = new
                        {
                            type = "object",
                            title = "Функциональный исход",
                            properties = new
                            {
                                compensationStatus = new { type = "string", title = "Степень компенсации при выписке", enumValues = new[] { "компенсированное", "субкомпенсированное", "декомпенсированное" }, defaultProperty = "субкомпенсированное" },
                                functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (итоговая)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (итоговая)",
                    properties = new
                    {
                        finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" },
                        achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" },
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" },
                        finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" },
                        prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ (при выписке)
                plan = new
                {
                    type = "object",
                    title = "P - План лечения (при выписке)",
                    properties = new
                    {
                        dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" },
                        dietRecommendations = new { type = "string", title = "Рекомендации по диете", defaultProperty = "" },
                        monitoringRecommendations = new { type = "string", title = "Рекомендации по мониторингу (самоконтроль глюкозы, контроль веса)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (физическая активность, отказ от вредных привычек)", defaultProperty = "" },
                        followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" },
                        emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ЭНДОКРИНОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p>
<p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p>
<p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3>
<h4>Витальные показатели (при выписке)</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Антропометрия (при выписке)</h4>
<p><strong>Вес:</strong> {{objective.anthropometryFinal.weight}} кг</p>
<p><strong>ИМТ:</strong> {{objective.anthropometryFinal.bmi}} кг/м²</p>

<h4>Итоговый статус эндокринной системы</h4>
<p>{{objective.finalEndocrineStatus}}</p>

<h4>Функциональный исход</h4>
<p><strong>Степень компенсации при выписке:</strong> {{objective.functionalOutcome.compensationStatus}}</p>
<p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p>

<h3>A - ОЦЕНКА (итоговая)</h3>
<p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p>
<p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p>
<p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p>
<p><strong>Прогноз:</strong> {{assessment.prognosis}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3>
<p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p>
<p><strong>Рекомендации по диете:</strong> {{plan.dietRecommendations}}</p>
<p><strong>Рекомендации по мониторингу:</strong> {{plan.monitoringRecommendations}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p>
<p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "ENDO_DISCHARGE",
            Title = "Заключительный осмотр эндокринолога",
            Description = "Заключительный осмотр эндокринолога.",
            Specialty = AssessmentSpecialty.Endocrinologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 122
        };
    }

    // Остальные специалисты - компактные версии (ревматолог, офтальмолог, ЛОР, уролог, гинеколог, психиатр, диетолог, соцработник)
    // Используем общий паттерн для экономии места

    private DocTemplate CreateRheumatologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                // S - СУБЪЕКТИВНЫЕ ДАННЫЕ
                subjective = new
                {
                    type = "object",
                    title = "S - Субъективные данные",
                    properties = new
                    {
                        chiefComplaint = new { type = "string", title = "Основная жалоба (боль в суставах, скованность, припухлость, ограничение движений)", defaultProperty = "" },
                        historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания (когда началось, как развивалось)", defaultProperty = "" },
                        jointPain = new
                        {
                            type = "object",
                            title = "Боль в суставах",
                            properties = new
                            {
                                location = new { type = "string", title = "Локализация (какие суставы)", defaultProperty = "" },
                                character = new { type = "string", title = "Характер боли", enumValues = new[] { "ноющая", "острая", "жгучая", "пульсирующая" }, defaultProperty = "ноющая" },
                                painScale = new { type = "integer", title = "Интенсивность боли (0-10)", minimum = 0, maximum = 10, defaultProperty = 0 },
                                triggers = new { type = "string", title = "Провоцирующие факторы (нагрузка, погода, время суток)", defaultProperty = "" }
                            }
                        },
                        morningStiffness = new { type = "string", title = "Утренняя скованность", enumValues = new[] { "нет", "до 30 мин", "30-60 мин", "более 60 мин" }, defaultProperty = "нет" },
                        jointSwelling = new { type = "string", title = "Припухлость суставов (локализация, выраженность)", defaultProperty = "" },
                        functionalLimitations = new { type = "string", title = "Ограничение функции (самообслуживание, передвижение, работа)", defaultProperty = "" },
                        pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные ревматические заболевания, травмы, операции)", defaultProperty = "" },
                        familyHistory = new { type = "string", title = "Семейный анамнез (ревматические заболевания у родственников)", defaultProperty = "" },
                        medications = new { type = "string", title = "Принимаемые препараты (НПВП, ГКС, БПВП, биологические препараты)", defaultProperty = "" },
                        allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" }
                    }
                },
                // O - ОБЪЕКТИВНЫЕ ДАННЫЕ
                objective = new
                {
                    type = "object",
                    title = "O - Объективные данные",
                    properties = new
                    {
                        vitalSigns = new
                        {
                            type = "object",
                            title = "Витальные показатели",
                            properties = new
                            {
                                bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 },
                                bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 },
                                heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 },
                                temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 }
                            }
                        },
                        jointsExamination = new
                        {
                            type = "object",
                            title = "Осмотр суставов",
                            properties = new
                            {
                                affectedJoints = new { type = "string", title = "Пораженные суставы (локализация)", defaultProperty = "" },
                                swelling = new { type = "string", title = "Припухлость", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" },
                                tenderness = new { type = "string", title = "Болезненность при пальпации", enumValues = new[] { "нет", "есть" }, defaultProperty = "нет" },
                                rangeOfMotion = new { type = "string", title = "Объем движений (ограничен, нормальный)", defaultProperty = "" },
                                deformities = new { type = "string", title = "Деформации суставов", defaultProperty = "" }
                            }
                        },
                        skinExamination = new { type = "string", title = "Осмотр кожи (ревматоидные узелки, сыпь, изменения)", defaultProperty = "" },
                        laboratoryResults = new
                        {
                            type = "object",
                            title = "Результаты лабораторных исследований",
                            properties = new
                            {
                                esr = new { type = "number", title = "СОЭ (мм/ч)", minimum = 0, maximum = 200, defaultProperty = 0 },
                                crp = new { type = "number", title = "СРБ (мг/л)", minimum = 0, maximum = 500, defaultProperty = 0 },
                                rf = new { type = "string", title = "Ревматоидный фактор", defaultProperty = "" },
                                accp = new { type = "string", title = "АЦЦП (антитела к циклическому цитруллинированному пептиду)", defaultProperty = "" },
                                ana = new { type = "string", title = "АНА (антинуклеарные антитела)", defaultProperty = "" },
                                otherTests = new { type = "string", title = "Другие анализы (ОАК, биохимия, мочевая кислота)", defaultProperty = "" }
                            }
                        },
                        imagingStudies = new
                        {
                            type = "object",
                            title = "Инструментальные исследования",
                            properties = new
                            {
                                xray = new { type = "string", title = "Рентгенография суставов (результаты)", defaultProperty = "" },
                                ultrasound = new { type = "string", title = "УЗИ суставов (результаты)", defaultProperty = "" },
                                mri = new { type = "string", title = "МРТ суставов (если проводилось)", defaultProperty = "" },
                                otherStudies = new { type = "string", title = "Другие исследования", defaultProperty = "" }
                            }
                        }
                    }
                },
                // A - ОЦЕНКА (ДИАГНОЗ)
                assessment = new
                {
                    type = "object",
                    title = "A - Оценка (Диагноз)",
                    properties = new
                    {
                        primaryDiagnosisICD10 = new { type = "string", title = "Основной ревматологический диагноз (МКБ-10)", defaultProperty = "" },
                        primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" },
                        severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" },
                        activity = new { type = "string", title = "Активность заболевания", enumValues = new[] { "низкая", "умеренная", "высокая", "очень высокая" }, defaultProperty = "умеренная" },
                        functionalClass = new { type = "string", title = "Функциональный класс (I-IV)", defaultProperty = "" },
                        concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" }
                    }
                },
                // P - ПЛАН ЛЕЧЕНИЯ
                plan = new
                {
                    type = "object",
                    title = "P - План лечения",
                    properties = new
                    {
                        treatmentPlan = new { type = "string", title = "План ревматологического лечения", defaultProperty = "" },
                        medications = new { type = "string", title = "Медикаментозная терапия (НПВП, ГКС, БПВП, биологические препараты, дозировки)", defaultProperty = "" },
                        physicalTherapy = new { type = "string", title = "Физиотерапия и ЛФК (рекомендации)", defaultProperty = "" },
                        lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим, диета, физическая активность)", defaultProperty = "" },
                        followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к госпитализации)", defaultProperty = "" }
                    }
                }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР РЕВМАТОЛОГА</h2>
<p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p>

<h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p>
<p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p>

<h4>Боль в суставах</h4>
<p><strong>Локализация:</strong> {{subjective.jointPain.location}}</p>
<p><strong>Характер боли:</strong> {{subjective.jointPain.character}}</p>
<p><strong>Интенсивность боли:</strong> {{subjective.jointPain.painScale}}/10</p>
<p><strong>Провоцирующие факторы:</strong> {{subjective.jointPain.triggers}}</p>

<p><strong>Утренняя скованность:</strong> {{subjective.morningStiffness}}</p>
<p><strong>Припухлость суставов:</strong> {{subjective.jointSwelling}}</p>
<p><strong>Ограничение функции:</strong> {{subjective.functionalLimitations}}</p>
<p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p>
<p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p>
<p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p>
<p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p>

<h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3>
<h4>Витальные показатели</h4>
<p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p>
<p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p>
<p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p>

<h4>Осмотр суставов</h4>
<p><strong>Пораженные суставы:</strong> {{objective.jointsExamination.affectedJoints}}</p>
<p><strong>Припухлость:</strong> {{objective.jointsExamination.swelling}}</p>
<p><strong>Болезненность при пальпации:</strong> {{objective.jointsExamination.tenderness}}</p>
<p><strong>Объем движений:</strong> {{objective.jointsExamination.rangeOfMotion}}</p>
<p><strong>Деформации суставов:</strong> {{objective.jointsExamination.deformities}}</p>

<p><strong>Осмотр кожи:</strong> {{objective.skinExamination}}</p>

<h4>Результаты лабораторных исследований</h4>
<p><strong>СОЭ:</strong> {{objective.laboratoryResults.esr}} мм/ч</p>
<p><strong>СРБ:</strong> {{objective.laboratoryResults.crp}} мг/л</p>
<p><strong>Ревматоидный фактор:</strong> {{objective.laboratoryResults.rf}}</p>
<p><strong>АЦЦП:</strong> {{objective.laboratoryResults.accp}}</p>
<p><strong>АНА:</strong> {{objective.laboratoryResults.ana}}</p>
<p><strong>Другие анализы:</strong> {{objective.laboratoryResults.otherTests}}</p>

<h4>Инструментальные исследования</h4>
<p><strong>Рентгенография суставов:</strong> {{objective.imagingStudies.xray}}</p>
<p><strong>УЗИ суставов:</strong> {{objective.imagingStudies.ultrasound}}</p>
<p><strong>МРТ суставов:</strong> {{objective.imagingStudies.mri}}</p>
<p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p>

<h3>A - ОЦЕНКА (ДИАГНОЗ)</h3>
<p><strong>Основной ревматологический диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p>
<p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p>
<p><strong>Степень тяжести:</strong> {{assessment.severity}}</p>
<p><strong>Активность заболевания:</strong> {{assessment.activity}}</p>
<p><strong>Функциональный класс:</strong> {{assessment.functionalClass}}</p>
<p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p>

<h3>P - ПЛАН ЛЕЧЕНИЯ</h3>
<p><strong>План ревматологического лечения:</strong> {{plan.treatmentPlan}}</p>
<p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p>
<p><strong>Физиотерапия и ЛФК:</strong> {{plan.physicalTherapy}}</p>
<p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p>
<p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "RHEUM_INITIAL",
            Title = "Первичный осмотр ревматолога",
            Description = "Первичный осмотр ревматолога. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Rheumatologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 130
        };
    }

    private DocTemplate CreateRheumatologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { complaintsChanges = new { type = "string", title = "Динамика жалоб", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" }, painChanges = new { type = "string", title = "Динамика боли", defaultProperty = "" }, stiffnessChanges = new { type = "string", title = "Динамика скованности", defaultProperty = "" }, treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" }, medicationsCurrent = new { type = "string", title = "Текущие препараты", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, jointsExaminationCurrent = new { type = "string", title = "Осмотр суставов (текущее состояние, динамика)", defaultProperty = "" }, painScaleCurrent = new { type = "integer", title = "Уровень боли (0-10)", minimum = 0, maximum = 10, defaultProperty = 0 }, laboratoryResultsCurrent = new { type = "string", title = "Лабораторные исследования (динамика СОЭ, СРБ и др.)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, activityCurrent = new { type = "string", title = "Текущая активность заболевания", enumValues = new[] { "низкая", "умеренная", "высокая", "очень высокая" }, defaultProperty = "умеренная" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения (коррекция)", properties = new { treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" }, medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР РЕВМАТОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p><p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Динамика боли:</strong> {{subjective.painChanges}}</p><p><strong>Динамика скованности:</strong> {{subjective.stiffnessChanges}}</p><p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p><p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Осмотр суставов:</strong> {{objective.jointsExaminationCurrent}}</p><p><strong>Уровень боли:</strong> {{objective.painScaleCurrent}}/10</p><p><strong>Лабораторные исследования:</strong> {{objective.laboratoryResultsCurrent}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p><p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p><p><strong>Текущая активность заболевания:</strong> {{assessment.activityCurrent}}</p><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3><p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p><p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "RHEUM_FOLLOWUP",
            Title = "Повторный осмотр ревматолога",
            Description = "Повторный осмотр ревматолога.",
            Specialty = AssessmentSpecialty.Rheumatologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 131
        };
    }

    private DocTemplate CreateRheumatologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalComplaints = new { type = "string", title = "Итоговые жалобы", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели (при выписке)", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, finalJointsStatus = new { type = "string", title = "Итоговый статус суставов", defaultProperty = "" }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { functionalClass = new { type = "string", title = "Функциональный класс при выписке", defaultProperty = "" }, functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" } } } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План лечения (при выписке)", properties = new { dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке", defaultProperty = "" }, physicalTherapyRecommendations = new { type = "string", title = "Рекомендации по физиотерапии и ЛФК", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР РЕВМАТОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p><p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><h4>Витальные показатели (при выписке)</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Итоговый статус суставов:</strong> {{objective.finalJointsStatus}}</p><h4>Функциональный исход</h4><p><strong>Функциональный класс при выписке:</strong> {{objective.functionalOutcome.functionalClass}}</p><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p><p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3><p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p><p><strong>Рекомендации по физиотерапии и ЛФК:</strong> {{plan.physicalTherapyRecommendations}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "RHEUM_DISCHARGE",
            Title = "Заключительный осмотр ревматолога",
            Description = "Заключительный осмотр ревматолога.",
            Specialty = AssessmentSpecialty.Rheumatologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 132
        };
    }

    // Офтальмолог
    private DocTemplate CreateOphthalmologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные", properties = new { chiefComplaint = new { type = "string", title = "Основная жалоба (снижение зрения, боль, покраснение, слезотечение и др.)", defaultProperty = "" }, historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" }, visualSymptoms = new { type = "string", title = "Зрительные симптомы (туман, мушки, вспышки, искажения)", defaultProperty = "" }, pain = new { type = "string", title = "Боль (характер, локализация)", defaultProperty = "" }, pastMedicalHistory = new { type = "string", title = "История болезни (заболевания глаз, операции, травмы)", defaultProperty = "" }, medications = new { type = "string", title = "Принимаемые препараты", defaultProperty = "" }, allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 } } }, visualAcuity = new { type = "object", title = "Острота зрения", properties = new { rightEye = new { type = "string", title = "OD (острота зрения с коррекцией/без коррекции)", defaultProperty = "" }, leftEye = new { type = "string", title = "OS (острота зрения с коррекцией/без коррекции)", defaultProperty = "" } } }, intraocularPressure = new { type = "object", title = "Внутриглазное давление", properties = new { rightEye = new { type = "number", title = "ВГД OD (мм рт.ст.)", minimum = 5, maximum = 60, defaultProperty = 16 }, leftEye = new { type = "number", title = "ВГД OS (мм рт.ст.)", minimum = 5, maximum = 60, defaultProperty = 16 } } }, anteriorSegment = new { type = "string", title = "Осмотр переднего отрезка (роговица, радужка, хрусталик)", defaultProperty = "" }, fundusExamination = new { type = "string", title = "Осмотр глазного дна (сетчатка, диск зрительного нерва, сосуды)", defaultProperty = "" }, additionalExaminations = new { type = "string", title = "Дополнительные исследования (периметрия, биомикроскопия, офтальмоскопия)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (Диагноз)", properties = new { primaryDiagnosisICD10 = new { type = "string", title = "Основной офтальмологический диагноз (МКБ-10)", defaultProperty = "" }, primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" }, severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения", properties = new { treatmentPlan = new { type = "string", title = "План офтальмологического лечения", defaultProperty = "" }, medications = new { type = "string", title = "Медикаментозная терапия (глазные капли, мази, системные препараты)", defaultProperty = "" }, surgicalInterventions = new { type = "string", title = "Хирургические вмешательства (если показаны)", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим зрительных нагрузок, защита глаз)", defaultProperty = "" }, followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ОФТАЛЬМОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3><p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p><p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p><p><strong>Зрительные симптомы:</strong> {{subjective.visualSymptoms}}</p><p><strong>Боль:</strong> {{subjective.pain}}</p><p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p><p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p><p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><h4>Острота зрения</h4><p><strong>OD:</strong> {{objective.visualAcuity.rightEye}}</p><p><strong>OS:</strong> {{objective.visualAcuity.leftEye}}</p><h4>Внутриглазное давление</h4><p><strong>ВГД OD:</strong> {{objective.intraocularPressure.rightEye}} мм рт.ст.</p><p><strong>ВГД OS:</strong> {{objective.intraocularPressure.leftEye}} мм рт.ст.</p><p><strong>Осмотр переднего отрезка:</strong> {{objective.anteriorSegment}}</p><p><strong>Осмотр глазного дна:</strong> {{objective.fundusExamination}}</p><p><strong>Дополнительные исследования:</strong> {{objective.additionalExaminations}}</p><h3>A - ОЦЕНКА (ДИАГНОЗ)</h3><p><strong>Основной офтальмологический диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p><p><strong>Степень тяжести:</strong> {{assessment.severity}}</p><p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ</h3><p><strong>План офтальмологического лечения:</strong> {{plan.treatmentPlan}}</p><p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p><p><strong>Хирургические вмешательства:</strong> {{plan.surgicalInterventions}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "OPHTHAL_INITIAL",
            Title = "Первичный осмотр офтальмолога",
            Description = "Первичный осмотр офтальмолога. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Ophthalmologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 140
        };
    }

    private DocTemplate CreateOphthalmologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { complaintsChanges = new { type = "string", title = "Динамика жалоб", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" }, visualSymptomsChanges = new { type = "string", title = "Динамика зрительных симптомов", defaultProperty = "" }, treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" }, medicationsCurrent = new { type = "string", title = "Текущие препараты", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 } } }, visualAcuityCurrent = new { type = "object", title = "Острота зрения (текущая)", properties = new { rightEye = new { type = "string", title = "OD", defaultProperty = "" }, leftEye = new { type = "string", title = "OS", defaultProperty = "" } } }, intraocularPressureCurrent = new { type = "object", title = "ВГД (текущее)", properties = new { rightEye = new { type = "number", title = "ВГД OD (мм рт.ст.)", minimum = 5, maximum = 60, defaultProperty = 16 }, leftEye = new { type = "number", title = "ВГД OS (мм рт.ст.)", minimum = 5, maximum = 60, defaultProperty = 16 } } }, examinationCurrent = new { type = "string", title = "Осмотр (передний отрезок, глазное дно) - динамика", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения (коррекция)", properties = new { treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" }, medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ОФТАЛЬМОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p><p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Динамика зрительных симптомов:</strong> {{subjective.visualSymptomsChanges}}</p><p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p><p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><h4>Острота зрения (текущая)</h4><p><strong>OD:</strong> {{objective.visualAcuityCurrent.rightEye}}</p><p><strong>OS:</strong> {{objective.visualAcuityCurrent.leftEye}}</p><h4>ВГД (текущее)</h4><p><strong>ВГД OD:</strong> {{objective.intraocularPressureCurrent.rightEye}} мм рт.ст.</p><p><strong>ВГД OS:</strong> {{objective.intraocularPressureCurrent.leftEye}} мм рт.ст.</p><p><strong>Осмотр (динамика):</strong> {{objective.examinationCurrent}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p><p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3><p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p><p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "OPHTHAL_FOLLOWUP",
            Title = "Повторный осмотр офтальмолога",
            Description = "Повторный осмотр офтальмолога.",
            Specialty = AssessmentSpecialty.Ophthalmologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 141
        };
    }

    private DocTemplate CreateOphthalmologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalComplaints = new { type = "string", title = "Итоговые жалобы", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели (при выписке)", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 } } }, visualAcuityFinal = new { type = "object", title = "Острота зрения (при выписке)", properties = new { rightEye = new { type = "string", title = "OD", defaultProperty = "" }, leftEye = new { type = "string", title = "OS", defaultProperty = "" } } }, intraocularPressureFinal = new { type = "object", title = "ВГД (при выписке)", properties = new { rightEye = new { type = "number", title = "ВГД OD (мм рт.ст.)", minimum = 5, maximum = 60, defaultProperty = 16 }, leftEye = new { type = "number", title = "ВГД OS (мм рт.ст.)", minimum = 5, maximum = 60, defaultProperty = 16 } } }, finalOphthalmicStatus = new { type = "string", title = "Итоговый статус органа зрения", defaultProperty = "" }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { visualOutcome = new { type = "string", title = "Исход по зрению", enumValues = new[] { "улучшение", "стабилизация", "без изменений", "ухудшение" }, defaultProperty = "стабилизация" }, functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" } } } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План лечения (при выписке)", properties = new { dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим зрительных нагрузок, защита глаз)", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ОФТАЛЬМОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p><p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><h4>Витальные показатели (при выписке)</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><h4>Острота зрения (при выписке)</h4><p><strong>OD:</strong> {{objective.visualAcuityFinal.rightEye}}</p><p><strong>OS:</strong> {{objective.visualAcuityFinal.leftEye}}</p><h4>ВГД (при выписке)</h4><p><strong>ВГД OD:</strong> {{objective.intraocularPressureFinal.rightEye}} мм рт.ст.</p><p><strong>ВГД OS:</strong> {{objective.intraocularPressureFinal.leftEye}} мм рт.ст.</p><p><strong>Итоговый статус органа зрения:</strong> {{objective.finalOphthalmicStatus}}</p><h4>Функциональный исход</h4><p><strong>Исход по зрению:</strong> {{objective.functionalOutcome.visualOutcome}}</p><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p><p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3><p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "OPHTHAL_DISCHARGE",
            Title = "Заключительный осмотр офтальмолога",
            Description = "Заключительный осмотр офтальмолога.",
            Specialty = AssessmentSpecialty.Ophthalmologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 142
        };
    }

    // Оториноларинголог
    private DocTemplate CreateOtolaryngologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные", properties = new { chiefComplaint = new { type = "string", title = "Основная жалоба (боль в горле, насморк, заложенность носа, снижение слуха, головокружение и др.)", defaultProperty = "" }, historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" }, nasalSymptoms = new { type = "string", title = "Симптомы со стороны носа (насморк, заложенность, чихание)", defaultProperty = "" }, throatSymptoms = new { type = "string", title = "Симптомы со стороны глотки (боль, першение, кашель)", defaultProperty = "" }, earSymptoms = new { type = "string", title = "Симптомы со стороны ушей (боль, шум, снижение слуха, выделения)", defaultProperty = "" }, pastMedicalHistory = new { type = "string", title = "История болезни (заболевания ЛОР-органов, операции, травмы)", defaultProperty = "" }, medications = new { type = "string", title = "Принимаемые препараты", defaultProperty = "" }, allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, noseExamination = new { type = "string", title = "Осмотр носа (наружный осмотр, риноскопия, состояние слизистой, отделяемое)", defaultProperty = "" }, throatExamination = new { type = "string", title = "Осмотр глотки (фарингоскопия, состояние слизистой, миндалины)", defaultProperty = "" }, earsExamination = new { type = "string", title = "Осмотр ушей (отоскопия, состояние барабанной перепонки, слухового прохода)", defaultProperty = "" }, hearingTest = new { type = "string", title = "Исследование слуха (аудиометрия, камертональные пробы)", enumValues = new[] { "норма", "снижен", "нарушен" }, defaultProperty = "норма" }, additionalExaminations = new { type = "string", title = "Дополнительные исследования (КТ, МРТ, эндоскопия)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (Диагноз)", properties = new { primaryDiagnosisICD10 = new { type = "string", title = "Основной ЛОР-диагноз (МКБ-10)", defaultProperty = "" }, primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" }, severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения", properties = new { treatmentPlan = new { type = "string", title = "План ЛОР-лечения", defaultProperty = "" }, medications = new { type = "string", title = "Медикаментозная терапия (антибиотики, противовоспалительные, местные препараты)", defaultProperty = "" }, procedures = new { type = "string", title = "Процедуры (промывания, ингаляции, физиотерапия)", defaultProperty = "" }, surgicalInterventions = new { type = "string", title = "Хирургические вмешательства (если показаны)", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим, диета, защита органов)", defaultProperty = "" }, followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ОТОРИНОЛАРИНГОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3><p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p><p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p><p><strong>Симптомы со стороны носа:</strong> {{subjective.nasalSymptoms}}</p><p><strong>Симптомы со стороны глотки:</strong> {{subjective.throatSymptoms}}</p><p><strong>Симптомы со стороны ушей:</strong> {{subjective.earSymptoms}}</p><p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p><p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p><p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Осмотр носа:</strong> {{objective.noseExamination}}</p><p><strong>Осмотр глотки:</strong> {{objective.throatExamination}}</p><p><strong>Осмотр ушей:</strong> {{objective.earsExamination}}</p><p><strong>Исследование слуха:</strong> {{objective.hearingTest}}</p><p><strong>Дополнительные исследования:</strong> {{objective.additionalExaminations}}</p><h3>A - ОЦЕНКА (ДИАГНОЗ)</h3><p><strong>Основной ЛОР-диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p><p><strong>Степень тяжести:</strong> {{assessment.severity}}</p><p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ</h3><p><strong>План ЛОР-лечения:</strong> {{plan.treatmentPlan}}</p><p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p><p><strong>Процедуры:</strong> {{plan.procedures}}</p><p><strong>Хирургические вмешательства:</strong> {{plan.surgicalInterventions}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "ENT_INITIAL",
            Title = "Первичный осмотр оториноларинголога",
            Description = "Первичный осмотр оториноларинголога. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Otolaryngologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 150
        };
    }

    private DocTemplate CreateOtolaryngologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { complaintsChanges = new { type = "string", title = "Динамика жалоб", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" }, treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" }, medicationsCurrent = new { type = "string", title = "Текущие препараты", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, examinationCurrent = new { type = "string", title = "Осмотр ЛОР-органов (текущее состояние, динамика)", defaultProperty = "" }, hearingTestCurrent = new { type = "string", title = "Исследование слуха (динамика)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения (коррекция)", properties = new { treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" }, medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ОТОРИНОЛАРИНГОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p><p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p><p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Осмотр ЛОР-органов:</strong> {{objective.examinationCurrent}}</p><p><strong>Исследование слуха:</strong> {{objective.hearingTestCurrent}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p><p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3><p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p><p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "ENT_FOLLOWUP",
            Title = "Повторный осмотр оториноларинголога",
            Description = "Повторный осмотр оториноларинголога.",
            Specialty = AssessmentSpecialty.Otolaryngologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 151
        };
    }

    private DocTemplate CreateOtolaryngologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalComplaints = new { type = "string", title = "Итоговые жалобы", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели (при выписке)", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, finalENTStatus = new { type = "string", title = "Итоговый статус ЛОР-органов", defaultProperty = "" }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { hearingOutcome = new { type = "string", title = "Исход по слуху", enumValues = new[] { "улучшение", "стабилизация", "без изменений", "ухудшение" }, defaultProperty = "стабилизация" }, functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" } } } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План лечения (при выписке)", properties = new { dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ОТОРИНОЛАРИНГОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p><p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><h4>Витальные показатели (при выписке)</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Итоговый статус ЛОР-органов:</strong> {{objective.finalENTStatus}}</p><h4>Функциональный исход</h4><p><strong>Исход по слуху:</strong> {{objective.functionalOutcome.hearingOutcome}}</p><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p><p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3><p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "ENT_DISCHARGE",
            Title = "Заключительный осмотр оториноларинголога",
            Description = "Заключительный осмотр оториноларинголога.",
            Specialty = AssessmentSpecialty.Otolaryngologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 152
        };
    }

    // Уролог
    private DocTemplate CreateUrologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные", properties = new { chiefComplaint = new { type = "string", title = "Основная жалоба (боль, нарушение мочеиспускания, примеси в моче, эректильная дисфункция и др.)", defaultProperty = "" }, historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" }, urination = new { type = "object", title = "Мочеиспускание", properties = new { frequency = new { type = "string", title = "Частота", enumValues = new[] { "нормальная", "учащенное", "редкое" }, defaultProperty = "нормальная" }, character = new { type = "string", title = "Характер", enumValues = new[] { "нормальное", "болезненное", "затрудненное", "недержание" }, defaultProperty = "нормальное" }, volume = new { type = "string", title = "Объем мочи", defaultProperty = "" } } }, pain = new { type = "string", title = "Боль (локализация, характер, иррадиация)", defaultProperty = "" }, sexualFunction = new { type = "string", title = "Сексуальная функция (для мужчин: эрекция, эякуляция)", defaultProperty = "" }, pastMedicalHistory = new { type = "string", title = "История болезни (заболевания мочеполовой системы, операции, травмы)", defaultProperty = "" }, medications = new { type = "string", title = "Принимаемые препараты", defaultProperty = "" }, allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, externalGenitalia = new { type = "string", title = "Осмотр наружных половых органов", defaultProperty = "" }, prostateExamination = new { type = "string", title = "Ректальное исследование простаты (для мужчин: размер, консистенция, болезненность)", defaultProperty = "" }, kidneyExamination = new { type = "string", title = "Осмотр почек (пальпация, симптом Пастернацкого)", defaultProperty = "" }, laboratoryResults = new { type = "object", title = "Результаты лабораторных исследований", properties = new { urinalysis = new { type = "string", title = "Общий анализ мочи", defaultProperty = "" }, urineCulture = new { type = "string", title = "Посев мочи (если проводился)", defaultProperty = "" }, psa = new { type = "string", title = "ПСА (для мужчин, если определялся)", defaultProperty = "" }, bloodTests = new { type = "string", title = "Анализы крови (креатинин, мочевина, ОАК)", defaultProperty = "" } } }, imagingStudies = new { type = "object", title = "Инструментальные исследования", properties = new { ultrasound = new { type = "string", title = "УЗИ (почек, мочевого пузыря, простаты)", defaultProperty = "" }, cystoscopy = new { type = "string", title = "Цистоскопия (если проводилась)", defaultProperty = "" }, otherStudies = new { type = "string", title = "Другие исследования (КТ, МРТ, урография)", defaultProperty = "" } } } } },
                assessment = new { type = "object", title = "A - Оценка (Диагноз)", properties = new { primaryDiagnosisICD10 = new { type = "string", title = "Основной урологический диагноз (МКБ-10)", defaultProperty = "" }, primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" }, severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения", properties = new { treatmentPlan = new { type = "string", title = "План урологического лечения", defaultProperty = "" }, medications = new { type = "string", title = "Медикаментозная терапия (антибиотики, противовоспалительные, альфа-адреноблокаторы и др.)", defaultProperty = "" }, surgicalInterventions = new { type = "string", title = "Хирургические вмешательства (если показаны)", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим, диета, физическая активность)", defaultProperty = "" }, followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР УРОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3><p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p><p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p><h4>Мочеиспускание</h4><p><strong>Частота:</strong> {{subjective.urination.frequency}}</p><p><strong>Характер:</strong> {{subjective.urination.character}}</p><p><strong>Объем мочи:</strong> {{subjective.urination.volume}}</p><p><strong>Боль:</strong> {{subjective.pain}}</p><p><strong>Сексуальная функция:</strong> {{subjective.sexualFunction}}</p><p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p><p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p><p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Осмотр наружных половых органов:</strong> {{objective.externalGenitalia}}</p><p><strong>Ректальное исследование простаты:</strong> {{objective.prostateExamination}}</p><p><strong>Осмотр почек:</strong> {{objective.kidneyExamination}}</p><h4>Результаты лабораторных исследований</h4><p><strong>Общий анализ мочи:</strong> {{objective.laboratoryResults.urinalysis}}</p><p><strong>Посев мочи:</strong> {{objective.laboratoryResults.urineCulture}}</p><p><strong>ПСА:</strong> {{objective.laboratoryResults.psa}}</p><p><strong>Анализы крови:</strong> {{objective.laboratoryResults.bloodTests}}</p><h4>Инструментальные исследования</h4><p><strong>УЗИ:</strong> {{objective.imagingStudies.ultrasound}}</p><p><strong>Цистоскопия:</strong> {{objective.imagingStudies.cystoscopy}}</p><p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p><h3>A - ОЦЕНКА (ДИАГНОЗ)</h3><p><strong>Основной урологический диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p><p><strong>Степень тяжести:</strong> {{assessment.severity}}</p><p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ</h3><p><strong>План урологического лечения:</strong> {{plan.treatmentPlan}}</p><p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p><p><strong>Хирургические вмешательства:</strong> {{plan.surgicalInterventions}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "URO_INITIAL",
            Title = "Первичный осмотр уролога",
            Description = "Первичный осмотр уролога. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Urologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 160
        };
    }

    private DocTemplate CreateUrologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { complaintsChanges = new { type = "string", title = "Динамика жалоб", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" }, urinationChanges = new { type = "string", title = "Динамика мочеиспускания", defaultProperty = "" }, treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" }, medicationsCurrent = new { type = "string", title = "Текущие препараты", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, examinationCurrent = new { type = "string", title = "Осмотр мочеполовой системы (текущее состояние, динамика)", defaultProperty = "" }, laboratoryResultsCurrent = new { type = "string", title = "Лабораторные исследования (динамика)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения (коррекция)", properties = new { treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" }, medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР УРОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p><p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Динамика мочеиспускания:</strong> {{subjective.urinationChanges}}</p><p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p><p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Осмотр мочеполовой системы:</strong> {{objective.examinationCurrent}}</p><p><strong>Лабораторные исследования:</strong> {{objective.laboratoryResultsCurrent}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p><p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3><p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p><p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "URO_FOLLOWUP",
            Title = "Повторный осмотр уролога",
            Description = "Повторный осмотр уролога.",
            Specialty = AssessmentSpecialty.Urologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 161
        };
    }

    private DocTemplate CreateUrologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalComplaints = new { type = "string", title = "Итоговые жалобы", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели (при выписке)", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, finalUrologicalStatus = new { type = "string", title = "Итоговый статус мочеполовой системы", defaultProperty = "" }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { urinationOutcome = new { type = "string", title = "Исход по мочеиспусканию", enumValues = new[] { "улучшение", "стабилизация", "без изменений", "ухудшение" }, defaultProperty = "стабилизация" }, functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" } } } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План лечения (при выписке)", properties = new { dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР УРОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p><p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><h4>Витальные показатели (при выписке)</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Итоговый статус мочеполовой системы:</strong> {{objective.finalUrologicalStatus}}</p><h4>Функциональный исход</h4><p><strong>Исход по мочеиспусканию:</strong> {{objective.functionalOutcome.urinationOutcome}}</p><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p><p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3><p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "URO_DISCHARGE",
            Title = "Заключительный осмотр уролога",
            Description = "Заключительный осмотр уролога.",
            Specialty = AssessmentSpecialty.Urologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 162
        };
    }

    // Гинеколог
    private DocTemplate CreateGynecologistInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные", properties = new { chiefComplaint = new { type = "string", title = "Основная жалоба (боль, выделения, нарушение менструального цикла, бесплодие и др.)", defaultProperty = "" }, historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" }, menstrualHistory = new { type = "object", title = "Менструальный анамнез", properties = new { menarche = new { type = "string", title = "Менархе (возраст начала менструаций)", defaultProperty = "" }, cycle = new { type = "string", title = "Менструальный цикл (регулярность, длительность, обильность)", defaultProperty = "" }, lastPeriod = new { type = "string", title = "Последняя менструация (дата)", defaultProperty = "" } } }, obstetricHistory = new { type = "string", title = "Акушерский анамнез (беременности, роды, аборты)", defaultProperty = "" }, gynecologicalHistory = new { type = "string", title = "Гинекологический анамнез (заболевания, операции, контрацепция)", defaultProperty = "" }, sexualHistory = new { type = "string", title = "Сексуальный анамнез (активность, контрацепция)", defaultProperty = "" }, pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные заболевания)", defaultProperty = "" }, medications = new { type = "string", title = "Принимаемые препараты", defaultProperty = "" }, allergies = new { type = "string", title = "Аллергические реакции", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, externalGenitalia = new { type = "string", title = "Осмотр наружных половых органов", defaultProperty = "" }, speculumExamination = new { type = "string", title = "Осмотр в зеркалах (шейка матки, влагалище, выделения)", defaultProperty = "" }, bimanualExamination = new { type = "string", title = "Бимануальное исследование (матка, придатки, болезненность)", defaultProperty = "" }, laboratoryResults = new { type = "object", title = "Результаты лабораторных исследований", properties = new { papSmear = new { type = "string", title = "Цитологическое исследование (ПАП-тест)", defaultProperty = "" }, cultures = new { type = "string", title = "Посевы (на флору, ИППП)", defaultProperty = "" }, bloodTests = new { type = "string", title = "Анализы крови (гормоны, ОАК, биохимия)", defaultProperty = "" } } }, imagingStudies = new { type = "object", title = "Инструментальные исследования", properties = new { ultrasound = new { type = "string", title = "УЗИ органов малого таза", defaultProperty = "" }, colposcopy = new { type = "string", title = "Кольпоскопия (если проводилась)", defaultProperty = "" }, otherStudies = new { type = "string", title = "Другие исследования (КТ, МРТ, гистероскопия)", defaultProperty = "" } } } } },
                assessment = new { type = "object", title = "A - Оценка (Диагноз)", properties = new { primaryDiagnosisICD10 = new { type = "string", title = "Основной гинекологический диагноз (МКБ-10)", defaultProperty = "" }, primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" }, severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения", properties = new { treatmentPlan = new { type = "string", title = "План гинекологического лечения", defaultProperty = "" }, medications = new { type = "string", title = "Медикаментозная терапия (антибиотики, гормоны, противовоспалительные)", defaultProperty = "" }, surgicalInterventions = new { type = "string", title = "Хирургические вмешательства (если показаны)", defaultProperty = "" }, contraception = new { type = "string", title = "Контрацепция (рекомендации)", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим, диета, физическая активность)", defaultProperty = "" }, followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, скрининг)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ГИНЕКОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3><p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p><p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p><h4>Менструальный анамнез</h4><p><strong>Менархе:</strong> {{subjective.menstrualHistory.menarche}}</p><p><strong>Менструальный цикл:</strong> {{subjective.menstrualHistory.cycle}}</p><p><strong>Последняя менструация:</strong> {{subjective.menstrualHistory.lastPeriod}}</p><p><strong>Акушерский анамнез:</strong> {{subjective.obstetricHistory}}</p><p><strong>Гинекологический анамнез:</strong> {{subjective.gynecologicalHistory}}</p><p><strong>Сексуальный анамнез:</strong> {{subjective.sexualHistory}}</p><p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p><p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p><p><strong>Аллергические реакции:</strong> {{subjective.allergies}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Осмотр наружных половых органов:</strong> {{objective.externalGenitalia}}</p><p><strong>Осмотр в зеркалах:</strong> {{objective.speculumExamination}}</p><p><strong>Бимануальное исследование:</strong> {{objective.bimanualExamination}}</p><h4>Результаты лабораторных исследований</h4><p><strong>Цитологическое исследование:</strong> {{objective.laboratoryResults.papSmear}}</p><p><strong>Посевы:</strong> {{objective.laboratoryResults.cultures}}</p><p><strong>Анализы крови:</strong> {{objective.laboratoryResults.bloodTests}}</p><h4>Инструментальные исследования</h4><p><strong>УЗИ органов малого таза:</strong> {{objective.imagingStudies.ultrasound}}</p><p><strong>Кольпоскопия:</strong> {{objective.imagingStudies.colposcopy}}</p><p><strong>Другие исследования:</strong> {{objective.imagingStudies.otherStudies}}</p><h3>A - ОЦЕНКА (ДИАГНОЗ)</h3><p><strong>Основной гинекологический диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p><p><strong>Степень тяжести:</strong> {{assessment.severity}}</p><p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ</h3><p><strong>План гинекологического лечения:</strong> {{plan.treatmentPlan}}</p><p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p><p><strong>Хирургические вмешательства:</strong> {{plan.surgicalInterventions}}</p><p><strong>Контрацепция:</strong> {{plan.contraception}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "GYNEC_INITIAL",
            Title = "Первичный осмотр гинеколога",
            Description = "Первичный осмотр гинеколога. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Gynecologist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 170
        };
    }

    private DocTemplate CreateGynecologistFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { complaintsChanges = new { type = "string", title = "Динамика жалоб", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" }, menstrualChanges = new { type = "string", title = "Динамика менструального цикла", defaultProperty = "" }, treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" }, medicationsCurrent = new { type = "string", title = "Текущие препараты", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, examinationCurrent = new { type = "string", title = "Гинекологический осмотр (текущее состояние, динамика)", defaultProperty = "" }, laboratoryResultsCurrent = new { type = "string", title = "Лабораторные исследования (динамика)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения (коррекция)", properties = new { treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" }, medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ГИНЕКОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p><p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Динамика менструального цикла:</strong> {{subjective.menstrualChanges}}</p><p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p><p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Гинекологический осмотр:</strong> {{objective.examinationCurrent}}</p><p><strong>Лабораторные исследования:</strong> {{objective.laboratoryResultsCurrent}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p><p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3><p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p><p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "GYNEC_FOLLOWUP",
            Title = "Повторный осмотр гинеколога",
            Description = "Повторный осмотр гинеколога.",
            Specialty = AssessmentSpecialty.Gynecologist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 171
        };
    }

    private DocTemplate CreateGynecologistDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalComplaints = new { type = "string", title = "Итоговые жалобы", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели (при выписке)", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, finalGynecologicalStatus = new { type = "string", title = "Итоговый статус репродуктивной системы", defaultProperty = "" }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { menstrualOutcome = new { type = "string", title = "Исход по менструальному циклу", enumValues = new[] { "улучшение", "стабилизация", "без изменений", "ухудшение" }, defaultProperty = "стабилизация" }, functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" } } } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План лечения (при выписке)", properties = new { dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке", defaultProperty = "" }, contraceptionRecommendations = new { type = "string", title = "Рекомендации по контрацепции", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров, скрининг)", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ГИНЕКОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p><p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><h4>Витальные показатели (при выписке)</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Итоговый статус репродуктивной системы:</strong> {{objective.finalGynecologicalStatus}}</p><h4>Функциональный исход</h4><p><strong>Исход по менструальному циклу:</strong> {{objective.functionalOutcome.menstrualOutcome}}</p><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p><p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3><p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p><p><strong>Рекомендации по контрацепции:</strong> {{plan.contraceptionRecommendations}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "GYNEC_DISCHARGE",
            Title = "Заключительный осмотр гинеколога",
            Description = "Заключительный осмотр гинеколога.",
            Specialty = AssessmentSpecialty.Gynecologist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 172
        };
    }

    // Психиатр
    private DocTemplate CreatePsychiatristInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные", properties = new { chiefComplaint = new { type = "string", title = "Основная жалоба (изменения настроения, тревога, депрессия, нарушения сна, галлюцинации и др.)", defaultProperty = "" }, historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания (когда началось, как развивалось)", defaultProperty = "" }, mood = new { type = "object", title = "Настроение", properties = new { current = new { type = "string", title = "Текущее настроение", enumValues = new[] { "нормальное", "подавленное", "повышенное", "тревожное", "раздражительное", "лабильное" }, defaultProperty = "нормальное" }, changes = new { type = "string", title = "Изменения настроения (динамика)", defaultProperty = "" } } }, sleep = new { type = "string", title = "Сон (нарушения, длительность, качество)", defaultProperty = "" }, appetite = new { type = "string", title = "Аппетит (изменения)", defaultProperty = "" }, anxiety = new { type = "string", title = "Тревога (выраженность, проявления)", defaultProperty = "" }, suicidalThoughts = new { type = "string", title = "Суицидальные мысли (наличие, выраженность)", defaultProperty = "" }, pastMedicalHistory = new { type = "string", title = "История болезни (перенесенные психические заболевания, госпитализации)", defaultProperty = "" }, familyHistory = new { type = "string", title = "Семейный анамнез (психические заболевания у родственников)", defaultProperty = "" }, medications = new { type = "string", title = "Принимаемые препараты (психофармакологические, другие)", defaultProperty = "" }, substanceUse = new { type = "string", title = "Употребление психоактивных веществ (алкоголь, наркотики)", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, mentalStatusExamination = new { type = "object", title = "Психический статус", properties = new { appearance = new { type = "string", title = "Внешний вид (опрятность, мимика, поза)", defaultProperty = "" }, behavior = new { type = "string", title = "Поведение (контактность, активность, адекватность)", defaultProperty = "" }, speech = new { type = "string", title = "Речь (темп, громкость, связность)", defaultProperty = "" }, mood = new { type = "string", title = "Настроение (объективная оценка)", enumValues = new[] { "нормальное", "подавленное", "повышенное", "тревожное", "раздражительное" }, defaultProperty = "нормальное" }, affect = new { type = "string", title = "Аффект (адекватность, лабильность)", defaultProperty = "" }, thoughtProcess = new { type = "string", title = "Мышление (темп, связность, продуктивность)", defaultProperty = "" }, thoughtContent = new { type = "string", title = "Содержание мыслей (навязчивости, бред, суицидальные мысли)", defaultProperty = "" }, perception = new { type = "string", title = "Восприятие (галлюцинации, иллюзии)", defaultProperty = "" }, cognition = new { type = "string", title = "Когнитивные функции (память, внимание, ориентация)", defaultProperty = "" }, insight = new { type = "string", title = "Критичность (критика к состоянию, заболеванию)", defaultProperty = "" } } }, suicidalRisk = new { type = "object", title = "Оценка суицидального риска", properties = new { presence = new { type = "boolean", title = "Наличие суицидального риска", defaultProperty = false }, level = new { type = "string", title = "Уровень риска", enumValues = new[] { "низкий", "средний", "высокий", "очень высокий" }, defaultProperty = "низкий" }, protectiveFactors = new { type = "string", title = "Защитные факторы", defaultProperty = "" } } }, laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований (если проводились)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (Диагноз)", properties = new { primaryDiagnosisICD10 = new { type = "string", title = "Основной психиатрический диагноз (МКБ-10)", defaultProperty = "" }, primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" }, severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, functionalImpairment = new { type = "string", title = "Функциональные нарушения (самообслуживание, работа, социальные отношения)", defaultProperty = "" }, concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения", properties = new { treatmentPlan = new { type = "string", title = "План психиатрического лечения", defaultProperty = "" }, medications = new { type = "string", title = "Медикаментозная терапия (антидепрессанты, нейролептики, анксиолитики, нормотимики, дозировки)", defaultProperty = "" }, psychotherapy = new { type = "string", title = "Психотерапия (вид, частота сеансов)", defaultProperty = "" }, hospitalization = new { type = "string", title = "Показания к госпитализации (если есть)", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим, физическая активность, отказ от ПАВ)", defaultProperty = "" }, followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров, показания к экстренному обращению)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ПСИХИАТРА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3><p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p><p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p><h4>Настроение</h4><p><strong>Текущее настроение:</strong> {{subjective.mood.current}}</p><p><strong>Изменения настроения:</strong> {{subjective.mood.changes}}</p><p><strong>Сон:</strong> {{subjective.sleep}}</p><p><strong>Аппетит:</strong> {{subjective.appetite}}</p><p><strong>Тревога:</strong> {{subjective.anxiety}}</p><p><strong>Суицидальные мысли:</strong> {{subjective.suicidalThoughts}}</p><p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p><p><strong>Семейный анамнез:</strong> {{subjective.familyHistory}}</p><p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p><p><strong>Употребление психоактивных веществ:</strong> {{subjective.substanceUse}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><h4>Психический статус</h4><p><strong>Внешний вид:</strong> {{objective.mentalStatusExamination.appearance}}</p><p><strong>Поведение:</strong> {{objective.mentalStatusExamination.behavior}}</p><p><strong>Речь:</strong> {{objective.mentalStatusExamination.speech}}</p><p><strong>Настроение:</strong> {{objective.mentalStatusExamination.mood}}</p><p><strong>Аффект:</strong> {{objective.mentalStatusExamination.affect}}</p><p><strong>Мышление:</strong> {{objective.mentalStatusExamination.thoughtProcess}}</p><p><strong>Содержание мыслей:</strong> {{objective.mentalStatusExamination.thoughtContent}}</p><p><strong>Восприятие:</strong> {{objective.mentalStatusExamination.perception}}</p><p><strong>Когнитивные функции:</strong> {{objective.mentalStatusExamination.cognition}}</p><p><strong>Критичность:</strong> {{objective.mentalStatusExamination.insight}}</p><h4>Оценка суицидального риска</h4><p><strong>Наличие суицидального риска:</strong> {{#objective.suicidalRisk.presence}}Да{{/objective.suicidalRisk.presence}}{{^objective.suicidalRisk.presence}}Нет{{/objective.suicidalRisk.presence}}</p><p><strong>Уровень риска:</strong> {{objective.suicidalRisk.level}}</p><p><strong>Защитные факторы:</strong> {{objective.suicidalRisk.protectiveFactors}}</p><p><strong>Результаты лабораторных исследований:</strong> {{objective.laboratoryResults}}</p><h3>A - ОЦЕНКА (ДИАГНОЗ)</h3><p><strong>Основной психиатрический диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p><p><strong>Степень тяжести:</strong> {{assessment.severity}}</p><p><strong>Функциональные нарушения:</strong> {{assessment.functionalImpairment}}</p><p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ</h3><p><strong>План психиатрического лечения:</strong> {{plan.treatmentPlan}}</p><p><strong>Медикаментозная терапия:</strong> {{plan.medications}}</p><p><strong>Психотерапия:</strong> {{plan.psychotherapy}}</p><p><strong>Показания к госпитализации:</strong> {{plan.hospitalization}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "PSYCHIATRY_INITIAL",
            Title = "Первичный осмотр психиатра",
            Description = "Первичный осмотр психиатра. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Psychiatrist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 180
        };
    }

    private DocTemplate CreatePsychiatristFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { complaintsChanges = new { type = "string", title = "Динамика жалоб", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" }, moodChanges = new { type = "string", title = "Динамика настроения", defaultProperty = "" }, sleepChanges = new { type = "string", title = "Динамика сна", defaultProperty = "" }, treatmentCompliance = new { type = "string", title = "Соблюдение лечения", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" }, medicationsCurrent = new { type = "string", title = "Текущие препараты", defaultProperty = "" }, suicidalThoughtsCurrent = new { type = "string", title = "Суицидальные мысли (текущее состояние)", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, mentalStatusCurrent = new { type = "string", title = "Психический статус (текущее состояние, динамика)", defaultProperty = "" }, suicidalRiskCurrent = new { type = "object", title = "Оценка суицидального риска (текущая)", properties = new { presence = new { type = "boolean", title = "Наличие суицидального риска", defaultProperty = false }, level = new { type = "string", title = "Уровень риска", enumValues = new[] { "низкий", "средний", "высокий", "очень высокий" }, defaultProperty = "низкий" } } } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, functionalImprovement = new { type = "string", title = "Функциональное улучшение (самообслуживание, работа, социальные отношения)", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения (коррекция)", properties = new { treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" }, medicationsAdjustment = new { type = "string", title = "Коррекция медикаментозной терапии", defaultProperty = "" }, psychotherapyAdjustment = new { type = "string", title = "Коррекция психотерапии", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ПСИХИАТРА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p><p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Динамика настроения:</strong> {{subjective.moodChanges}}</p><p><strong>Динамика сна:</strong> {{subjective.sleepChanges}}</p><p><strong>Соблюдение лечения:</strong> {{subjective.treatmentCompliance}}</p><p><strong>Текущие препараты:</strong> {{subjective.medicationsCurrent}}</p><p><strong>Суицидальные мысли:</strong> {{subjective.suicidalThoughtsCurrent}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Психический статус:</strong> {{objective.mentalStatusCurrent}}</p><h4>Оценка суицидального риска (текущая)</h4><p><strong>Наличие суицидального риска:</strong> {{#objective.suicidalRiskCurrent.presence}}Да{{/objective.suicidalRiskCurrent.presence}}{{^objective.suicidalRiskCurrent.presence}}Нет{{/objective.suicidalRiskCurrent.presence}}</p><p><strong>Уровень риска:</strong> {{objective.suicidalRiskCurrent.level}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p><p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p><p><strong>Функциональное улучшение:</strong> {{assessment.functionalImprovement}}</p><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3><p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p><p><strong>Коррекция медикаментозной терапии:</strong> {{plan.medicationsAdjustment}}</p><p><strong>Коррекция психотерапии:</strong> {{plan.psychotherapyAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "PSYCHIATRY_FOLLOWUP",
            Title = "Повторный осмотр психиатра",
            Description = "Повторный осмотр психиатра.",
            Specialty = AssessmentSpecialty.Psychiatrist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 181
        };
    }

    private DocTemplate CreatePsychiatristDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalComplaints = new { type = "string", title = "Итоговые жалобы", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели (при выписке)", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, finalMentalStatus = new { type = "string", title = "Итоговый психический статус", defaultProperty = "" }, suicidalRiskFinal = new { type = "object", title = "Оценка суицидального риска (при выписке)", properties = new { presence = new { type = "boolean", title = "Наличие суицидального риска", defaultProperty = false }, level = new { type = "string", title = "Уровень риска", enumValues = new[] { "низкий", "средний", "высокий", "очень высокий" }, defaultProperty = "низкий" } } }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" }, socialFunctioning = new { type = "string", title = "Социальное функционирование (самообслуживание, работа, отношения)", defaultProperty = "" } } } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План лечения (при выписке)", properties = new { dischargeMedications = new { type = "string", title = "Медикаментозная терапия при выписке (препараты, дозировки, режим приема)", defaultProperty = "" }, psychotherapyRecommendations = new { type = "string", title = "Рекомендации по психотерапии", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим, физическая активность, отказ от ПАВ)", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных осмотров)", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения (включая суицидальный риск)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ПСИХИАТРА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p><p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><h4>Витальные показатели (при выписке)</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><p><strong>Итоговый психический статус:</strong> {{objective.finalMentalStatus}}</p><h4>Оценка суицидального риска (при выписке)</h4><p><strong>Наличие суицидального риска:</strong> {{#objective.suicidalRiskFinal.presence}}Да{{/objective.suicidalRiskFinal.presence}}{{^objective.suicidalRiskFinal.presence}}Нет{{/objective.suicidalRiskFinal.presence}}</p><p><strong>Уровень риска:</strong> {{objective.suicidalRiskFinal.level}}</p><h4>Функциональный исход</h4><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><p><strong>Социальное функционирование:</strong> {{objective.functionalOutcome.socialFunctioning}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p><p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3><p><strong>Медикаментозная терапия при выписке:</strong> {{plan.dischargeMedications}}</p><p><strong>Рекомендации по психотерапии:</strong> {{plan.psychotherapyRecommendations}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "PSYCHIATRY_DISCHARGE",
            Title = "Заключительный осмотр психиатра",
            Description = "Заключительный осмотр психиатра.",
            Specialty = AssessmentSpecialty.Psychiatrist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 182
        };
    }

    // Диетолог
    private DocTemplate CreateDietitianInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные", properties = new { chiefComplaint = new { type = "string", title = "Основная жалоба (избыточный/недостаточный вес, нарушения пищеварения, пищевая непереносимость и др.)", defaultProperty = "" }, historyOfPresentIllness = new { type = "string", title = "Анамнез настоящего заболевания", defaultProperty = "" }, currentDiet = new { type = "object", title = "Текущий рацион питания", properties = new { mealsPerDay = new { type = "integer", title = "Количество приемов пищи в день", minimum = 1, maximum = 10, defaultProperty = 3 }, typicalMeals = new { type = "string", title = "Типичные приемы пищи (описание)", defaultProperty = "" }, fluidIntake = new { type = "string", title = "Потребление жидкости (л/день)", defaultProperty = "" }, eatingHabits = new { type = "string", title = "Пищевые привычки (перекусы, ночные приемы пищи, эмоциональное питание)", defaultProperty = "" } } }, foodIntolerances = new { type = "string", title = "Пищевая непереносимость, аллергии", defaultProperty = "" }, pastMedicalHistory = new { type = "string", title = "История болезни (заболевания ЖКТ, эндокринные, метаболические)", defaultProperty = "" }, medications = new { type = "string", title = "Принимаемые препараты", defaultProperty = "" }, physicalActivity = new { type = "string", title = "Физическая активность (уровень, частота)", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, anthropometry = new { type = "object", title = "Антропометрия", properties = new { weight = new { type = "number", title = "Вес (кг)", minimum = 10, maximum = 300, defaultProperty = 70 }, height = new { type = "number", title = "Рост (см)", minimum = 50, maximum = 250, defaultProperty = 170 }, bmi = new { type = "number", title = "ИМТ (кг/м²)", minimum = 10, maximum = 60, defaultProperty = 24 }, waistCircumference = new { type = "number", title = "Окружность талии (см)", minimum = 40, maximum = 200, defaultProperty = 0 }, bodyComposition = new { type = "string", title = "Состав тела (если определялся: мышечная масса, жировая масса)", defaultProperty = "" } } }, physicalExamination = new { type = "string", title = "Физикальный осмотр (общее состояние, признаки дефицита/избытка веса)", defaultProperty = "" }, laboratoryResults = new { type = "string", title = "Результаты лабораторных исследований (глюкоза, липиды, витамины, микроэлементы)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (Диагноз)", properties = new { primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" }, primaryDiagnosisDescription = new { type = "string", title = "Описание основного диагноза", defaultProperty = "" }, nutritionalStatus = new { type = "string", title = "Нутритивный статус", enumValues = new[] { "нормальный", "избыточный вес", "ожирение", "недостаточный вес", "истощение" }, defaultProperty = "нормальный" }, severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, concomitantDiagnoses = new { type = "string", title = "Сопутствующие диагнозы (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения", properties = new { treatmentPlan = new { type = "string", title = "План диетологического лечения", defaultProperty = "" }, dietaryRecommendations = new { type = "string", title = "Диетические рекомендации (рацион, режим питания, калорийность, БЖУ)", defaultProperty = "" }, mealPlan = new { type = "string", title = "План питания (примерное меню, режим приема пищи)", defaultProperty = "" }, supplements = new { type = "string", title = "Биологически активные добавки, витамины (если показаны)", defaultProperty = "" }, physicalActivityRecommendations = new { type = "string", title = "Рекомендации по физической активности", defaultProperty = "" }, monitoring = new { type = "string", title = "Мониторинг (контроль веса, лабораторные показатели)", defaultProperty = "" }, followUp = new { type = "string", title = "План наблюдения (сроки контрольных осмотров)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР ДИЕТОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3><p><strong>Основная жалоба:</strong> {{subjective.chiefComplaint}}</p><p><strong>Анамнез настоящего заболевания:</strong> {{subjective.historyOfPresentIllness}}</p><h4>Текущий рацион питания</h4><p><strong>Количество приемов пищи в день:</strong> {{subjective.currentDiet.mealsPerDay}}</p><p><strong>Типичные приемы пищи:</strong> {{subjective.currentDiet.typicalMeals}}</p><p><strong>Потребление жидкости:</strong> {{subjective.currentDiet.fluidIntake}} л/день</p><p><strong>Пищевые привычки:</strong> {{subjective.currentDiet.eatingHabits}}</p><p><strong>Пищевая непереносимость, аллергии:</strong> {{subjective.foodIntolerances}}</p><p><strong>История болезни:</strong> {{subjective.pastMedicalHistory}}</p><p><strong>Принимаемые препараты:</strong> {{subjective.medications}}</p><p><strong>Физическая активность:</strong> {{subjective.physicalActivity}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><h4>Антропометрия</h4><p><strong>Вес:</strong> {{objective.anthropometry.weight}} кг</p><p><strong>Рост:</strong> {{objective.anthropometry.height}} см</p><p><strong>ИМТ:</strong> {{objective.anthropometry.bmi}} кг/м²</p><p><strong>Окружность талии:</strong> {{objective.anthropometry.waistCircumference}} см</p><p><strong>Состав тела:</strong> {{objective.anthropometry.bodyComposition}}</p><p><strong>Физикальный осмотр:</strong> {{objective.physicalExamination}}</p><p><strong>Результаты лабораторных исследований:</strong> {{objective.laboratoryResults}}</p><h3>A - ОЦЕНКА (ДИАГНОЗ)</h3><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Описание основного диагноза:</strong> {{assessment.primaryDiagnosisDescription}}</p><p><strong>Нутритивный статус:</strong> {{assessment.nutritionalStatus}}</p><p><strong>Степень тяжести:</strong> {{assessment.severity}}</p><p><strong>Сопутствующие диагнозы (МКБ-10):</strong> {{assessment.concomitantDiagnoses}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ</h3><p><strong>План диетологического лечения:</strong> {{plan.treatmentPlan}}</p><p><strong>Диетические рекомендации:</strong> {{plan.dietaryRecommendations}}</p><p><strong>План питания:</strong> {{plan.mealPlan}}</p><p><strong>БАД, витамины:</strong> {{plan.supplements}}</p><p><strong>Рекомендации по физической активности:</strong> {{plan.physicalActivityRecommendations}}</p><p><strong>Мониторинг:</strong> {{plan.monitoring}}</p><p><strong>План наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "DIET_INITIAL",
            Title = "Первичный осмотр диетолога",
            Description = "Первичный осмотр диетолога. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.Nutritionist,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 190
        };
    }

    private DocTemplate CreateDietitianFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { complaintsChanges = new { type = "string", title = "Динамика жалоб", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие жалобы", defaultProperty = "" }, dietCompliance = new { type = "string", title = "Соблюдение диеты", enumValues = new[] { "полное", "частичное", "не соблюдает" }, defaultProperty = "полное" }, dietaryChanges = new { type = "string", title = "Изменения в рационе питания", defaultProperty = "" }, physicalActivityChanges = new { type = "string", title = "Изменения в физической активности", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, anthropometryCurrent = new { type = "object", title = "Антропометрия (текущая)", properties = new { weight = new { type = "number", title = "Вес (кг)", minimum = 10, maximum = 300, defaultProperty = 70 }, bmi = new { type = "number", title = "ИМТ (кг/м²)", minimum = 10, maximum = 60, defaultProperty = 24 }, waistCircumference = new { type = "number", title = "Окружность талии (см)", minimum = 40, maximum = 200, defaultProperty = 0 } } }, weightChange = new { type = "object", title = "Динамика веса", properties = new { change = new { type = "number", title = "Изменение веса (кг)", minimum = -100, maximum = 100, defaultProperty = 0 }, percentChange = new { type = "number", title = "Изменение веса (%)", minimum = -50, maximum = 50, defaultProperty = 0 } } }, laboratoryResultsCurrent = new { type = "string", title = "Лабораторные исследования (динамика)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { treatmentEffectiveness = new { type = "string", title = "Эффективность лечения", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, clinicalImprovement = new { type = "string", title = "Клиническое улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, nutritionalStatusCurrent = new { type = "string", title = "Нутритивный статус (текущий)", enumValues = new[] { "нормальный", "избыточный вес", "ожирение", "недостаточный вес", "истощение" }, defaultProperty = "нормальный" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз (МКБ-10)", defaultProperty = "" } } },
                plan = new { type = "object", title = "P - План лечения (коррекция)", properties = new { treatmentPlanAdjustment = new { type = "string", title = "Коррекция плана лечения", defaultProperty = "" }, dietaryRecommendationsAdjustment = new { type = "string", title = "Коррекция диетических рекомендаций", defaultProperty = "" }, mealPlanAdjustment = new { type = "string", title = "Коррекция плана питания", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР ДИЕТОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Динамика жалоб:</strong> {{subjective.complaintsChanges}}</p><p><strong>Текущие жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Соблюдение диеты:</strong> {{subjective.dietCompliance}}</p><p><strong>Изменения в рационе питания:</strong> {{subjective.dietaryChanges}}</p><p><strong>Изменения в физической активности:</strong> {{subjective.physicalActivityChanges}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><h4>Витальные показатели</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><h4>Антропометрия (текущая)</h4><p><strong>Вес:</strong> {{objective.anthropometryCurrent.weight}} кг</p><p><strong>ИМТ:</strong> {{objective.anthropometryCurrent.bmi}} кг/м²</p><p><strong>Окружность талии:</strong> {{objective.anthropometryCurrent.waistCircumference}} см</p><h4>Динамика веса</h4><p><strong>Изменение веса:</strong> {{objective.weightChange.change}} кг ({{objective.weightChange.percentChange}}%)</p><p><strong>Лабораторные исследования:</strong> {{objective.laboratoryResultsCurrent}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность лечения:</strong> {{assessment.treatmentEffectiveness}}</p><p><strong>Клиническое улучшение:</strong> {{assessment.clinicalImprovement}}</p><p><strong>Нутритивный статус (текущий):</strong> {{assessment.nutritionalStatusCurrent}}</p><p><strong>Основной диагноз (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (коррекция)</h3><p><strong>Коррекция плана лечения:</strong> {{plan.treatmentPlanAdjustment}}</p><p><strong>Коррекция диетических рекомендаций:</strong> {{plan.dietaryRecommendationsAdjustment}}</p><p><strong>Коррекция плана питания:</strong> {{plan.mealPlanAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "DIET_FOLLOWUP",
            Title = "Повторный осмотр диетолога",
            Description = "Повторный осмотр диетолога.",
            Specialty = AssessmentSpecialty.Nutritionist,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 191
        };
    }

    private DocTemplate CreateDietitianDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalComplaints = new { type = "string", title = "Итоговые жалобы", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость лечения", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента лечением", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { vitalSigns = new { type = "object", title = "Витальные показатели (при выписке)", properties = new { bloodPressureSystolic = new { type = "integer", title = "АД систолическое (мм рт.ст.)", minimum = 60, maximum = 250, defaultProperty = 120 }, bloodPressureDiastolic = new { type = "integer", title = "АД диастолическое (мм рт.ст.)", minimum = 40, maximum = 150, defaultProperty = 80 }, heartRate = new { type = "integer", title = "Пульс (уд/мин)", minimum = 30, maximum = 220, defaultProperty = 72 }, temperature = new { type = "number", title = "Температура тела (°C)", minimum = 35.0, maximum = 42.0, defaultProperty = 36.6 } } }, anthropometryFinal = new { type = "object", title = "Антропометрия (при выписке)", properties = new { weight = new { type = "number", title = "Вес (кг)", minimum = 10, maximum = 300, defaultProperty = 70 }, bmi = new { type = "number", title = "ИМТ (кг/м²)", minimum = 10, maximum = 60, defaultProperty = 24 }, waistCircumference = new { type = "number", title = "Окружность талии (см)", minimum = 40, maximum = 200, defaultProperty = 0 } } }, totalWeightChange = new { type = "object", title = "Общее изменение веса за период лечения", properties = new { change = new { type = "number", title = "Изменение веса (кг)", minimum = -100, maximum = 100, defaultProperty = 0 }, percentChange = new { type = "number", title = "Изменение веса (%)", minimum = -50, maximum = 50, defaultProperty = 0 } } }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { nutritionalOutcome = new { type = "string", title = "Исход по нутритивному статусу", enumValues = new[] { "улучшение", "стабилизация", "без изменений", "ухудшение" }, defaultProperty = "стабилизация" }, functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" } } } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка состояния пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели лечения", defaultProperty = "" }, primaryDiagnosisICD10 = new { type = "string", title = "Основной диагноз при выписке (МКБ-10)", defaultProperty = "" }, finalNutritionalStatus = new { type = "string", title = "Итоговый нутритивный статус", enumValues = new[] { "нормальный", "избыточный вес", "ожирение", "недостаточный вес", "истощение" }, defaultProperty = "нормальный" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План лечения (при выписке)", properties = new { dischargeDietaryRecommendations = new { type = "string", title = "Диетические рекомендации при выписке", defaultProperty = "" }, dischargeMealPlan = new { type = "string", title = "План питания при выписке", defaultProperty = "" }, supplementsRecommendations = new { type = "string", title = "Рекомендации по БАД, витаминам", defaultProperty = "" }, lifestyleRecommendations = new { type = "string", title = "Рекомендации по образу жизни (режим питания, физическая активность)", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (контроль веса, лабораторные показатели)", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР ДИЕТОЛОГА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговые жалобы:</strong> {{subjective.finalComplaints}}</p><p><strong>Переносимость лечения:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента лечением:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><h4>Витальные показатели (при выписке)</h4><p><strong>АД:</strong> {{objective.vitalSigns.bloodPressureSystolic}}/{{objective.vitalSigns.bloodPressureDiastolic}} мм рт.ст.</p><p><strong>Пульс:</strong> {{objective.vitalSigns.heartRate}} уд/мин</p><p><strong>Температура:</strong> {{objective.vitalSigns.temperature}} °C</p><h4>Антропометрия (при выписке)</h4><p><strong>Вес:</strong> {{objective.anthropometryFinal.weight}} кг</p><p><strong>ИМТ:</strong> {{objective.anthropometryFinal.bmi}} кг/м²</p><p><strong>Окружность талии:</strong> {{objective.anthropometryFinal.waistCircumference}} см</p><h4>Общее изменение веса за период лечения</h4><p><strong>Изменение веса:</strong> {{objective.totalWeightChange.change}} кг ({{objective.totalWeightChange.percentChange}}%)</p><h4>Функциональный исход</h4><p><strong>Исход по нутритивному статусу:</strong> {{objective.functionalOutcome.nutritionalOutcome}}</p><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка состояния пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели лечения:</strong> {{assessment.achievedGoals}}</p><p><strong>Основной диагноз при выписке (МКБ-10):</strong> {{assessment.primaryDiagnosisICD10}}</p><p><strong>Итоговый нутритивный статус:</strong> {{assessment.finalNutritionalStatus}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН ЛЕЧЕНИЯ (при выписке)</h3><p><strong>Диетические рекомендации при выписке:</strong> {{plan.dischargeDietaryRecommendations}}</p><p><strong>План питания при выписке:</strong> {{plan.dischargeMealPlan}}</p><p><strong>Рекомендации по БАД, витаминам:</strong> {{plan.supplementsRecommendations}}</p><p><strong>Рекомендации по образу жизни:</strong> {{plan.lifestyleRecommendations}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "DIET_DISCHARGE",
            Title = "Заключительный осмотр диетолога",
            Description = "Заключительный осмотр диетолога.",
            Specialty = AssessmentSpecialty.Nutritionist,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 192
        };
    }

    // Социальный работник
    private DocTemplate CreateSocialWorkerInitialTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные", properties = new { chiefComplaint = new { type = "string", title = "Основная жалоба/проблема (социальные, бытовые, материальные трудности)", defaultProperty = "" }, historyOfPresentSituation = new { type = "string", title = "Анамнез настоящей ситуации (как возникла проблема, длительность)", defaultProperty = "" }, familyStatus = new { type = "object", title = "Семейное положение", properties = new { status = new { type = "string", title = "Статус", enumValues = new[] { "холост/не замужем", "женат/замужем", "разведен/разведена", "вдовец/вдова" }, defaultProperty = "" }, familyComposition = new { type = "string", title = "Состав семьи (количество членов, отношения)", defaultProperty = "" } } }, livingConditions = new { type = "object", title = "Условия проживания", properties = new { quality = new { type = "string", title = "Качество условий", enumValues = new[] { "удовлетворительные", "неудовлетворительные", "требуют улучшения" }, defaultProperty = "удовлетворительные" }, description = new { type = "string", title = "Описание условий проживания", defaultProperty = "" } } }, socialSupport = new { type = "string", title = "Социальная поддержка (семья, друзья, социальные службы)", defaultProperty = "" }, financialSituation = new { type = "string", title = "Материальное положение (доходы, источники)", defaultProperty = "" }, employmentStatus = new { type = "string", title = "Трудоустройство (работа, пенсия, инвалидность, безработный)", defaultProperty = "" }, education = new { type = "string", title = "Образование", defaultProperty = "" }, pastSocialHistory = new { type = "string", title = "История социальных проблем, обращений в социальные службы", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные", properties = new { needsAssessment = new { type = "object", title = "Оценка потребностей", properties = new { medicalNeeds = new { type = "string", title = "Медицинские потребности", defaultProperty = "" }, socialNeeds = new { type = "string", title = "Социальные потребности (жилье, материальная помощь, уход)", defaultProperty = "" }, psychologicalNeeds = new { type = "string", title = "Психологические потребности", defaultProperty = "" }, legalNeeds = new { type = "string", title = "Правовые потребности (оформление документов, льгот)", defaultProperty = "" } } }, functionalAssessment = new { type = "object", title = "Функциональная оценка", properties = new { selfCare = new { type = "string", title = "Самообслуживание", enumValues = new[] { "полностью независим", "частично зависим", "полностью зависим" }, defaultProperty = "полностью независим" }, mobility = new { type = "string", title = "Мобильность", enumValues = new[] { "полностью мобилен", "частично мобилен", "иммобилен" }, defaultProperty = "полностью мобилен" }, socialFunctioning = new { type = "string", title = "Социальное функционирование (общение, участие в общественной жизни)", defaultProperty = "" } } }, riskFactors = new { type = "string", title = "Факторы риска (одиночество, насилие, зависимость, бедность)", defaultProperty = "" }, availableResources = new { type = "string", title = "Доступные ресурсы (социальные службы, программы поддержки)", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (Диагноз)", properties = new { primarySocialDiagnosis = new { type = "string", title = "Основная социальная проблема/диагноз", defaultProperty = "" }, primaryDiagnosisDescription = new { type = "string", title = "Описание основной проблемы", defaultProperty = "" }, severity = new { type = "string", title = "Степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, priorityNeeds = new { type = "string", title = "Приоритетные потребности", defaultProperty = "" }, riskLevel = new { type = "string", title = "Уровень социального риска", enumValues = new[] { "низкий", "средний", "высокий", "очень высокий" }, defaultProperty = "средний" } } },
                plan = new { type = "object", title = "P - План работы", properties = new { interventionPlan = new { type = "string", title = "План социального вмешательства", defaultProperty = "" }, servicesProvided = new { type = "string", title = "Предоставляемые услуги (консультации, помощь в оформлении документов, материальная помощь)", defaultProperty = "" }, referrals = new { type = "string", title = "Направления в другие службы (медицинские, юридические, социальные)", defaultProperty = "" }, supportPlan = new { type = "string", title = "План поддержки (регулярные визиты, телефонные контакты)", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения (сроки контрольных визитов)", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПЕРВИЧНЫЙ ОСМОТР СОЦИАЛЬНОГО РАБОТНИКА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ</h3><p><strong>Основная жалоба/проблема:</strong> {{subjective.chiefComplaint}}</p><p><strong>Анамнез настоящей ситуации:</strong> {{subjective.historyOfPresentSituation}}</p><h4>Семейное положение</h4><p><strong>Статус:</strong> {{subjective.familyStatus.status}}</p><p><strong>Состав семьи:</strong> {{subjective.familyStatus.familyComposition}}</p><h4>Условия проживания</h4><p><strong>Качество условий:</strong> {{subjective.livingConditions.quality}}</p><p><strong>Описание условий проживания:</strong> {{subjective.livingConditions.description}}</p><p><strong>Социальная поддержка:</strong> {{subjective.socialSupport}}</p><p><strong>Материальное положение:</strong> {{subjective.financialSituation}}</p><p><strong>Трудоустройство:</strong> {{subjective.employmentStatus}}</p><p><strong>Образование:</strong> {{subjective.education}}</p><p><strong>История социальных проблем:</strong> {{subjective.pastSocialHistory}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ</h3><h4>Оценка потребностей</h4><p><strong>Медицинские потребности:</strong> {{objective.needsAssessment.medicalNeeds}}</p><p><strong>Социальные потребности:</strong> {{objective.needsAssessment.socialNeeds}}</p><p><strong>Психологические потребности:</strong> {{objective.needsAssessment.psychologicalNeeds}}</p><p><strong>Правовые потребности:</strong> {{objective.needsAssessment.legalNeeds}}</p><h4>Функциональная оценка</h4><p><strong>Самообслуживание:</strong> {{objective.functionalAssessment.selfCare}}</p><p><strong>Мобильность:</strong> {{objective.functionalAssessment.mobility}}</p><p><strong>Социальное функционирование:</strong> {{objective.functionalAssessment.socialFunctioning}}</p><p><strong>Факторы риска:</strong> {{objective.riskFactors}}</p><p><strong>Доступные ресурсы:</strong> {{objective.availableResources}}</p><h3>A - ОЦЕНКА (ДИАГНОЗ)</h3><p><strong>Основная социальная проблема/диагноз:</strong> {{assessment.primarySocialDiagnosis}}</p><p><strong>Описание основной проблемы:</strong> {{assessment.primaryDiagnosisDescription}}</p><p><strong>Степень тяжести:</strong> {{assessment.severity}}</p><p><strong>Приоритетные потребности:</strong> {{assessment.priorityNeeds}}</p><p><strong>Уровень социального риска:</strong> {{assessment.riskLevel}}</p><h3>P - ПЛАН РАБОТЫ</h3><p><strong>План социального вмешательства:</strong> {{plan.interventionPlan}}</p><p><strong>Предоставляемые услуги:</strong> {{plan.servicesProvided}}</p><p><strong>Направления в другие службы:</strong> {{plan.referrals}}</p><p><strong>План поддержки:</strong> {{plan.supportPlan}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "SOCIAL_INITIAL",
            Title = "Первичный осмотр социального работника",
            Description = "Первичный осмотр социального работника. Соответствует федеральным стандартам РФ.",
            Specialty = AssessmentSpecialty.SocialWorker,
            VisitStage = VisitStage.Initial,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 200
        };
    }

    private DocTemplate CreateSocialWorkerFollowUpTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (динамика)", properties = new { situationChanges = new { type = "string", title = "Изменения в социальной ситуации", defaultProperty = "" }, currentComplaints = new { type = "string", title = "Текущие проблемы/жалобы", defaultProperty = "" }, livingConditionsChanges = new { type = "string", title = "Изменения в условиях проживания", defaultProperty = "" }, financialSituationChanges = new { type = "string", title = "Изменения в материальном положении", defaultProperty = "" }, familySituationChanges = new { type = "string", title = "Изменения в семейной ситуации", defaultProperty = "" } } },
                objective = new { type = "object", title = "O - Объективные данные (динамика)", properties = new { supportProvided = new { type = "string", title = "Оказанная поддержка (услуги, консультации, помощь)", defaultProperty = "" }, needsAssessmentCurrent = new { type = "string", title = "Оценка потребностей (текущая)", defaultProperty = "" }, functionalAssessmentCurrent = new { type = "string", title = "Функциональная оценка (текущая)", defaultProperty = "" }, riskFactorsCurrent = new { type = "string", title = "Факторы риска (текущие)", defaultProperty = "" }, servicesUtilized = new { type = "string", title = "Использованные услуги/ресурсы", defaultProperty = "" } } },
                assessment = new { type = "object", title = "A - Оценка (динамика)", properties = new { interventionEffectiveness = new { type = "string", title = "Эффективность вмешательства", enumValues = new[] { "положительная", "частичная", "отсутствует", "отрицательная" }, defaultProperty = "частичная" }, situationImprovement = new { type = "string", title = "Улучшение социальной ситуации", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, functionalImprovement = new { type = "string", title = "Функциональное улучшение", enumValues = new[] { "значительное", "умеренное", "незначительное", "нет", "ухудшение" }, defaultProperty = "умеренное" }, primarySocialDiagnosis = new { type = "string", title = "Основная социальная проблема", defaultProperty = "" }, riskLevelCurrent = new { type = "string", title = "Уровень социального риска (текущий)", enumValues = new[] { "низкий", "средний", "высокий", "очень высокий" }, defaultProperty = "средний" } } },
                plan = new { type = "object", title = "P - План работы (коррекция)", properties = new { interventionPlanAdjustment = new { type = "string", title = "Коррекция плана социального вмешательства", defaultProperty = "" }, servicesAdjustment = new { type = "string", title = "Коррекция предоставляемых услуг", defaultProperty = "" }, supportPlanAdjustment = new { type = "string", title = "Коррекция плана поддержки", defaultProperty = "" }, followUp = new { type = "string", title = "План дальнейшего наблюдения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment" }
        };

        var printTemplate = @"<h2>ПОВТОРНЫЙ ОСМОТР СОЦИАЛЬНОГО РАБОТНИКА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Изменения в социальной ситуации:</strong> {{subjective.situationChanges}}</p><p><strong>Текущие проблемы/жалобы:</strong> {{subjective.currentComplaints}}</p><p><strong>Изменения в условиях проживания:</strong> {{subjective.livingConditionsChanges}}</p><p><strong>Изменения в материальном положении:</strong> {{subjective.financialSituationChanges}}</p><p><strong>Изменения в семейной ситуации:</strong> {{subjective.familySituationChanges}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (динамика)</h3><p><strong>Оказанная поддержка:</strong> {{objective.supportProvided}}</p><p><strong>Оценка потребностей (текущая):</strong> {{objective.needsAssessmentCurrent}}</p><p><strong>Функциональная оценка (текущая):</strong> {{objective.functionalAssessmentCurrent}}</p><p><strong>Факторы риска (текущие):</strong> {{objective.riskFactorsCurrent}}</p><p><strong>Использованные услуги/ресурсы:</strong> {{objective.servicesUtilized}}</p><h3>A - ОЦЕНКА (динамика)</h3><p><strong>Эффективность вмешательства:</strong> {{assessment.interventionEffectiveness}}</p><p><strong>Улучшение социальной ситуации:</strong> {{assessment.situationImprovement}}</p><p><strong>Функциональное улучшение:</strong> {{assessment.functionalImprovement}}</p><p><strong>Основная социальная проблема:</strong> {{assessment.primarySocialDiagnosis}}</p><p><strong>Уровень социального риска (текущий):</strong> {{assessment.riskLevelCurrent}}</p><h3>P - ПЛАН РАБОТЫ (коррекция)</h3><p><strong>Коррекция плана социального вмешательства:</strong> {{plan.interventionPlanAdjustment}}</p><p><strong>Коррекция предоставляемых услуг:</strong> {{plan.servicesAdjustment}}</p><p><strong>Коррекция плана поддержки:</strong> {{plan.supportPlanAdjustment}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUp}}</p>";

        return new DocTemplate
        {
            Code = "SOCIAL_FOLLOWUP",
            Title = "Повторный осмотр социального работника",
            Description = "Повторный осмотр социального работника.",
            Specialty = AssessmentSpecialty.SocialWorker,
            VisitStage = VisitStage.FollowUp,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 201
        };
    }

    private DocTemplate CreateSocialWorkerDischargeTemplate()
    {
        var schema = new
        {
            type = "object",
            properties = new
            {
                subjective = new { type = "object", title = "S - Субъективные данные (итоговые)", properties = new { finalSituation = new { type = "string", title = "Итоговая социальная ситуация", defaultProperty = "" }, treatmentCourse = new { type = "string", title = "Переносимость работы, удовлетворенность услугами", defaultProperty = "" }, patientSatisfaction = new { type = "string", title = "Удовлетворенность пациента работой", enumValues = new[] { "высокая", "средняя", "низкая" }, defaultProperty = "средняя" } } },
                objective = new { type = "object", title = "O - Объективные данные (итоговые)", properties = new { finalSocialStatus = new { type = "string", title = "Итоговый социальный статус", defaultProperty = "" }, finalLivingConditions = new { type = "string", title = "Итоговые условия проживания", defaultProperty = "" }, finalFinancialSituation = new { type = "string", title = "Итоговое материальное положение", defaultProperty = "" }, servicesProvidedTotal = new { type = "string", title = "Всего оказанных услуг за период", defaultProperty = "" }, functionalOutcome = new { type = "object", title = "Функциональный исход", properties = new { selfCareOutcome = new { type = "string", title = "Исход по самообслуживанию", enumValues = new[] { "улучшение", "стабилизация", "без изменений", "ухудшение" }, defaultProperty = "стабилизация" }, socialFunctioningOutcome = new { type = "string", title = "Исход по социальному функционированию", enumValues = new[] { "улучшение", "стабилизация", "без изменений", "ухудшение" }, defaultProperty = "стабилизация" }, functionalLevel = new { type = "string", title = "Уровень функционального восстановления", enumValues = new[] { "полное восстановление", "значительное улучшение", "умеренное улучшение", "стабилизация", "без изменений" }, defaultProperty = "умеренное улучшение" } } }, finalRiskLevel = new { type = "string", title = "Итоговый уровень социального риска", enumValues = new[] { "низкий", "средний", "высокий", "очень высокий" }, defaultProperty = "средний" } } },
                assessment = new { type = "object", title = "A - Оценка (итоговая)", properties = new { finalAssessment = new { type = "string", title = "Итоговая оценка социальной ситуации пациента", defaultProperty = "" }, achievedGoals = new { type = "string", title = "Достигнутые цели работы", defaultProperty = "" }, primarySocialDiagnosis = new { type = "string", title = "Основная социальная проблема (итоговая)", defaultProperty = "" }, finalSeverity = new { type = "string", title = "Итоговая степень тяжести", enumValues = new[] { "легкая", "средняя", "тяжелая", "крайне тяжелая" }, defaultProperty = "средняя" }, prognosis = new { type = "string", title = "Прогноз", enumValues = new[] { "благоприятный", "относительно благоприятный", "сомнительный", "неблагоприятный" }, defaultProperty = "относительно благоприятный" } } },
                plan = new { type = "object", title = "P - План работы (при выписке)", properties = new { dischargeRecommendations = new { type = "string", title = "Рекомендации при выписке (продолжение работы с социальными службами)", defaultProperty = "" }, ongoingSupport = new { type = "string", title = "Продолжающаяся поддержка (если требуется)", defaultProperty = "" }, referrals = new { type = "string", title = "Направления в другие службы (при необходимости)", defaultProperty = "" }, followUpPlan = new { type = "string", title = "План дальнейшего наблюдения (контрольные визиты, мониторинг)", defaultProperty = "" }, emergencyIndications = new { type = "string", title = "Показания для экстренного обращения", defaultProperty = "" } } }
            },
            required = new[] { "subjective", "objective", "assessment", "plan" }
        };

        var printTemplate = @"<h2>ЗАКЛЮЧИТЕЛЬНЫЙ ОСМОТР СОЦИАЛЬНОГО РАБОТНИКА</h2><p><em>Соответствует федеральным стандартам РФ, Приказ Минздрава РФ №1030н</em></p><h3>S - СУБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговая социальная ситуация:</strong> {{subjective.finalSituation}}</p><p><strong>Переносимость работы, удовлетворенность услугами:</strong> {{subjective.treatmentCourse}}</p><p><strong>Удовлетворенность пациента работой:</strong> {{subjective.patientSatisfaction}}</p><h3>O - ОБЪЕКТИВНЫЕ ДАННЫЕ (итоговые)</h3><p><strong>Итоговый социальный статус:</strong> {{objective.finalSocialStatus}}</p><p><strong>Итоговые условия проживания:</strong> {{objective.finalLivingConditions}}</p><p><strong>Итоговое материальное положение:</strong> {{objective.finalFinancialSituation}}</p><p><strong>Всего оказанных услуг за период:</strong> {{objective.servicesProvidedTotal}}</p><h4>Функциональный исход</h4><p><strong>Исход по самообслуживанию:</strong> {{objective.functionalOutcome.selfCareOutcome}}</p><p><strong>Исход по социальному функционированию:</strong> {{objective.functionalOutcome.socialFunctioningOutcome}}</p><p><strong>Уровень функционального восстановления:</strong> {{objective.functionalOutcome.functionalLevel}}</p><p><strong>Итоговый уровень социального риска:</strong> {{objective.finalRiskLevel}}</p><h3>A - ОЦЕНКА (итоговая)</h3><p><strong>Итоговая оценка социальной ситуации пациента:</strong> {{assessment.finalAssessment}}</p><p><strong>Достигнутые цели работы:</strong> {{assessment.achievedGoals}}</p><p><strong>Основная социальная проблема (итоговая):</strong> {{assessment.primarySocialDiagnosis}}</p><p><strong>Итоговая степень тяжести:</strong> {{assessment.finalSeverity}}</p><p><strong>Прогноз:</strong> {{assessment.prognosis}}</p><h3>P - ПЛАН РАБОТЫ (при выписке)</h3><p><strong>Рекомендации при выписке:</strong> {{plan.dischargeRecommendations}}</p><p><strong>Продолжающаяся поддержка:</strong> {{plan.ongoingSupport}}</p><p><strong>Направления в другие службы:</strong> {{plan.referrals}}</p><p><strong>План дальнейшего наблюдения:</strong> {{plan.followUpPlan}}</p><p><strong>Показания для экстренного обращения:</strong> {{plan.emergencyIndications}}</p>";

        return new DocTemplate
        {
            Code = "SOCIAL_DISCHARGE",
            Title = "Заключительный осмотр социального работника",
            Description = "Заключительный осмотр социального работника.",
            Specialty = AssessmentSpecialty.SocialWorker,
            VisitStage = VisitStage.Discharge,
            Schema = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true }),
            PrintTemplate = printTemplate,
            IsActive = true,
            DisplayOrder = 202
        };
    }

    #endregion
}

