using MediatR;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Events;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.EventHandlers;

/// <summary>
/// Обработчик события создания пациента
/// Инвалидирует кэш и отправляет уведомления через SignalR
/// </summary>
public class PatientCreatedEventHandler : INotificationHandler<PatientCreatedNotification>
{
    private readonly ILogger<PatientCreatedEventHandler> _logger;
    private readonly ICacheService _cacheService;

    public PatientCreatedEventHandler(
        ILogger<PatientCreatedEventHandler> logger,
        ICacheService cacheService)
    {
        _logger = logger;
        _cacheService = cacheService;
    }

    public async Task Handle(PatientCreatedNotification notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Patient created event handled: PatientId={PatientId}, Name={FirstName} {LastName}",
            notification.PatientId, notification.FirstName, notification.LastName);

        // Инвалидируем кэш списка пациентов
        await _cacheService.RemoveByPatternAsync("patients:*", cancellationToken);
        await _cacheService.RemoveAsync("patients:list", cancellationToken);
        await _cacheService.RemoveAsync("dashboard:stats", cancellationToken);

        _logger.LogDebug("Cache invalidated for patient creation: PatientId={PatientId}", notification.PatientId);

        // TODO: Отправить уведомление администраторам через SignalR
        // TODO: Синхронизировать с внешними системами (ЕГИСЗ)
    }
}

