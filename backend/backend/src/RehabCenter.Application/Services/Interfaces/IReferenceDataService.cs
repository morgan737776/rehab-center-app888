namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы со справочниками с кэшированием
/// </summary>
public interface IReferenceDataService
{
    /// <summary>
    /// Получить все услуги (Services) с кэшированием
    /// </summary>
    Task<IEnumerable<object>> GetServicesAsync(bool? isActive = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить все кабинеты (Rooms) с кэшированием
    /// </summary>
    Task<IEnumerable<object>> GetRoomsAsync(bool? isActive = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить все диагнозы ICD-10 с кэшированием
    /// </summary>
    Task<IEnumerable<object>> GetDiagnosesAsync(string? search = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Инвалидировать кэш справочников
    /// </summary>
    Task InvalidateCacheAsync(string referenceType, CancellationToken cancellationToken = default);
}







