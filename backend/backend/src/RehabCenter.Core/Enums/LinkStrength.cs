namespace RehabCenter.Core.Enums;

/// <summary>
/// Сила связи между диагнозом (ICD-10) и кодом МКФ
/// </summary>
public enum LinkStrength
{
    /// <summary>
    /// Высокая связь (типичная проблема для диагноза)
    /// </summary>
    High = 0,
    
    /// <summary>
    /// Средняя связь (часто встречается)
    /// </summary>
    Medium = 1,
    
    /// <summary>
    /// Низкая связь (редко встречается)
    /// </summary>
    Low = 2
}



