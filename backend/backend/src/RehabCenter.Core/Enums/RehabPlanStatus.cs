namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус плана реабилитации
/// </summary>
public enum RehabPlanStatus
{
    /// <summary>
    /// Активен (соответствует CourseStatus.Active)
    /// </summary>
    Active = 0,
    
    /// <summary>
    /// Завершен (соответствует CourseStatus.Completed)
    /// </summary>
    Completed = 1,
    
    /// <summary>
    /// Отменен (соответствует CourseStatus.Cancelled)
    /// </summary>
    Cancelled = 2
}



