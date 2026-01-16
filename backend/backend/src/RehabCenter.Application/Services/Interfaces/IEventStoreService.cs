using RehabCenter.Core.Events;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с Event Store (Event Sourcing)
/// </summary>
public interface IEventStoreService
{
    /// <summary>
    /// Сохранить событие в Event Store
    /// </summary>
    Task SaveEventAsync<TEvent>(TEvent @event, string eventType, Guid aggregateId, string aggregateType, Guid? userId = null, string? userName = null) 
        where TEvent : class;

    /// <summary>
    /// Получить все события для агрегата
    /// </summary>
    Task<IEnumerable<EventStoreRecord>> GetEventsAsync(Guid aggregateId, string aggregateType, int fromVersion = 0);

    /// <summary>
    /// Получить последнюю версию агрегата
    /// </summary>
    Task<int> GetLatestVersionAsync(Guid aggregateId, string aggregateType);

    /// <summary>
    /// Сохранить снэпшот агрегата
    /// </summary>
    Task SaveSnapshotAsync<T>(Guid aggregateId, string aggregateType, int version, T snapshot) 
        where T : class;

    /// <summary>
    /// Получить последний снэпшот агрегата
    /// </summary>
    Task<SnapshotRecord?> GetLatestSnapshotAsync(Guid aggregateId, string aggregateType);

    /// <summary>
    /// Восстановить агрегат из событий (replay events)
    /// </summary>
    Task<T?> ReplayEventsAsync<T>(Guid aggregateId, string aggregateType, int? fromVersion = null) 
        where T : class, new();
}

/// <summary>
/// Запись Event Store
/// </summary>
public class EventStoreRecord
{
    public Guid EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public Guid AggregateId { get; set; }
    public string AggregateType { get; set; } = string.Empty;
    public int Version { get; set; }
    public string EventData { get; set; } = string.Empty;
    public string? Metadata { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
}

/// <summary>
/// Запись снэпшота
/// </summary>
public class SnapshotRecord
{
    public Guid AggregateId { get; set; }
    public string AggregateType { get; set; } = string.Empty;
    public int Version { get; set; }
    public string SnapshotData { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}


