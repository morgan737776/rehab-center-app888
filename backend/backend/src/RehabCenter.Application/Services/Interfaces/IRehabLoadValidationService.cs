using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Core.Entities.Rehab;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс сервиса для валидации нагрузки реабилитации
/// ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
/// </summary>
public interface IRehabLoadValidationService
{
    /// <summary>
    /// Валидирует дневную нагрузку для пациента
    /// </summary>
    Task<LoadValidationResult> ValidateDailyLoadAsync(
        Guid patientId,
        DateTime date,
        List<ProposedRehabSession> proposedSessions,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Предлагаемая сессия реабилитации для валидации
/// </summary>
public class ProposedRehabSession
{
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public RehabSessionType Type { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public double DurationHours => (EndTime - StartTime).TotalHours;
}

/// <summary>
/// Тип сессии реабилитации
/// </summary>
public enum RehabSessionType
{
    Physiotherapy = 1,      // ЛФК
    Massage = 2,            // Массаж
    OccupationalTherapy = 3, // Эрготерапия
    SpeechTherapy = 4,      // Логопедия
    Other = 5               // Другое
}

/// <summary>
/// Результат валидации нагрузки
/// </summary>
public class LoadValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Warnings { get; set; } = new();
    public List<string> Errors { get; set; } = new();
    public RehabLoadRule? AppliedRule { get; set; }
}

