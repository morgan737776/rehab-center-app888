namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус эпизода реабилитации
/// </summary>
public enum RehabCycleStatus
{
    /// <summary>
    /// Активен (в процессе)
    /// </summary>
    Active = 1,

    /// <summary>
    /// Завершен
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Приостановлен
    /// </summary>
    Paused = 3,

    /// <summary>
    /// Отменен
    /// </summary>
    Cancelled = 4
}

