using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Беседа (чат) - может быть приватной или групповой
/// </summary>
public class Conversation : BaseEntity
{
    public string Name { get; set; } = string.Empty; // Название (для групповых чатов)
    public ConversationType Type { get; set; } = ConversationType.Private;
    public string? Description { get; set; } // Описание (для групповых чатов)
    
    // Создатель беседы
    public Guid CreatedById { get; set; }
    public ApplicationUser CreatedBy { get; set; } = null!;
    
    // Последнее сообщение (для сортировки списка бесед)
    public DateTime? LastMessageAt { get; set; }
    public string? LastMessagePreview { get; set; }
    
    // Аватар группы (путь к файлу)
    public string? AvatarUrl { get; set; }
    
    // Флаг для массовых рассылок от администрации
    public bool IsBroadcast { get; set; } = false;
    
    // Навигационные свойства
    public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}





