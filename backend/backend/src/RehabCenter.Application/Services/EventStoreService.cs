using System.Text.Json;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Реализация Event Store Service (Event Sourcing)
/// </summary>
public class EventStoreService : IEventStoreService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<EventStoreService> _logger;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public EventStoreService(
        RehabCenterDbContext context,
        ILogger<EventStoreService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task SaveEventAsync<TEvent>(
        TEvent @event,
        string eventType,
        Guid aggregateId,
        string aggregateType,
        Guid? userId = null,
        string? userName = null)
        where TEvent : class
    {
        try
        {
            // Получаем текущую версию
            var currentVersion = await GetLatestVersionAsync(aggregateId, aggregateType);
            var nextVersion = currentVersion + 1;

            // Сериализуем событие
            var eventData = JsonSerializer.Serialize(@event, _jsonOptions);

            // Создаем запись в Event Store
            var eventStore = new EventStore
            {
                EventId = Guid.NewGuid(),
                EventType = eventType,
                AggregateId = aggregateId,
                AggregateType = aggregateType,
                Version = nextVersion,
                EventData = eventData,
                OccurredAt = DateTime.UtcNow,
                UserId = userId,
                UserName = userName,
                CreatedAt = DateTime.UtcNow
            };

            _context.EventStore.Add(eventStore);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Saved event {EventType} for aggregate {AggregateType}/{AggregateId} at version {Version}",
                eventType, aggregateType, aggregateId, nextVersion);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save event {EventType} for aggregate {AggregateType}/{AggregateId}",
                eventType, aggregateType, aggregateId);
            throw;
        }
    }

    public async Task<IEnumerable<EventStoreRecord>> GetEventsAsync(
        Guid aggregateId,
        string aggregateType,
        int fromVersion = 0)
    {
        var events = await _context.EventStore
            .Where(es => es.AggregateId == aggregateId &&
                   es.AggregateType == aggregateType &&
                   es.Version > fromVersion &&
                   !es.IsDeleted)
            .OrderBy(es => es.Version)
            .Select(es => new EventStoreRecord
            {
                EventId = es.EventId,
                EventType = es.EventType,
                AggregateId = es.AggregateId,
                AggregateType = es.AggregateType,
                Version = es.Version,
                EventData = es.EventData,
                Metadata = es.Metadata,
                OccurredAt = es.OccurredAt,
                UserId = es.UserId,
                UserName = es.UserName
            })
            .ToListAsync();

        return events;
    }

    public async Task<int> GetLatestVersionAsync(Guid aggregateId, string aggregateType)
    {
        var latestVersion = await _context.EventStore
            .Where(es => es.AggregateId == aggregateId &&
                   es.AggregateType == aggregateType &&
                   !es.IsDeleted)
            .OrderByDescending(es => es.Version)
            .Select(es => es.Version)
            .FirstOrDefaultAsync();

        return latestVersion;
    }

    public async Task SaveSnapshotAsync<T>(
        Guid aggregateId,
        string aggregateType,
        int version,
        T snapshot)
        where T : class
    {
        try
        {
            var snapshotData = JsonSerializer.Serialize(snapshot, _jsonOptions);

            var aggregateSnapshot = new AggregateSnapshot
            {
                AggregateId = aggregateId,
                AggregateType = aggregateType,
                Version = version,
                SnapshotData = snapshotData,
                CreatedAt = DateTime.UtcNow
            };

            _context.AggregateSnapshots.Add(aggregateSnapshot);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Saved snapshot for aggregate {AggregateType}/{AggregateId} at version {Version}",
                aggregateType, aggregateId, version);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save snapshot for aggregate {AggregateType}/{AggregateId}",
                aggregateType, aggregateId);
            throw;
        }
    }

    public async Task<SnapshotRecord?> GetLatestSnapshotAsync(Guid aggregateId, string aggregateType)
    {
        var snapshot = await _context.AggregateSnapshots
            .Where(sn => sn.AggregateId == aggregateId &&
                   sn.AggregateType == aggregateType &&
                   !sn.IsDeleted)
            .OrderByDescending(sn => sn.Version)
            .Select(sn => new SnapshotRecord
            {
                AggregateId = sn.AggregateId,
                AggregateType = sn.AggregateType,
                Version = sn.Version,
                SnapshotData = sn.SnapshotData,
                CreatedAt = sn.CreatedAt
            })
            .FirstOrDefaultAsync();

        return snapshot;
    }

    public async Task<T?> ReplayEventsAsync<T>(
        Guid aggregateId,
        string aggregateType,
        int? fromVersion = null)
        where T : class, new()
    {
        try
        {
            _logger.LogInformation(
                "Starting replay for aggregate {AggregateType}/{AggregateId} from version {FromVersion}",
                aggregateType, aggregateId, fromVersion);

            // Пытаемся загрузить последний снэпшот для оптимизации
            SnapshotRecord? snapshot = null;
            int snapshotVersion = 0;

            if (!fromVersion.HasValue)
            {
                snapshot = await GetLatestSnapshotAsync(aggregateId, aggregateType);
                if (snapshot != null)
                {
                    snapshotVersion = snapshot.Version;
                    _logger.LogInformation(
                        "Found snapshot at version {Version} for {AggregateType}/{AggregateId}",
                        snapshotVersion, aggregateType, aggregateId);
                }
            }

            // Определяем, с какой версии начинать воспроизведение
            int startVersion = fromVersion ?? snapshotVersion;

            // Получаем все события, начиная с указанной версии
            var events = await GetEventsAsync(aggregateId, aggregateType, startVersion);
            var eventsList = events.ToList();

            if (!eventsList.Any() && snapshot == null)
            {
                _logger.LogWarning(
                    "No events found for aggregate {AggregateType}/{AggregateId}",
                    aggregateType, aggregateId);
                return null;
            }

            // Если есть снэпшот и нет новых событий, восстанавливаем из снэпшота
            if (snapshot != null && !eventsList.Any())
            {
                try
                {
                    var snapshotObject = JsonSerializer.Deserialize<T>(snapshot.SnapshotData, _jsonOptions);
                    if (snapshotObject != null)
                    {
                        _logger.LogInformation(
                            "Restored aggregate {AggregateType}/{AggregateId} from snapshot at version {Version}",
                            aggregateType, aggregateId, snapshotVersion);
                        return snapshotObject;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Failed to deserialize snapshot for {AggregateType}/{AggregateId}, will replay from events",
                        aggregateType, aggregateId);
                }
            }

            // Создаем агрегат из снэпшота или новый
            T? aggregate = null;
            if (snapshot != null && startVersion == snapshotVersion)
            {
                try
                {
                    aggregate = JsonSerializer.Deserialize<T>(snapshot.SnapshotData, _jsonOptions);
                    _logger.LogInformation(
                        "Loaded aggregate {AggregateType}/{AggregateId} from snapshot",
                        aggregateType, aggregateId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex,
                        "Failed to deserialize snapshot, starting from scratch");
                }
            }

            // Если нет снэпшота, создаем новый агрегат
            if (aggregate == null)
            {
                aggregate = new T();
            }

            // Применяем события последовательно
            foreach (var eventRecord in eventsList)
            {
                aggregate = ApplyEvent(aggregate, eventRecord, aggregateType, aggregateId);
            }

            _logger.LogInformation(
                "Successfully replayed {EventCount} events for aggregate {AggregateType}/{AggregateId}",
                eventsList.Count, aggregateType, aggregateId);

            return aggregate;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to replay events for aggregate {AggregateType}/{AggregateId}",
                aggregateType, aggregateId);
            throw;
        }
    }

    /// <summary>
    /// Применяет событие к агрегату
    /// </summary>
    private T ApplyEvent<T>(T aggregate, EventStoreRecord eventRecord, string aggregateType, Guid aggregateId)
        where T : class
    {
        try
        {
            // Специальная обработка для Patient
            if (aggregateType == "Patient" && aggregate is Core.Entities.Patient patient)
            {
                return ApplyPatientEvent(patient, eventRecord, aggregateId) as T ?? aggregate;
            }

            // Для других типов агрегатов можно добавить аналогичную логику
            _logger.LogWarning(
                "No event handler for aggregate type {AggregateType} and event type {EventType}",
                aggregateType, eventRecord.EventType);

            return aggregate;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to apply event {EventType} (version {Version}) to aggregate {AggregateType}/{AggregateId}",
                eventRecord.EventType, eventRecord.Version, aggregateType, aggregateId);
            throw;
        }
    }

    /// <summary>
    /// Применяет событие Patient к агрегату Patient
    /// </summary>
    private Core.Entities.Patient ApplyPatientEvent(
        Core.Entities.Patient patient,
        EventStoreRecord eventRecord,
        Guid aggregateId)
    {
        // Десериализуем событие в зависимости от типа
        switch (eventRecord.EventType)
        {
            case "PatientCreatedEventStore":
            case "Patient.Created":
                var createdEvent = JsonSerializer.Deserialize<Core.Events.PatientCreatedEventStore>(
                    eventRecord.EventData, _jsonOptions);
                if (createdEvent != null)
                {
                    patient.Id = aggregateId;
                    patient.FirstName = createdEvent.FirstName;
                    patient.LastName = createdEvent.LastName;
                    patient.MiddleName = createdEvent.MiddleName;
                    patient.DateOfBirth = createdEvent.DateOfBirth;
                    patient.Gender = createdEvent.Gender;
                    patient.Phone = createdEvent.Phone;
                    patient.Email = createdEvent.Email;
                    patient.Address = createdEvent.Address;
                    patient.CreatedAt = eventRecord.OccurredAt;
                }
                break;

            case "PatientUpdatedEventStore":
            case "Patient.Updated":
                var updatedEvent = JsonSerializer.Deserialize<Core.Events.PatientUpdatedEventStore>(
                    eventRecord.EventData, _jsonOptions);
                if (updatedEvent != null)
                {
                    if (!string.IsNullOrEmpty(updatedEvent.FirstName))
                        patient.FirstName = updatedEvent.FirstName;
                    if (!string.IsNullOrEmpty(updatedEvent.LastName))
                        patient.LastName = updatedEvent.LastName;
                    if (updatedEvent.MiddleName != null)
                        patient.MiddleName = updatedEvent.MiddleName;
                    if (updatedEvent.DateOfBirth.HasValue)
                        patient.DateOfBirth = updatedEvent.DateOfBirth.Value;
                    if (updatedEvent.Gender.HasValue)
                        patient.Gender = updatedEvent.Gender.Value;
                    if (updatedEvent.Phone != null)
                        patient.Phone = updatedEvent.Phone;
                    if (updatedEvent.Email != null)
                        patient.Email = updatedEvent.Email;
                    if (updatedEvent.Address != null)
                        patient.Address = updatedEvent.Address;
                    patient.UpdatedAt = eventRecord.OccurredAt;
                }
                break;

            case "PatientDeletedEvent":
            case "Patient.Deleted":
                var deletedEvent = JsonSerializer.Deserialize<Core.Events.PatientDeletedEvent>(
                    eventRecord.EventData, _jsonOptions);
                if (deletedEvent != null)
                {
                    patient.IsDeleted = true;
                    patient.DeletedAt = deletedEvent.DeletedAt;
                }
                break;

            default:
                _logger.LogWarning(
                    "Unknown event type {EventType} for Patient aggregate",
                    eventRecord.EventType);
                break;
        }

        return patient;
    }
}


