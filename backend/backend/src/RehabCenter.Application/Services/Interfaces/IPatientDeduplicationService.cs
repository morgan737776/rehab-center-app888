using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для дедупликации пациентов (MDM)
/// </summary>
public interface IPatientDeduplicationService
{
    /// <summary>
    /// Найти потенциальные дубликаты пациента
    /// </summary>
    Task<List<PatientMatch>> FindPotentialDuplicatesAsync(
        string lastName,
        string firstName,
        string? middleName = null,
        DateTime? dateOfBirth = null,
        string? snils = null,
        string? passportSeries = null,
        string? passportNumber = null,
        double similarityThreshold = 0.85,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Создать тикет конфликта данных
    /// </summary>
    Task<DataConflictTicket> CreateConflictTicketAsync(
        Guid patientId,
        Guid conflictingPatientId,
        string conflictType,
        Dictionary<string, object> conflictingFields,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Объединить пациентов
    /// </summary>
    Task<bool> MergePatientsAsync(
        Guid sourcePatientId,
        Guid targetPatientId,
        MergeStrategy strategy,
        Guid mergedBy,
        string? reason = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить все тикеты конфликтов для пациента
    /// </summary>
    Task<List<DataConflictTicket>> GetConflictTicketsAsync(
        Guid patientId,
        string? status = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Результат поиска потенциальных дубликатов
/// </summary>
public class PatientMatch
{
    public Guid PatientId { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? SNILS { get; set; }
    public double SimilarityScore { get; set; }
    public Dictionary<string, double> FieldScores { get; set; } = new();
}

/// <summary>
/// Стратегия слияния пациентов
/// </summary>
public enum MergeStrategy
{
    /// <summary>
    /// Внешние данные (ЭМК) имеют приоритет
    /// </summary>
    ExternalWins,

    /// <summary>
    /// Требуется ручной разбор
    /// </summary>
    ManualReview,

    /// <summary>
    /// Умное слияние (сохранение всех уникальных данных)
    /// </summary>
    SmartMerge
}

