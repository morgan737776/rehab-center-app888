namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус протокола МДБ
/// </summary>
public enum MdtMeetingStatus
{
    /// <summary>
    /// Черновик
    /// </summary>
    Draft = 1,

    /// <summary>
    /// Проводится
    /// </summary>
    InProgress = 2,

    /// <summary>
    /// Завершена
    /// </summary>
    Completed = 3,

    /// <summary>
    /// Подписан
    /// </summary>
    Signed = 4,

    /// <summary>
    /// Отменена
    /// </summary>
    Cancelled = 5
}

