namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип договора (вид реабилитации)
/// </summary>
public enum ContractType
{
    /// <summary>
    /// Нестационар дети
    /// </summary>
    OutpatientChildren = 1,
    
    /// <summary>
    /// Нестационар взрослые
    /// </summary>
    OutpatientAdults = 2,
    
    /// <summary>
    /// Мобильная форма реабилитации
    /// </summary>
    Mobile = 3,
    
    /// <summary>
    /// Стационар
    /// </summary>
    Inpatient = 4
}

/// <summary>
/// Источник направления
/// </summary>
public enum ReferralSource
{
    /// <summary>
    /// МГЦР (Московский городской центр реабилитации)
    /// </summary>
    MGCR = 1,
    
    /// <summary>
    /// КЦМР (Клинический центр медицинской реабилитации)
    /// </summary>
    KCMR = 2,
    
    /// <summary>
    /// ЛЗ (Лечебное заведение)
    /// </summary>
    LZ = 3,
    
    /// <summary>
    /// По квоте
    /// </summary>
    ByQuota = 4
}

/// <summary>
/// Тип курса
/// </summary>
public enum CourseType
{
    /// <summary>
    /// Первичный
    /// </summary>
    Primary = 1,
    
    /// <summary>
    /// Повторный
    /// </summary>
    Repeat = 2
}

/// <summary>
/// Способ передвижения
/// </summary>
public enum MobilityMethod
{
    /// <summary>
    /// Самостоятельно
    /// </summary>
    Independent = 1,
    
    /// <summary>
    /// Кресло-коляска
    /// </summary>
    Wheelchair = 2,
    
    /// <summary>
    /// Ходунки
    /// </summary>
    Walker = 3,
    
    /// <summary>
    /// Трость
    /// </summary>
    Cane = 4
}

