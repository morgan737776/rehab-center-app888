using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для валидации конфликтов при создании/обновлении назначений
/// </summary>
public interface IAppointmentValidationService
{
    /// <summary>
    /// Валидирует конфликты для нового назначения
    /// </summary>
    /// <param name="staffId">ID сотрудника</param>
    /// <param name="roomId">ID кабинета (опционально)</param>
    /// <param name="resourceId">ID ресурса (опционально)</param>
    /// <param name="scheduledDateTime">Время начала назначения</param>
    /// <param name="durationMinutes">Длительность в минутах</param>
    /// <param name="excludeAppointmentId">ID назначения для исключения (при обновлении)</param>
    /// <returns>Результат валидации с деталями конфликтов</returns>
    Task<AppointmentValidationResult> ValidateConcurrencyAsync(
        Guid? staffId,
        Guid? roomId,
        Guid? resourceId,
        DateTime scheduledDateTime,
        int durationMinutes,
        Guid? excludeAppointmentId = null);

    /// <summary>
    /// Валидирует конфликты для множественных ресурсов
    /// </summary>
    /// <param name="staffId">ID сотрудника</param>
    /// <param name="roomId">ID кабинета (опционально)</param>
    /// <param name="resourceIds">Список ID ресурсов</param>
    /// <param name="scheduledDateTime">Время начала назначения</param>
    /// <param name="durationMinutes">Длительность в минутах</param>
    /// <param name="excludeAppointmentId">ID назначения для исключения (при обновлении)</param>
    /// <returns>Результат валидации с деталями конфликтов</returns>
    Task<AppointmentValidationResult> ValidateMultipleResourcesAsync(
        Guid? staffId,
        Guid? roomId,
        IEnumerable<Guid> resourceIds,
        DateTime scheduledDateTime,
        int durationMinutes,
        Guid? excludeAppointmentId = null);
}

/// <summary>
/// Результат валидации назначения
/// </summary>
public class AppointmentValidationResult
{
    /// <summary>
    /// Валидно ли назначение (нет конфликтов)
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Общее сообщение об ошибке
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Конфликты с сотрудником
    /// </summary>
    public List<ConflictInfo> StaffConflicts { get; set; } = new();

    /// <summary>
    /// Конфликты с кабинетом
    /// </summary>
    public List<ConflictInfo> RoomConflicts { get; set; } = new();

    /// <summary>
    /// Конфликты с ресурсами
    /// </summary>
    public List<ResourceConflictInfo> ResourceConflicts { get; set; } = new();
}

/// <summary>
/// Информация о конфликте
/// </summary>
public class ConflictInfo
{
    /// <summary>
    /// ID конфликтующего назначения
    /// </summary>
    public Guid AppointmentId { get; set; }

    /// <summary>
    /// Время начала конфликтующего назначения
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Время окончания конфликтующего назначения
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// ID пациента из конфликтующего назначения
    /// </summary>
    public Guid? PatientId { get; set; }

    /// <summary>
    /// Имя пациента из конфликтующего назначения
    /// </summary>
    public string? PatientName { get; set; }

    /// <summary>
    /// Статус конфликтующего назначения
    /// </summary>
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Информация о конфликте ресурса
/// </summary>
public class ResourceConflictInfo : ConflictInfo
{
    /// <summary>
    /// ID ресурса
    /// </summary>
    public Guid ResourceId { get; set; }

    /// <summary>
    /// Название ресурса
    /// </summary>
    public string ResourceName { get; set; } = string.Empty;
}







