namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис синхронизации жизненного цикла Encounter с Appointment
/// Обеспечивает двунаправленную синхронизацию изменений
/// </summary>
public interface IEncounterSyncService
{
    /// <summary>
    /// Синхронизировать обновление Appointment в Encounter
    /// </summary>
    /// <param name="appointmentId">ID назначения</param>
    /// <param name="newScheduledDateTime">Новое время назначения</param>
    /// <param name="newStaffId">Новый врач (если изменился)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>True, если синхронизация успешна</returns>
    Task<bool> SyncUpdateAsync(
        Guid appointmentId,
        DateTime? newScheduledDateTime = null,
        Guid? newStaffId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Синхронизировать отмену Appointment в Encounter
    /// </summary>
    /// <param name="appointmentId">ID назначения</param>
    /// <param name="cancellationReason">Причина отмены</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>True, если отмена возможна (нет подписанных документов)</returns>
    Task<EncounterCancellationResult> SyncCancellationAsync(
        Guid appointmentId,
        string? cancellationReason = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Синхронизировать статус No-Show в Encounter
    /// </summary>
    /// <param name="appointmentId">ID назначения</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>True, если синхронизация успешна</returns>
    Task<bool> SyncNoShowAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить, можно ли изменить Appointment (нет подписанных документов)
    /// </summary>
    /// <param name="appointmentId">ID назначения</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>True, если изменение разрешено</returns>
    Task<bool> CanModifyAppointmentAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Результат попытки отмены Encounter
/// </summary>
public class EncounterCancellationResult
{
    public bool CanCancel { get; set; }
    public string? Reason { get; set; }
    public List<string> BlockingDocuments { get; set; } = new();
}







