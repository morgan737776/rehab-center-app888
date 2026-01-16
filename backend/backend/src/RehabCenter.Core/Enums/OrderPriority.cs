namespace RehabCenter.Core.Enums;

/// <summary>
/// Приоритет клинического назначения
/// </summary>
public enum OrderPriority
{
    /// <summary>
    /// Немедленно (STAT)
    /// </summary>
    Stat = 1,
    
    /// <summary>
    /// Срочно
    /// </summary>
    Urgent = 2,
    
    /// <summary>
    /// Планово
    /// </summary>
    Routine = 3,
    
    /// <summary>
    /// Перед операцией
    /// </summary>
    PreOp = 4
}

