namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип случая обслуживания (Encounter)
/// </summary>
public enum EncounterType
{
    /// <summary>
    /// Амбулаторный прием
    /// </summary>
    Visit = 1,
    
    /// <summary>
    /// Госпитализация
    /// </summary>
    Hospitalization = 2,
    
    /// <summary>
    /// Выезд на дом
    /// </summary>
    HomeCall = 3,
    
    /// <summary>
    /// Неотложная помощь
    /// </summary>
    Emergency = 4,
    
    /// <summary>
    /// Консультация
    /// </summary>
    Consultation = 5
}

