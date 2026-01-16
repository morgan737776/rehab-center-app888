namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус случая обслуживания
/// </summary>
public enum EncounterStatus
{
    /// <summary>
    /// Запланирован
    /// </summary>
    Scheduled = 1,
    
    /// <summary>
    /// В процессе
    /// </summary>
    InProgress = 2,
    
    /// <summary>
    /// Завершен
    /// </summary>
    Completed = 3,
    
    /// <summary>
    /// Подписан
    /// </summary>
    Signed = 4,
    
    /// <summary>
    /// Отменен
    /// </summary>
    Cancelled = 5
}

