namespace RehabCenter.Core.Entities;

/// <summary>
/// Журнал активности пользователя
/// </summary>
public class UserActivityLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Action { get; set; } = string.Empty; // "login", "logout", "password_change", "profile_update"
    public string? Description { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? EntityType { get; set; } // Тип сущности, с которой работали
    public Guid? EntityId { get; set; } // ID сущности

    // Навигационные свойства
    public ApplicationUser User { get; set; } = null!;
}





