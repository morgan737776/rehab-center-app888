namespace RehabCenter.Core.Enums;

/// <summary>
/// Класс случая обслуживания (для отчетности и классификации)
/// </summary>
public enum EncounterClass
{
    /// <summary>
    /// Амбулаторный
    /// </summary>
    Ambulatory = 1,
    
    /// <summary>
    /// Стационарный
    /// </summary>
    Inpatient = 2,
    
    /// <summary>
    /// Поликлинический
    /// </summary>
    Outpatient = 3,
    
    /// <summary>
    /// Неотложная помощь
    /// </summary>
    Emergency = 4
}

