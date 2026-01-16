namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус социальной заявки
/// </summary>
public enum RequestStatus
{
    /// <summary>
    /// Черновик (автоматически создан)
    /// </summary>
    Draft = 0,
    
    /// <summary>
    /// Отправлена
    /// </summary>
    Submitted = 1,
    
    /// <summary>
    /// Одобрена
    /// </summary>
    Approved = 2,
    
    /// <summary>
    /// Отклонена
    /// </summary>
    Rejected = 3,
    
    /// <summary>
    /// Выполнена
    /// </summary>
    Completed = 4
}



