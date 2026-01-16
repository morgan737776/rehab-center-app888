using MediatR;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Events;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.EventHandlers;

/// <summary>
/// Универсальный обработчик для инвалидации кэша при различных событиях
/// </summary>
public class CacheInvalidationEventHandler : 
    INotificationHandler<PatientCreatedNotification>,
    INotificationHandler<PatientUpdatedNotification>,
    INotificationHandler<PatientDeletedNotification>,
    INotificationHandler<StaffCreatedNotification>,
    INotificationHandler<StaffUpdatedNotification>,
    INotificationHandler<StaffDeletedNotification>,
    INotificationHandler<AppointmentCreatedNotification>,
    INotificationHandler<AppointmentUpdatedNotification>,
    INotificationHandler<AppointmentDeletedNotification>
{
    private readonly ICacheService _cacheService;
    private readonly ILogger<CacheInvalidationEventHandler> _logger;

    public CacheInvalidationEventHandler(
        ICacheService cacheService,
        ILogger<CacheInvalidationEventHandler> logger)
    {
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task Handle(PatientCreatedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidatePatientCache(null, cancellationToken);
        _logger.LogDebug("Cache invalidated for patient creation: PatientId={PatientId}", notification.PatientId);
    }

    public async Task Handle(PatientUpdatedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidatePatientCache(notification.PatientId, cancellationToken);
        _logger.LogDebug("Cache invalidated for patient update: PatientId={PatientId}", notification.PatientId);
    }

    public async Task Handle(PatientDeletedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidatePatientCache(notification.PatientId, cancellationToken);
        _logger.LogDebug("Cache invalidated for patient deletion: PatientId={PatientId}", notification.PatientId);
    }

    public async Task Handle(StaffCreatedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidateStaffCache(null, cancellationToken);
        _logger.LogDebug("Cache invalidated for staff creation: StaffId={StaffId}", notification.StaffId);
    }

    public async Task Handle(StaffUpdatedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidateStaffCache(notification.StaffId, cancellationToken);
        _logger.LogDebug("Cache invalidated for staff update: StaffId={StaffId}", notification.StaffId);
    }

    public async Task Handle(StaffDeletedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidateStaffCache(notification.StaffId, cancellationToken);
        _logger.LogDebug("Cache invalidated for staff deletion: StaffId={StaffId}", notification.StaffId);
    }

    public async Task Handle(AppointmentCreatedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidateAppointmentCache(null, cancellationToken);
        _logger.LogDebug("Cache invalidated for appointment creation: AppointmentId={AppointmentId}", notification.AppointmentId);
    }

    public async Task Handle(AppointmentUpdatedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidateAppointmentCache(notification.AppointmentId, cancellationToken);
        _logger.LogDebug("Cache invalidated for appointment update: AppointmentId={AppointmentId}", notification.AppointmentId);
    }

    public async Task Handle(AppointmentDeletedNotification notification, CancellationToken cancellationToken)
    {
        await InvalidateAppointmentCache(notification.AppointmentId, cancellationToken);
        _logger.LogDebug("Cache invalidated for appointment deletion: AppointmentId={AppointmentId}", notification.AppointmentId);
    }

    private async Task InvalidatePatientCache(Guid? patientId = null, CancellationToken cancellationToken = default)
    {
        // Инвалидируем все кэши, связанные с пациентами
        await _cacheService.RemoveByPatternAsync("patients:*", cancellationToken);
        await _cacheService.RemoveAsync("patients:list", cancellationToken);
        await _cacheService.InvalidateByTagAsync("patients", cancellationToken);
        
        if (patientId.HasValue)
        {
            await _cacheService.RemoveAsync($"patients:{patientId.Value}", cancellationToken);
        }
        
        // Инвалидируем связанные кэши
        await _cacheService.RemoveAsync("dashboard:stats", cancellationToken);
        await _cacheService.RemoveByPatternAsync("reports:*", cancellationToken);
    }

    private async Task InvalidateStaffCache(Guid? staffId = null, CancellationToken cancellationToken = default)
    {
        // Инвалидируем все кэши, связанные с персоналом
        await _cacheService.RemoveByPatternAsync("staff:*", cancellationToken);
        await _cacheService.RemoveAsync("staff:list", cancellationToken);
        await _cacheService.RemoveAsync("staff:active", cancellationToken);
        await _cacheService.InvalidateByTagAsync("staff", cancellationToken);
        
        if (staffId.HasValue)
        {
            await _cacheService.RemoveAsync($"staff:{staffId.Value}", cancellationToken);
        }
        
        // Инвалидируем связанные кэши
        await _cacheService.RemoveAsync("dashboard:stats", cancellationToken);
        await _cacheService.RemoveByPatternAsync("schedule:*", cancellationToken);
    }

    private async Task InvalidateAppointmentCache(Guid? appointmentId = null, CancellationToken cancellationToken = default)
    {
        // Инвалидируем все кэши, связанные с назначениями
        await _cacheService.RemoveByPatternAsync("appointments:*", cancellationToken);
        await _cacheService.RemoveAsync("appointments:list", cancellationToken);
        await _cacheService.InvalidateByTagAsync("appointments", cancellationToken);
        
        if (appointmentId.HasValue)
        {
            await _cacheService.RemoveAsync($"appointments:{appointmentId.Value}", cancellationToken);
        }
        
        // Инвалидируем связанные кэши
        await _cacheService.RemoveByPatternAsync("schedule:*", cancellationToken);
        await _cacheService.RemoveAsync("dashboard:today-appointments", cancellationToken);
    }
}

