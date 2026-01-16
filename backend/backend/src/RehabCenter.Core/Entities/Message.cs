using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Сообщение в беседе
/// </summary>
public class Message : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    
    public Guid SenderId { get; set; }
    public ApplicationUser Sender { get; set; } = null!;
    
    public string Content { get; set; } = string.Empty; // Текст сообщения
    public MessageType Type { get; set; } = MessageType.Text;
    
    // Для файлов и изображений
    public string? FileUrl { get; set; } // URL или путь к файлу
    public string? FileName { get; set; } // Имя файла
    public long? FileSize { get; set; } // Размер файла в байтах
    public string? MimeType { get; set; } // MIME тип файла
    
    // Для пересланных сообщений
    public Guid? ReplyToMessageId { get; set; }
    public Message? ReplyToMessage { get; set; }
    
    // Дата отправки (может отличаться от CreatedAt при отложенной отправке)
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    
    // Дата редактирования
    public DateTime? EditedAt { get; set; }
    public bool IsEdited { get; set; } = false;
    
    // Дата удаления (скрываем базовые свойства для мягкого удаления)
    public new DateTime? DeletedAt { get; set; }
    public new bool IsDeleted { get; set; } = false;
    
    // Для системных сообщений
    public string? SystemAction { get; set; } // Например: "user_joined", "user_left", "group_created"
    
    // Навигационные свойства
    public ICollection<MessageRead> ReadBy { get; set; } = new List<MessageRead>();
    public ICollection<MessageReaction> Reactions { get; set; } = new List<MessageReaction>();
}





