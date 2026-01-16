namespace RehabCenter.Core.Entities;

/// <summary>
/// Event Store запись - хранит все события системы
/// </summary>
public class EventStore : BaseEntity
{
    /// <summary>
    /// Уникальный ID события
    /// </summary>
    public Guid EventId { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Тип события (например: "PatientCreated", "PatientUpdated")
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// ID агрегата (например: PatientId)
    /// </summary>
    public Guid AggregateId { get; set; }

    /// <summary>
    /// Тип агрегата (например: "Patient", "RehabilitationCourse")
    /// </summary>
    public string AggregateType { get; set; } = string.Empty;

    /// <summary>
    /// Версия события (для оптимистичной блокировки)
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// Данные события в JSON формате
    /// </summary>
    public string EventData { get; set; } = string.Empty;

    /// <summary>
    /// Метаданные события (IP адрес, пользователь и т.д.)
    /// </summary>
    public string? Metadata { get; set; }

    /// <summary>
    /// Время возникновения события
    /// </summary>
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// ID пользователя, который инициировал событие
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Имя пользователя
    /// </summary>
    public string? UserName { get; set; }
}

/// <summary>
/// Снэпшот агрегата для оптимизации replay событий
/// </summary>
public class AggregateSnapshot : BaseEntity
{
    /// <summary>
    /// ID агрегата
    /// </summary>
    public Guid AggregateId { get; set; }

    /// <summary>
    /// Тип агрегата
    /// </summary>
    public string AggregateType { get; set; } = string.Empty;

    /// <summary>
    /// Версия, на которой сделан снэпшот
    /// </summary>
    public int Version { get; set; }

    /// <summary>
    /// Данные снэпшота в JSON формате
    /// </summary>
    public string SnapshotData { get; set; } = string.Empty;

    // CreatedAt наследуется от BaseEntity, поэтому явно не объявляем
}

