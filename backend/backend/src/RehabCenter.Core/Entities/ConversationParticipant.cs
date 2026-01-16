using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Участник беседы
/// </summary>
public class ConversationParticipant : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    
    // Роль в группе (для групповых бесед)
    public ParticipantRole Role { get; set; } = ParticipantRole.Member;
    
    // Дата добавления в беседу
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    
    // Дата последнего прочитанного сообщения
    public DateTime? LastReadAt { get; set; }
    
    // Количество непрочитанных сообщений
    public int UnreadCount { get; set; } = 0;
    
    // Уведомления включены/выключены
    public bool NotificationsEnabled { get; set; } = true;
    
    // Участник покинул группу
    public DateTime? LeftAt { get; set; }
    public bool IsActive { get; set; } = true; // Активен ли участник в беседе
}





