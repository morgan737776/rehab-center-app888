using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Rehab;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для валидации нагрузки реабилитации
/// ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
/// </summary>
public class RehabLoadValidationService : IRehabLoadValidationService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabLoadValidationService> _logger;

    public RehabLoadValidationService(
        RehabCenterDbContext context,
        ILogger<RehabLoadValidationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<LoadValidationResult> ValidateDailyLoadAsync(
        Guid patientId,
        DateTime date,
        List<ProposedRehabSession> proposedSessions,
        CancellationToken cancellationToken = default)
    {
        var result = new LoadValidationResult
        {
            IsValid = true,
            Warnings = new List<string>(),
            Errors = new List<string>(),
        };

        // Получаем пациента и его ШРМ
        var patient = await _context.Patients
            .Include(p => p.RehabilitationCourses)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == patientId, cancellationToken);

        if (patient == null)
        {
            result.Errors.Add($"Patient {patientId} not found");
            result.IsValid = false;
            return result;
        }
        
        // Получаем RehabCycles для активных курсов
        var activeCourseIds = patient.RehabilitationCourses
            .Where(c => c.Status == Core.Enums.CourseStatus.Active)
            .Select(c => c.Id)
            .ToList();
        
        var rehabCycles = activeCourseIds.Any() 
            ? await _context.RehabCycles
                .Where(rc => activeCourseIds.Contains(rc.RehabilitationCourseId))
                .AsNoTracking()
                .ToListAsync(cancellationToken)
            : new List<RehabCycle>();

        if (patient == null)
        {
            result.Errors.Add($"Patient {patientId} not found");
            result.IsValid = false;
            return result;
        }

        // Получаем текущий ШРМ из последнего цикла
        var latestCycle = rehabCycles
            .Where(c => !c.IsDeleted)
            .OrderByDescending(c => c.StartDate)
            .FirstOrDefault();

        var shrmScore = latestCycle?.ShrmScore;

        // Получаем применимые правила
        var applicableRules = await _context.RehabLoadRules
            .Where(r => r.IsActive && !r.IsDeleted)
            .Where(r => shrmScore == null ||
                       (r.MaxShrmScore == null || shrmScore <= r.MaxShrmScore) &&
                       (r.MinShrmScore == null || shrmScore >= r.MinShrmScore))
            .OrderByDescending(r => r.Priority)
            .ToListAsync(cancellationToken);

        if (!applicableRules.Any())
        {
            result.Warnings.Add("Не найдены правила нагрузки для данного пациента. Применяются стандартные ограничения.");
            // Используем дефолтные значения
            result.AppliedRule = new RehabLoadRule
            {
                MaxHoursPerDay = 6,
                MaxConsecutiveHours = 3,
                MinBreakMinutes = 15,
            };
        }
        else
        {
            result.AppliedRule = applicableRules.First(); // Берем правило с наивысшим приоритетом
        }

        var rule = result.AppliedRule!;

        // Рассчитываем общую нагрузку
        var totalHours = proposedSessions.Sum(s => s.DurationHours);

        if (totalHours > rule.MaxHoursPerDay)
        {
            result.Errors.Add(
                $"Превышена максимальная дневная нагрузка: {totalHours:F1}ч / {rule.MaxHoursPerDay}ч");
            result.IsValid = false;
        }

        // Проверяем последовательные часы и перерывы
        var sortedSessions = proposedSessions.OrderBy(s => s.StartTime).ToList();
        
        for (int i = 0; i < sortedSessions.Count - 1; i++)
        {
            var current = sortedSessions[i];
            var next = sortedSessions[i + 1];

            var breakMinutes = (next.StartTime - current.EndTime).TotalMinutes;

            if (breakMinutes < rule.MinBreakMinutes)
            {
                result.Warnings.Add(
                    $"Недостаточный перерыв между процедурами: {breakMinutes:F0} мин / {rule.MinBreakMinutes} мин " +
                    $"(между {current.ServiceName} и {next.ServiceName})");
            }

            // Проверяем последовательные часы
            var consecutiveHours = CalculateConsecutiveHours(sortedSessions, i);
            if (consecutiveHours > rule.MaxConsecutiveHours)
            {
                result.Errors.Add(
                    $"Превышена максимальная длительность процедур подряд: {consecutiveHours:F1}ч / {rule.MaxConsecutiveHours}ч");
                result.IsValid = false;
            }
        }

        // Проверяем ограничения по типам процедур
        var physioHours = proposedSessions
            .Where(s => s.Type == RehabSessionType.Physiotherapy)
            .Sum(s => s.DurationHours);

        if (rule.MaxPhysiotherapyHours.HasValue && physioHours > rule.MaxPhysiotherapyHours.Value)
        {
            result.Warnings.Add(
                $"Превышена максимальная нагрузка ЛФК: {physioHours:F1}ч / {rule.MaxPhysiotherapyHours.Value}ч");
        }

        var massageHours = proposedSessions
            .Where(s => s.Type == RehabSessionType.Massage)
            .Sum(s => s.DurationHours);

        if (rule.MaxMassageHours.HasValue && massageHours > rule.MaxMassageHours.Value)
        {
            result.Warnings.Add(
                $"Превышена максимальная нагрузка массажа: {massageHours:F1}ч / {rule.MaxMassageHours.Value}ч");
        }

        var occupationalTherapyHours = proposedSessions
            .Where(s => s.Type == RehabSessionType.OccupationalTherapy)
            .Sum(s => s.DurationHours);

        if (rule.MaxOccupationalTherapyHours.HasValue && occupationalTherapyHours > rule.MaxOccupationalTherapyHours.Value)
        {
            result.Warnings.Add(
                $"Превышена максимальная нагрузка эрготерапии: {occupationalTherapyHours:F1}ч / {rule.MaxOccupationalTherapyHours.Value}ч");
        }

        _logger.LogInformation(
            "Validated daily load for Patient {PatientId} on {Date}. Valid: {IsValid}, Warnings: {WarningCount}, Errors: {ErrorCount}",
            patientId, date, result.IsValid, result.Warnings.Count, result.Errors.Count);

        return result;
    }

    /// <summary>
    /// Вычисляет количество последовательных часов процедур, начиная с указанного индекса
    /// </summary>
    private double CalculateConsecutiveHours(List<ProposedRehabSession> sessions, int startIndex)
    {
        if (startIndex >= sessions.Count - 1)
            return sessions[startIndex].DurationHours;

        var consecutiveHours = sessions[startIndex].DurationHours;
        var currentEnd = sessions[startIndex].EndTime;

        for (int i = startIndex + 1; i < sessions.Count; i++)
        {
            var nextStart = sessions[i].StartTime;
            
            // Если перерыв меньше 30 минут, считаем последовательными
            if ((nextStart - currentEnd).TotalMinutes <= 30)
            {
                consecutiveHours += sessions[i].DurationHours;
                currentEnd = sessions[i].EndTime;
            }
            else
            {
                break; // Прерывание последовательности
            }
        }

        return consecutiveHours;
    }
}

