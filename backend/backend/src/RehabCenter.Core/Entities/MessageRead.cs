namespace RehabCenter.Core.Entities;

/// <summary>
/// Статус прочтения сообщения пользователем
/// </summary>
public class MessageRead : BaseEntity
{
    public Guid MessageId { get; set; }
    public Message Message { get; set; } = null!;
    
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    
    // Дата прочтения
    public DateTime ReadAt { get; set; } = DateTime.UtcNow;
}





