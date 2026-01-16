namespace RehabCenter.Core.Enums;

/// <summary>
/// Статус обращения (звонка)
/// </summary>
public enum CallRecordStatus
{
    New = 0,                    // Новый
    ScreeningAssigned = 1,      // Назначено ОК
    ScreeningPassed = 2,        // Пройдено ОК успешно
    ScreeningRejected = 3,      // Отклонено ОК
    MedicalCommissionAssigned = 4, // Назначено ВК
    MedicalCommissionPassed = 5,   // Прошёл ВК
    MedicalCommissionRejected = 6, // Отклонён ВК
    Blacklisted = 7,            // В чёрном списке
    Cancelled = 8               // Отменено
}

/// <summary>
/// Тип комиссии
/// </summary>
public enum CommitteeType
{
    Screening = 0,      // Отборочная комиссия (ОК)
    MedicalCommission = 1  // Врачебная комиссия (ВК)
}

/// <summary>
/// Комиссия
/// </summary>
public enum CommitteeFloor
{
    Commission1 = 1,  // 1 комиссия
    Commission2 = 2,  // 2 комиссия
    Commission3 = 3   // 3 комиссия
}

/// <summary>
/// Статус записи на комиссию
/// </summary>
public enum CommitteeAppointmentStatus
{
    Scheduled = 0,      // Запланировано
    InProgress = 1,     // В процессе
    Completed = 2,      // Завершено
    Cancelled = 3,      // Отменено
    NoShow = 4         // Не явился
}

/// <summary>
/// Приоритет в листе ожидания
/// </summary>
public enum WaitingListPriority
{
    Low = 0,        // Низкий
    Normal = 1,     // Обычный
    High = 2,       // Высокий
    Urgent = 3      // Срочный
}





