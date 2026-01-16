namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус клинического назначения
/// </summary>
public enum OrderStatus
{
    /// <summary>
    /// Назначено
    /// </summary>
    Ordered = 1,
    
    /// <summary>
    /// Выполняется
    /// </summary>
    InProgress = 2,
    
    /// <summary>
    /// Выполнено
    /// </summary>
    Completed = 3,
    
    /// <summary>
    /// Отменено
    /// </summary>
    Cancelled = 4,
    
    /// <summary>
    /// Отказано пациентом
    /// </summary>
    Refused = 5
}

