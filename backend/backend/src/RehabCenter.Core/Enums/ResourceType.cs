namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип ресурса для расписания
/// </summary>
public enum ResourceType
{
    /// <summary>
    /// Сотрудник (Staff)
    /// </summary>
    Staff = 1,
    
    /// <summary>
    /// Кабинет/Помещение (Room)
    /// </summary>
    Room = 2,
    
    /// <summary>
    /// Оборудование (Equipment)
    /// </summary>
    Equipment = 3
}

/// <summary>
/// Статус доступности ресурса
/// </summary>
public enum ResourceAvailabilityStatus
{
    /// <summary>
    /// Доступен
    /// </summary>
    Available = 1,
    
    /// <summary>
    /// Занят
    /// </summary>
    Busy = 2,
    
    /// <summary>
    /// В обслуживании/ремонте
    /// </summary>
    Maintenance = 3,
    
    /// <summary>
    /// Недоступен (отпуск, больничный и т.д.)
    /// </summary>
    Unavailable = 4,
    
    /// <summary>
    /// Забронирован
    /// </summary>
    Reserved = 5
}


