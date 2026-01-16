using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы со шкалами реабилитации
/// V4.0: Structured Data Capture для шкал (Barthel, Rankin, Rivermead, FIM, и т.д.)
/// </summary>
public class ScalesService : IScalesService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ScalesService> _logger;

    public ScalesService(
        RehabCenterDbContext context,
        ILogger<ScalesService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ScaleScoreResult> CalculateScoreAsync(
        string scaleType,
        Dictionary<string, object> answers,
        CancellationToken cancellationToken = default)
    {
        return scaleType.ToUpperInvariant() switch
        {
            "BARTHEL" => CalculateBarthelScore(answers),
            "RANKIN" => CalculateRankinScore(answers),
            "RIVERMEAD" => CalculateRivermeadScore(answers),
            "FIM" => CalculateFIMScore(answers),
            _ => throw new ArgumentException($"Unknown scale type: {scaleType}", nameof(scaleType))
        };
    }

    public async Task<RehabScaleAssessmentDto> SaveAssessmentAsync(
        Guid encounterId,
        string scaleType,
        Dictionary<string, object> answers,
        Guid assessorId,
        DateTime? assessmentDate = null,
        string? comments = null,
        CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new ArgumentException($"Encounter {encounterId} not found", nameof(encounterId));

        // Рассчитываем балл
        var scoreResult = await CalculateScoreAsync(scaleType, answers, cancellationToken);

        // Находим предыдущую оценку для отслеживания динамики
        var previousAssessment = await _context.RehabScaleAssessments
            .Where(a => !a.IsDeleted &&
                       a.Encounter.PatientId == encounter.PatientId &&
                       a.ScaleType == scaleType &&
                       a.AssessmentDate < (assessmentDate ?? DateTime.UtcNow))
            .OrderByDescending(a => a.AssessmentDate)
            .FirstOrDefaultAsync(cancellationToken);

        var assessment = new RehabScaleAssessment
        {
            EncounterId = encounterId,
            ScaleType = scaleType,
            TotalScore = scoreResult.TotalScore,
            MaxScore = scoreResult.MaxScore,
            Details = JsonSerializer.Serialize(answers),
            Interpretation = scoreResult.Interpretation,
            AssessmentDate = assessmentDate ?? DateTime.UtcNow,
            AssessorId = assessorId,
            Comments = comments,
            PreviousAssessmentId = previousAssessment?.Id,
            ScoreChange = previousAssessment != null
                ? scoreResult.TotalScore - previousAssessment.TotalScore
                : null
        };

        _context.RehabScaleAssessments.Add(assessment);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Saved {ScaleType} assessment with score {Score} for Encounter {EncounterId}",
            scaleType, scoreResult.TotalScore, encounterId);

        return await MapToDtoAsync(assessment, cancellationToken);
    }

    public async Task<List<RehabScaleAssessmentDto>> GetAssessmentHistoryAsync(
        Guid patientId,
        string? scaleType = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.RehabScaleAssessments
            .Include(a => a.Encounter)
            .Include(a => a.Assessor)
            .Where(a => !a.IsDeleted && a.Encounter.PatientId == patientId);

        if (!string.IsNullOrEmpty(scaleType))
            query = query.Where(a => a.ScaleType == scaleType);

        if (startDate.HasValue)
            query = query.Where(a => a.AssessmentDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.AssessmentDate <= endDate.Value);

        var assessments = await query
            .OrderByDescending(a => a.AssessmentDate)
            .ToListAsync(cancellationToken);

        var result = new List<RehabScaleAssessmentDto>();
        foreach (var assessment in assessments)
        {
            result.Add(await MapToDtoAsync(assessment, cancellationToken));
        }

        return result;
    }

    public async Task<RehabScaleAssessmentDto?> GetLatestAssessmentAsync(
        Guid encounterId,
        string scaleType,
        CancellationToken cancellationToken = default)
    {
        var assessment = await _context.RehabScaleAssessments
            .Include(a => a.Assessor)
            .Where(a => !a.IsDeleted &&
                       a.EncounterId == encounterId &&
                       a.ScaleType == scaleType)
            .OrderByDescending(a => a.AssessmentDate)
            .FirstOrDefaultAsync(cancellationToken);

        return assessment != null
            ? await MapToDtoAsync(assessment, cancellationToken)
            : null;
    }

    #region Private Methods - Score Calculations

    private ScaleScoreResult CalculateBarthelScore(Dictionary<string, object> answers)
    {
        // Индекс Бартела: 0-100 баллов
        // Категории: feeding, bathing, grooming, dressing, bowels, bladder, toilet, transfers, mobility, stairs
        var maxScore = 100;
        var totalScore = 0;

        var details = new Dictionary<string, object>();

        foreach (var (key, value) in answers)
        {
            if (int.TryParse(value.ToString(), out var score))
            {
                totalScore += score;
                details[key] = score;
            }
        }

        var interpretation = totalScore switch
        {
            >= 90 => "Независимость",
            >= 60 => "Легкая зависимость",
            >= 40 => "Умеренная зависимость",
            >= 20 => "Тяжелая зависимость",
            _ => "Полная зависимость"
        };

        return new ScaleScoreResult
        {
            TotalScore = totalScore,
            MaxScore = maxScore,
            Interpretation = interpretation,
            Details = details
        };
    }

    private ScaleScoreResult CalculateRankinScore(Dictionary<string, object> answers)
    {
        // Модифицированная шкала Рэнкина: 0-6 баллов
        var maxScore = 6;
        var totalScore = 0;

        if (answers.TryGetValue("score", out var scoreValue) &&
            int.TryParse(scoreValue.ToString(), out var score))
        {
            totalScore = score;
        }

        var interpretation = totalScore switch
        {
            0 => "Нет симптомов",
            1 => "Нет значительной инвалидности",
            2 => "Легкая инвалидность",
            3 => "Умеренная инвалидность",
            4 => "Умеренно-тяжелая инвалидность",
            5 => "Тяжелая инвалидность",
            6 => "Смерть",
            _ => "Не определено"
        };

        return new ScaleScoreResult
        {
            TotalScore = totalScore,
            MaxScore = maxScore,
            Interpretation = interpretation,
            Details = answers
        };
    }

    private ScaleScoreResult CalculateRivermeadScore(Dictionary<string, object> answers)
    {
        // Rivermead Mobility Index: 0-15 баллов
        var maxScore = 15;
        var totalScore = 0;

        foreach (var (key, value) in answers)
        {
            if (int.TryParse(value.ToString(), out var score))
            {
                totalScore += score;
            }
        }

        var interpretation = totalScore switch
        {
            >= 13 => "Хорошая мобильность",
            >= 10 => "Умеренная мобильность",
            >= 5 => "Ограниченная мобильность",
            _ => "Тяжелые ограничения мобильности"
        };

        return new ScaleScoreResult
        {
            TotalScore = totalScore,
            MaxScore = maxScore,
            Interpretation = interpretation,
            Details = answers
        };
    }

    private ScaleScoreResult CalculateFIMScore(Dictionary<string, object> answers)
    {
        // Functional Independence Measure: 18-126 баллов
        var maxScore = 126;
        var totalScore = 0;

        foreach (var (key, value) in answers)
        {
            if (int.TryParse(value.ToString(), out var score))
            {
                totalScore += score;
            }
        }

        var interpretation = totalScore switch
        {
            >= 108 => "Независимость",
            >= 90 => "Минимальная помощь",
            >= 72 => "Умеренная помощь",
            >= 54 => "Максимальная помощь",
            _ => "Полная зависимость"
        };

        return new ScaleScoreResult
        {
            TotalScore = totalScore,
            MaxScore = maxScore,
            Interpretation = interpretation,
            Details = answers
        };
    }

    #endregion

    private async Task<RehabScaleAssessmentDto> MapToDtoAsync(
        RehabScaleAssessment assessment,
        CancellationToken cancellationToken)
    {
        var detailsObj = JsonSerializer.Deserialize<Dictionary<string, object>>(assessment.Details)
            ?? new Dictionary<string, object>();

        return new RehabScaleAssessmentDto
        {
            Id = assessment.Id,
            EncounterId = assessment.EncounterId,
            ScaleType = assessment.ScaleType,
            TotalScore = assessment.TotalScore,
            MaxScore = assessment.MaxScore,
            Details = detailsObj,
            Interpretation = assessment.Interpretation,
            AssessmentDate = assessment.AssessmentDate,
            AssessorId = assessment.AssessorId,
            AssessorName = assessment.Assessor?.LastName + " " + assessment.Assessor?.FirstName,
            Comments = assessment.Comments,
            PreviousAssessmentId = assessment.PreviousAssessmentId,
            ScoreChange = assessment.ScoreChange,
            CreatedAt = assessment.CreatedAt
        };
    }
}







