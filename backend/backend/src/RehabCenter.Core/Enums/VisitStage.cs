namespace RehabCenter.Core.Enums;

/// <summary>
/// Стадия визита для умных осмотров
/// </summary>
public enum VisitStage
{
    /// <summary>
    /// Первичный осмотр
    /// </summary>
    Initial = 1,
    
    /// <summary>
    /// Повторный осмотр
    /// </summary>
    FollowUp = 2,
    
    /// <summary>
    /// Заключительный осмотр
    /// </summary>
    Discharge = 3
}

