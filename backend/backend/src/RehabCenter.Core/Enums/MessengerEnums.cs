namespace RehabCenter.Core.Enums;

/// <summary>
/// Тип беседы
/// </summary>
public enum ConversationType
{
    Private = 1,    // Приватный чат (1-1)
    Group = 2       // Групповой чат
}

/// <summary>
/// Тип сообщения
/// </summary>
public enum MessageType
{
    Text = 1,       // Текстовое сообщение
    File = 2,       // Файл
    Image = 3,      // Изображение
    System = 4      // Системное сообщение
}

/// <summary>
/// Статус сообщения
/// </summary>
public enum MessageStatus
{
    Sent = 1,       // Отправлено
    Delivered = 2,  // Доставлено
    Read = 3        // Прочитано
}

/// <summary>
/// Роль участника в групповой беседе
/// </summary>
public enum ParticipantRole
{
    Member = 1,     // Участник
    Admin = 2       // Администратор группы
}





