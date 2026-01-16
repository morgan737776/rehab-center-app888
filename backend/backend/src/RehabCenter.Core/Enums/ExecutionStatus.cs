namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус выполнения назначения (для листа назначений)
/// </summary>
public enum ExecutionStatus
{
    /// <summary>
    /// Запланировано
    /// </summary>
    Scheduled = 1,
    
    /// <summary>
    /// В процессе
    /// </summary>
    InProgress = 2,
    
    /// <summary>
    /// Выполнено
    /// </summary>
    Completed = 3,
    
    /// <summary>
    /// Пропущено
    /// </summary>
    Skipped = 4,
    
    /// <summary>
    /// Отказано пациентом
    /// </summary>
    Refused = 5
}

