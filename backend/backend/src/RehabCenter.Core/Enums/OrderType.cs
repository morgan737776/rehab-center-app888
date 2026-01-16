namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип клинического назначения
/// </summary>
public enum OrderType
{
    /// <summary>
    /// Лекарственное назначение
    /// </summary>
    Medication = 1,
    
    /// <summary>
    /// Лабораторное исследование
    /// </summary>
    Lab = 2,
    
    /// <summary>
    /// Процедура/услуга
    /// </summary>
    Procedure = 3,
    
    /// <summary>
    /// Инструментальное исследование
    /// </summary>
    Imaging = 4,
    
    /// <summary>
    /// Диета
    /// </summary>
    Diet = 5,
    
    /// <summary>
    /// Режим
    /// </summary>
    Regime = 6,
    
    /// <summary>
    /// Консультация
    /// </summary>
    Consultation = 7
}

