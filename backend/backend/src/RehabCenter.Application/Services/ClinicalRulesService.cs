using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для проверки клинических правил (Clinical Rules Engine - Lite)
/// Обеспечивает контроль качества документации
/// </summary>
public class ClinicalRulesService : IClinicalRulesService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ClinicalRulesService> _logger;

    public ClinicalRulesService(
        RehabCenterDbContext context,
        ILogger<ClinicalRulesService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Проверить клинические правила для документа перед подписанием
    /// </summary>
    public async Task<List<ClinicalRuleWarningDto>> ValidateDocumentAsync(ClinicalDocument document, CancellationToken cancellationToken = default)
    {
        var warnings = new List<ClinicalRuleWarningDto>();

        try
        {
            // Получаем Encounter для доступа к PatientId
            var encounter = await _context.Encounters
                .Include(e => e.Patient)
                .FirstOrDefaultAsync(e => e.Id == document.EncounterId && !e.IsDeleted, cancellationToken);

            if (encounter == null)
            {
                _logger.LogWarning("Encounter {EncounterId} not found for document {DocumentId}", document.EncounterId, document.Id);
                return warnings;
            }

            // Правило 1: Проверка NIHSS для инсульта
            var strokeWarning = await CheckStrokeNIHSSRuleAsync(document, encounter, cancellationToken);
            if (strokeWarning != null)
                warnings.Add(strokeWarning);

            // Правило 2: Проверка МНО для Варфарина
            var warfarinWarning = await CheckWarfarinINRRuleAsync(document, encounter, cancellationToken);
            if (warfarinWarning != null)
                warnings.Add(warfarinWarning);

            if (warnings.Any())
            {
                _logger.LogInformation(
                    "Clinical rules validation for Document {DocumentId} found {Count} warnings",
                    document.Id, warnings.Count);
            }

            return warnings;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating clinical rules for document {DocumentId}", document.Id);
            // Не прерываем процесс подписания при ошибке валидации правил
            return warnings;
        }
    }

    /// <summary>
    /// Правило 1: Если диагноз содержит "I63" (Инсульт) → Проверить наличие оценки по шкале NIHSS
    /// </summary>
    private async Task<ClinicalRuleWarningDto?> CheckStrokeNIHSSRuleAsync(
        ClinicalDocument document,
        Encounter encounter,
        CancellationToken cancellationToken)
    {
        // Проверяем, есть ли в диагнозе код I63 (Инсульт)
        var hasStrokeDiagnosis = !string.IsNullOrEmpty(document.PrimaryDiagnosisICD10) &&
                                 document.PrimaryDiagnosisICD10.Contains("I63", StringComparison.OrdinalIgnoreCase);

        // Также проверяем описание диагноза
        var hasStrokeDescription = !string.IsNullOrEmpty(document.PrimaryDiagnosisDescription) &&
                                   (document.PrimaryDiagnosisDescription.Contains("инсульт", StringComparison.OrdinalIgnoreCase) ||
                                    document.PrimaryDiagnosisDescription.Contains("stroke", StringComparison.OrdinalIgnoreCase));

        if (!hasStrokeDiagnosis && !hasStrokeDescription)
            return null; // Не инсульт, правило не применяется

        // Ищем оценку по шкале NIHSS для этого Encounter или для этого пациента
        var nihssAssessment = await _context.RehabScaleAssessments
            .AsNoTracking()
            .Include(a => a.Encounter)
            .Where(a => !a.IsDeleted
                && a.ScaleType.Equals("NIHSS", StringComparison.OrdinalIgnoreCase)
                && (a.EncounterId == encounter.Id || a.Encounter.PatientId == encounter.PatientId)
                && a.AssessmentDate <= document.ExaminationDate.AddDays(1)) // Оценка должна быть в пределах 1 дня от осмотра
            .OrderByDescending(a => a.AssessmentDate)
            .FirstOrDefaultAsync(cancellationToken);

        if (nihssAssessment == null)
        {
            return new ClinicalRuleWarningDto
            {
                RuleCode = "STROKE_NIHSS_REQUIRED",
                RuleName = "Обязательная оценка NIHSS при инсульте",
                Severity = "Warning",
                Message = "При диагнозе инсульта (I63) требуется оценка по шкале NIHSS.",
                Recommendation = "Пожалуйста, проведите оценку по шкале NIHSS перед подписанием документа."
            };
        }

        return null; // Правило выполнено
    }

    /// <summary>
    /// Правило 2: Если назначено лекарство "Варфарин" → Проверить наличие анализа "МНО" за последние 7 дней
    /// </summary>
    private async Task<ClinicalRuleWarningDto?> CheckWarfarinINRRuleAsync(
        ClinicalDocument document,
        Encounter encounter,
        CancellationToken cancellationToken)
    {
        // Ищем активные назначения Варфарина для этого пациента
        var warfarinOrders = await _context.ClinicalOrders
            .AsNoTracking()
            .Include(o => o.Drug)
            .Include(o => o.Encounter)
            .Where(o => !o.IsDeleted
                && o.Encounter.PatientId == encounter.PatientId
                && o.Status == Core.Enums.OrderStatus.Ordered
                && (o.EndDate == null || o.EndDate >= DateTime.UtcNow)
                && o.Drug != null
                && (o.Drug.Name.Contains("Варфарин", StringComparison.OrdinalIgnoreCase) ||
                    o.Drug.Name.Contains("Warfarin", StringComparison.OrdinalIgnoreCase) ||
                    o.Drug.InternationalName != null && o.Drug.InternationalName.Contains("Warfarin", StringComparison.OrdinalIgnoreCase) ||
                    o.Drug.TradeName != null && o.Drug.TradeName.Contains("Варфарин", StringComparison.OrdinalIgnoreCase)))
            .ToListAsync(cancellationToken);

        if (!warfarinOrders.Any())
            return null; // Варфарин не назначен, правило не применяется

        // Ищем анализ МНО (INR) за последние 7 дней
        var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
        var inrObservations = await _context.ClinicalObservations
            .AsNoTracking()
            .Include(o => o.Encounter)
            .Where(o => !o.IsDeleted
                && o.Encounter.PatientId == encounter.PatientId
                && o.Category == "Lab"
                && o.EffectiveDateTime >= sevenDaysAgo
                && (o.Code.Equals("INR", StringComparison.OrdinalIgnoreCase) ||
                    o.Code.Equals("МНО", StringComparison.OrdinalIgnoreCase) ||
                    o.DisplayName != null && (o.DisplayName.Contains("INR", StringComparison.OrdinalIgnoreCase) ||
                                             o.DisplayName.Contains("МНО", StringComparison.OrdinalIgnoreCase))))
            .OrderByDescending(o => o.EffectiveDateTime)
            .ToListAsync(cancellationToken);

        if (!inrObservations.Any())
        {
            return new ClinicalRuleWarningDto
            {
                RuleCode = "WARFARIN_INR_REQUIRED",
                RuleName = "Обязательный контроль МНО при приеме Варфарина",
                Severity = "Warning",
                Message = "Пациент принимает Варфарин, но анализ МНО (INR) не проводился за последние 7 дней.",
                Recommendation = "Рекомендуется провести анализ МНО перед подписанием документа для контроля эффективности и безопасности терапии."
            };
        }

        // Дополнительная проверка: если последний анализ МНО был более 7 дней назад, предупреждаем
        var lastInr = inrObservations.First();
        var daysSinceLastInr = (DateTime.UtcNow - lastInr.EffectiveDateTime).TotalDays;
        if (daysSinceLastInr > 7)
        {
            return new ClinicalRuleWarningDto
            {
                RuleCode = "WARFARIN_INR_OLD",
                RuleName = "Устаревший анализ МНО при приеме Варфарина",
                Severity = "Warning",
                Message = $"Последний анализ МНО был проведен {daysSinceLastInr:F0} дней назад. При приеме Варфарина рекомендуется регулярный контроль.",
                Recommendation = "Рекомендуется провести повторный анализ МНО для контроля эффективности терапии."
            };
        }

        return null; // Правило выполнено
    }
}

