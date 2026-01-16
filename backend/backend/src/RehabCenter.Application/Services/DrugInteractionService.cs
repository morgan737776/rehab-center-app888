using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для проверки взаимодействий лекарств
/// </summary>
public class DrugInteractionService : IDrugInteractionService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<DrugInteractionService> _logger;
    private readonly INotificationService? _notificationService;

    public DrugInteractionService(
        RehabCenterDbContext context,
        ILogger<DrugInteractionService> logger,
        INotificationService? notificationService = null)
    {
        _context = context;
        _logger = logger;
        _notificationService = notificationService;
    }

    public async Task<DrugInteractionCheckResultDto> CheckInteractionsAsync(
        Guid drugId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        // Получаем пациента для доступа к CurrentMedications (из ЕМК)
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);

        if (patient == null)
        {
            _logger.LogWarning("Patient {PatientId} not found", patientId);
            return new DrugInteractionCheckResultDto
            {
                HasInteractions = false,
                HasCriticalInteractions = false,
                CanPrescribeTogether = true
            };
        }

        // Получаем активные лекарства из Medications
        var patientMedications = await _context.Medications
            .Where(m => m.PatientId == patientId && m.IsActive && !m.IsDeleted)
            .Select(m => m.DrugId)
            .Where(d => d.HasValue)
            .Select(d => d!.Value)
            .ToListAsync(cancellationToken);

        // V3.0: Проверяем CurrentMedications из ЕМК (mock данные)
        // Парсим CurrentMedications как JSON или текст с названиями лекарств
        var emkMedications = ParseEMKMedications(patient.CurrentMedications);
        
        // Находим DrugId для лекарств из ЕМК по названию
        if (!string.IsNullOrEmpty(patient.CurrentMedications))
        {
            var emkDrugIds = await FindDrugIdsByNameAsync(emkMedications, cancellationToken);
            patientMedications.AddRange(emkDrugIds);
        }

        if (!patientMedications.Any())
        {
            return new DrugInteractionCheckResultDto
            {
                HasInteractions = false,
                HasCriticalInteractions = false,
                CanPrescribeTogether = true,
                RequiresMonitoring = false
            };
        }

        // Проверяем взаимодействия
        var interactions = await _context.DrugInteractions
            .Where(di => 
                (di.Drug1Id == drugId && patientMedications.Contains(di.Drug2Id)) ||
                (di.Drug2Id == drugId && patientMedications.Contains(di.Drug1Id)))
            .Include(di => di.Drug1)
            .Include(di => di.Drug2)
            .Where(di => !di.IsDeleted)
            .ToListAsync(cancellationToken);

        var hasCritical = interactions.Any(i => 
            i.SeverityLevel == "Critical" || 
            i.SeverityLevel == "Критическое");

        var canPrescribeTogether = !hasCritical && 
            interactions.All(i => i.CanBeTakenTogetherWithAdjustment);

        var requiresMonitoring = interactions.Any(i => i.RequiresMonitoring);

        var recommendations = GenerateRecommendations(interactions);

        return new DrugInteractionCheckResultDto
        {
            HasInteractions = interactions.Any(),
            HasCriticalInteractions = hasCritical,
            Interactions = interactions.Select(i => new DrugInteractionDto
            {
                Id = i.Id,
                Drug1Id = i.Drug1Id,
                Drug1Name = i.Drug1?.Name ?? "Неизвестно",
                Drug2Id = i.Drug2Id,
                Drug2Name = i.Drug2?.Name ?? "Неизвестно",
                SeverityLevel = i.SeverityLevel,
                Description = i.Description ?? string.Empty,
                ClinicalSignificance = i.ClinicalSignificance,
                Recommendations = i.Recommendations,
                RequiresMonitoring = i.RequiresMonitoring,
                CanPrescribeTogether = i.CanBeTakenTogetherWithAdjustment
            }).ToList(),
            Recommendations = recommendations,
            CanPrescribeTogether = canPrescribeTogether,
            RequiresMonitoring = requiresMonitoring
        };
    }

    public async Task<DrugInteractionCheckResultDto> CheckMultipleDrugsInteractionsAsync(
        List<Guid> drugIds,
        CancellationToken cancellationToken = default)
    {
        if (drugIds.Count < 2)
        {
            return new DrugInteractionCheckResultDto
            {
                HasInteractions = false,
                CanPrescribeTogether = true
            };
        }

        var interactions = new List<DrugInteractionDto>();

        // Проверяем все пары лекарств
        for (int i = 0; i < drugIds.Count; i++)
        {
            for (int j = i + 1; j < drugIds.Count; j++)
            {
                var drug1Id = drugIds[i];
                var drug2Id = drugIds[j];

                var foundInteractions = await _context.DrugInteractions
                    .Where(di =>
                        (di.Drug1Id == drug1Id && di.Drug2Id == drug2Id) ||
                        (di.Drug1Id == drug2Id && di.Drug2Id == drug1Id))
                    .Include(di => di.Drug1)
                    .Include(di => di.Drug2)
                    .Where(di => !di.IsDeleted)
                    .ToListAsync(cancellationToken);

                interactions.AddRange(foundInteractions.Select(i => new DrugInteractionDto
                {
                    Id = i.Id,
                    Drug1Id = i.Drug1Id,
                    Drug1Name = i.Drug1?.Name ?? "Неизвестно",
                    Drug2Id = i.Drug2Id,
                    Drug2Name = i.Drug2?.Name ?? "Неизвестно",
                    SeverityLevel = i.SeverityLevel,
                    Description = i.Description ?? string.Empty,
                    ClinicalSignificance = i.ClinicalSignificance,
                    Recommendations = i.Recommendations,
                    RequiresMonitoring = i.RequiresMonitoring,
                    CanPrescribeTogether = i.CanBeTakenTogetherWithAdjustment
                }));
            }
        }

        var hasCritical = interactions.Any(i => 
            i.SeverityLevel == "Critical" || 
            i.SeverityLevel == "Критическое");

        return new DrugInteractionCheckResultDto
        {
            HasInteractions = interactions.Any(),
            HasCriticalInteractions = hasCritical,
            Interactions = interactions,
            CanPrescribeTogether = !hasCritical && 
                interactions.All(i => i.CanPrescribeTogether),
            RequiresMonitoring = interactions.Any(i => i.RequiresMonitoring),
            Recommendations = GenerateRecommendationsFromDtos(interactions)
        };
    }

    public async Task<MedicationRecommendationDto> GetMedicationRecommendationAsync(
        Guid drugId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var drug = await _context.Drugs
            .FirstOrDefaultAsync(d => d.Id == drugId && !d.IsDeleted, cancellationToken);

        if (drug == null)
            throw new KeyNotFoundException($"Препарат {drugId} не найден");

        var interactionCheck = await CheckInteractionsAsync(drugId, patientId, cancellationToken);

        var warnings = new List<string>();

        if (interactionCheck.HasCriticalInteractions)
        {
            warnings.Add("КРИТИЧЕСКОЕ ВЗАИМОДЕЙСТВИЕ! Назначение не рекомендуется.");
        }

        if (interactionCheck.RequiresMonitoring)
        {
            warnings.Add("Требуется мониторинг при совместном применении.");
        }

        if (drug.IsPrescriptionRequired && !drug.IsPrescriptionRequired)
        {
            warnings.Add("Препарат требует рецепта.");
        }

        return new MedicationRecommendationDto
        {
            DrugId = drugId,
            DrugName = drug.Name,
            IsSafeToPrescribe = interactionCheck.CanPrescribeTogether && 
                !interactionCheck.HasCriticalInteractions,
            Interactions = interactionCheck.Interactions,
            Recommendation = interactionCheck.Recommendations,
            Warnings = warnings
        };
    }

    public async Task<List<DrugInteractionDto>> CheckInteractionsForNewOrderAsync(
        Guid drugId,
        Guid encounterId,
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        var result = await CheckInteractionsAsync(drugId, patientId, cancellationToken);
        
        // МОДУЛЬ 4: Создание QualityIncident и уведомлений при критических взаимодействиях
        if (result.HasCriticalInteractions)
        {
            await HandleCriticalInteractionsAsync(
                drugId,
                encounterId,
                patientId,
                result.Interactions,
                cancellationToken);
        }
        
        return result.Interactions;
    }

    public async Task<List<DrugInteractionDto>> GetDrugInteractionsAsync(
        Guid drugId,
        CancellationToken cancellationToken = default)
    {
        var interactions = await _context.DrugInteractions
            .Include(i => i.Drug1)
            .Include(i => i.Drug2)
            .Where(i => (i.Drug1Id == drugId || i.Drug2Id == drugId) && !i.IsDeleted)
            .ToListAsync(cancellationToken);

        return interactions.Select(i => new DrugInteractionDto
        {
            Id = i.Id,
            Drug1Id = i.Drug1Id,
            Drug1Name = i.Drug1?.Name ?? "Неизвестно",
            Drug2Id = i.Drug2Id,
            Drug2Name = i.Drug2?.Name ?? "Неизвестно",
            SeverityLevel = i.SeverityLevel,
            Description = i.Description ?? string.Empty,
            ClinicalSignificance = i.ClinicalSignificance,
            Recommendations = i.Recommendations,
            RequiresMonitoring = i.RequiresMonitoring,
            CanPrescribeTogether = i.CanBeTakenTogetherWithAdjustment
        }).ToList();
    }

    private string GenerateRecommendations(List<DrugInteraction> interactions)
    {
        if (!interactions.Any())
            return "Взаимодействий не обнаружено. Препарат можно назначать.";

        var recommendations = new List<string>();

        foreach (var interaction in interactions.OrderByDescending(i => 
            i.SeverityLevel == "Critical" || i.SeverityLevel == "Критическое" ? 1 : 0))
        {
            if (!string.IsNullOrEmpty(interaction.Recommendations))
            {
                recommendations.Add($"{interaction.Drug1?.Name} + {interaction.Drug2?.Name}: {interaction.Recommendations}");
            }
            else
            {
                recommendations.Add($"{interaction.Drug1?.Name} + {interaction.Drug2?.Name}: {interaction.Description}");
            }
        }

        return string.Join("\n", recommendations);
    }

    private string GenerateRecommendationsFromDtos(List<DrugInteractionDto> interactions)
    {
        if (!interactions.Any())
            return "Взаимодействий не обнаружено.";

        var recommendations = new List<string>();

        foreach (var interaction in interactions.OrderByDescending(i => 
            i.SeverityLevel == "Critical" || i.SeverityLevel == "Критическое" ? 1 : 0))
        {
            if (!string.IsNullOrEmpty(interaction.Recommendations))
            {
                recommendations.Add($"{interaction.Drug1Name} + {interaction.Drug2Name}: {interaction.Recommendations}");
            }
            else
            {
                recommendations.Add($"{interaction.Drug1Name} + {interaction.Drug2Name}: {interaction.Description}");
            }
        }

        return string.Join("\n", recommendations);
    }

    /// <summary>
    /// МОДУЛЬ 4: Обработка критических взаимодействий - создание QualityIncident и уведомлений
    /// </summary>
    private async Task HandleCriticalInteractionsAsync(
        Guid drugId,
        Guid encounterId,
        Guid patientId,
        List<DrugInteractionDto> criticalInteractions,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Получаем информацию о пациенте, encounter и препарате
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);
            
            var encounter = await _context.Encounters
                .Include(e => e.Staff)
                .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);
            
            var drug = await _context.Drugs
                .FirstOrDefaultAsync(d => d.Id == drugId && !d.IsDeleted, cancellationToken);

            if (patient == null || encounter == null || drug == null)
            {
                _logger.LogWarning(
                    "Не удалось создать QualityIncident для критического взаимодействия: " +
                    "PatientId={PatientId}, EncounterId={EncounterId}, DrugId={DrugId}",
                    patientId, encounterId, drugId);
                return;
            }

            // Формируем описание инцидента
            var interactionDescriptions = string.Join("; ", criticalInteractions.Select(i =>
                $"{i.Drug1Name} + {i.Drug2Name}: {i.Description}"));

            var incidentDescription = 
                $"Обнаружено критическое лекарственное взаимодействие при попытке назначения препарата {drug.Name} " +
                $"пациенту {patient.LastName} {patient.FirstName} {patient.MiddleName}. " +
                $"Взаимодействия: {interactionDescriptions}";

            // Генерируем номер инцидента
            var incidentNumber = await GenerateIncidentNumberAsync(cancellationToken);

            // Получаем AppointmentId из Encounter, если есть
            var appointmentId = await _context.Appointments
                .Where(a => a.PatientId == patientId && !a.IsDeleted)
                .OrderByDescending(a => a.ScheduledDateTime)
                .Select(a => (Guid?)a.Id)
                .FirstOrDefaultAsync(cancellationToken);

            // Создаем QualityIncident
            var incident = new QualityIncident
            {
                IncidentNumber = incidentNumber,
                Type = "Ошибка в лечении",
                Title = $"Критическое лекарственное взаимодействие: {drug.Name}",
                Description = incidentDescription,
                Severity = "Critical",
                PatientId = patientId,
                AppointmentId = appointmentId, // Используем AppointmentId вместо EncounterId
                StaffId = encounter.StaffId,
                IncidentDate = DateTime.UtcNow,
                DetectedAt = DateTime.UtcNow,
                RegisteredByStaffId = encounter.StaffId ?? Guid.Empty, // Используем ID врача из encounter
                Status = "New",
                Category = "Лекарственные взаимодействия",
                RootCause = "Попытка назначения препарата с критическим взаимодействием",
                CorrectiveAction = "Требуется пересмотр назначения и выбор альтернативного препарата"
            };

            _context.QualityIncidents.Add(incident);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogWarning(
                "Создан QualityIncident {IncidentId} для критического лекарственного взаимодействия. " +
                "PatientId={PatientId}, EncounterId={EncounterId}, DrugId={DrugId}",
                incident.Id, patientId, encounterId, drugId);

            // Отправляем уведомление лечащему врачу
            if (encounter.StaffId.HasValue && _notificationService != null)
            {
                await NotifyAttendingPhysicianAsync(
                    encounter.StaffId.Value,
                    patient,
                    drug,
                    criticalInteractions,
                    incident,
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Ошибка при обработке критического взаимодействия. " +
                "PatientId={PatientId}, EncounterId={EncounterId}, DrugId={DrugId}",
                patientId, encounterId, drugId);
        }
    }

    /// <summary>
    /// Генерация номера инцидента
    /// </summary>
    private async Task<string> GenerateIncidentNumberAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var year = today.Year;
        var month = today.Month.ToString("D2");

        // Получаем последний номер инцидента за сегодня
        var lastIncident = await _context.QualityIncidents
            .Where(i => i.IncidentNumber.StartsWith($"QI-{year}{month}-") && !i.IsDeleted)
            .OrderByDescending(i => i.IncidentNumber)
            .FirstOrDefaultAsync(cancellationToken);

        int nextNumber = 1;
        if (lastIncident != null)
        {
            var parts = lastIncident.IncidentNumber.Split('-');
            if (parts.Length == 3 && int.TryParse(parts[2], out var lastNumber))
            {
                nextNumber = lastNumber + 1;
            }
        }

        return $"QI-{year}{month}-{nextNumber:D4}";
    }

    /// <summary>
    /// V3.0: Парсинг лекарств из CurrentMedications (ЕМК данные)
    /// Поддерживает форматы: "Варфарин, Аспирин" или JSON массив
    /// </summary>
    private List<string> ParseEMKMedications(string? currentMedications)
    {
        if (string.IsNullOrWhiteSpace(currentMedications))
            return new List<string>();

        try
        {
            // Пытаемся распарсить как JSON
            var jsonDoc = System.Text.Json.JsonDocument.Parse(currentMedications);
            if (jsonDoc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                return jsonDoc.RootElement.EnumerateArray()
                    .Select(e => e.GetString() ?? string.Empty)
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();
            }
        }
        catch
        {
            // Не JSON, парсим как разделенный список
        }

        // Парсим как разделенный список (запятая, точка с запятой, новая строка)
        return currentMedications
            .Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(m => m.Trim())
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .ToList();
    }

    /// <summary>
    /// V3.0: Поиск DrugId по названиям лекарств (нечеткий поиск)
    /// </summary>
    private async Task<List<Guid>> FindDrugIdsByNameAsync(
        List<string> medicationNames,
        CancellationToken cancellationToken)
    {
        if (!medicationNames.Any())
            return new List<Guid>();

        var drugIds = new List<Guid>();

        foreach (var medName in medicationNames)
        {
            // Точное совпадение
            var exactMatch = await _context.Drugs
                .Where(d => d.Name.ToLower() == medName.ToLower() && d.IsActive && !d.IsDeleted)
                .Select(d => d.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (exactMatch != Guid.Empty)
            {
                drugIds.Add(exactMatch);
                continue;
            }

            // Нечеткий поиск (содержит название)
            var fuzzyMatch = await _context.Drugs
                .Where(d => d.Name.ToLower().Contains(medName.ToLower()) && d.IsActive && !d.IsDeleted)
                .Select(d => d.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (fuzzyMatch != Guid.Empty)
            {
                drugIds.Add(fuzzyMatch);
            }
        }

        return drugIds.Distinct().ToList();
    }

    /// <summary>
    /// Уведомление лечащего врача о критическом взаимодействии
    /// </summary>
    private async Task NotifyAttendingPhysicianAsync(
        Guid staffId,
        Patient patient,
        Drug drug,
        List<DrugInteractionDto> criticalInteractions,
        QualityIncident incident,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var staff = await _context.Staff
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.Id == staffId && !s.IsDeleted, cancellationToken);

            if (staff?.User?.Email == null)
            {
                _logger.LogWarning(
                    "Не удалось отправить уведомление врачу {StaffId}: email не найден",
                    staffId);
                return;
            }

            var interactionList = string.Join("\n", criticalInteractions.Select((i, idx) =>
                $"{idx + 1}. {i.Drug1Name} + {i.Drug2Name}\n" +
                $"   Описание: {i.Description}\n" +
                $"   Рекомендации: {i.Recommendations ?? "Требуется консультация"}"));

            var emailSubject = $"⚠️ КРИТИЧЕСКОЕ ВЗАИМОДЕЙСТВИЕ ЛЕКАРСТВ - {incident.IncidentNumber}";
            var emailBody = $@"
<h2>Обнаружено критическое лекарственное взаимодействие</h2>

<p><strong>Пациент:</strong> {patient.LastName} {patient.FirstName} {patient.MiddleName}</p>
<p><strong>Препарат:</strong> {drug.Name}</p>
<p><strong>Номер инцидента:</strong> {incident.IncidentNumber}</p>
<p><strong>Дата обнаружения:</strong> {incident.DetectedAt:dd.MM.yyyy HH:mm}</p>

<h3>Критические взаимодействия:</h3>
<pre>{interactionList}</pre>

<h3>Рекомендации:</h3>
<p>Требуется немедленный пересмотр назначения. Пожалуйста, выберите альтернативный препарат или проконсультируйтесь с клиническим фармакологом.</p>

<p><strong>Действия:</strong></p>
<ul>
    <li>Пересмотреть назначение препарата</li>
    <li>Выбрать альтернативный препарат без взаимодействий</li>
    <li>При необходимости проконсультироваться с клиническим фармакологом</li>
    <li>Обновить статус инцидента после принятия решения</li>
</ul>

<p>С уважением,<br>Система RehabCenter</p>
";

            await _notificationService!.SendEmailAsync(
                staff.User.Email,
                emailSubject,
                emailBody,
                isHtml: true);

            _logger.LogInformation(
                "Уведомление о критическом взаимодействии отправлено врачу {StaffId} ({Email})",
                staffId, staff.User.Email);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Ошибка при отправке уведомления врачу {StaffId} о критическом взаимодействии",
                staffId);
        }
    }
}
