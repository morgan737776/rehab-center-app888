namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип Feature Flag
/// </summary>
public enum FeatureFlagType
{
    /// <summary>
    /// Глобальный флаг для всех пользователей
    /// </summary>
    Global = 0,

    /// <summary>
    /// Флаг для конкретных пользователей
    /// </summary>
    User = 1,

    /// <summary>
    /// Флаг для конкретных регионов
    /// </summary>
    Region = 2,

    /// <summary>
    /// Флаг для конкретных ролей
    /// </summary>
    Role = 3,

    /// <summary>
    /// Флаг с процентным распределением (canary release)
    /// </summary>
    Percentage = 4
}


