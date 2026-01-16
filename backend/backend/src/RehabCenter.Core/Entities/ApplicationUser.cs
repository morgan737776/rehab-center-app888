using Microsoft.AspNetCore.Identity;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Пользователь системы (Identity)
/// </summary>
public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsHidden { get; set; } = false;
    
    // Связь с персоналом (обратная навигация)
    public Staff? Staff { get; set; }
    
    // Навигационные свойства
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    public UserSettings? UserSettings { get; set; }
}
