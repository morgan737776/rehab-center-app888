namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип события в жизни пациента
/// </summary>
public enum EventType
{
    /// <summary>
    /// Падение
    /// </summary>
    Fall = 0,
    
    /// <summary>
    /// Обострение заболевания
    /// </summary>
    DiseaseExacerbation = 1,
    
    /// <summary>
    /// Экстренная госпитализация
    /// </summary>
    EmergencyHospitalization = 2,
    
    /// <summary>
    /// Вызов скорой помощи
    /// </summary>
    AmbulanceCall = 3,
    
    /// <summary>
    /// Изменение состояния здоровья
    /// </summary>
    HealthStatusChange = 4,
    
    /// <summary>
    /// Другое
    /// </summary>
    Other = 5
}



