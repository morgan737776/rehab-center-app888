namespace RehabCenter.Core.Entities;

/// <summary>
/// Реакция на сообщение (лайк, эмодзи и т.д.)
/// </summary>
public class MessageReaction : BaseEntity
{
    public Guid MessageId { get; set; }
    public Message Message { get; set; } = null!;
    
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;
    
    /// <summary>
    /// Эмодзи реакции (👍, ❤️, 😄 и т.д.)
    /// </summary>
    public string Emoji { get; set; } = string.Empty;
    
    // CreatedAt наследуется от BaseEntity
}

