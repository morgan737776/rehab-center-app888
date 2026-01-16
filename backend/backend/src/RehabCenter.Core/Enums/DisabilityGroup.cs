namespace RehabCenter.Core.Enums;

/// <summary>
/// Группа инвалидности
/// Значения: РИ (ребенок-инвалид), нет, не указано (null), 1, 2, 3
/// </summary>
public enum DisabilityGroup
{
    /// <summary>
    /// Нет группы инвалидности
    /// </summary>
    None = 0,
    
    /// <summary>
    /// 1 группа
    /// </summary>
    GroupI = 1,
    
    /// <summary>
    /// 2 группа
    /// </summary>
    GroupII = 2,
    
    /// <summary>
    /// 3 группа
    /// </summary>
    GroupIII = 3,
    
    /// <summary>
    /// РИ (Ребенок-инвалид)
    /// </summary>
    Child = 4
}


