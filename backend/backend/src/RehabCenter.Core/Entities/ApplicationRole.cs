using Microsoft.AspNetCore.Identity;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Роль пользователя (Identity)
/// </summary>
public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() : base()
    {
    }

    public ApplicationRole(string roleName) : base(roleName)
    {
    }
    
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
