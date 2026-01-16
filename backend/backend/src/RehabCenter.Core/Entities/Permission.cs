using Microsoft.AspNetCore.Identity;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Разрешение (право доступа)
/// </summary>
public class Permission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty; // Например: "patients.view", "admin.users"
    public string DisplayName { get; set; } = string.Empty; // Отображаемое имя: "Просмотр пациентов"
    public string? Description { get; set; }
    public string Category { get; set; } = string.Empty; // Категория: "patients", "admin", "reports"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Навигационные свойства
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

/// <summary>
/// Связь между ролью и разрешением (Many-to-Many)
/// </summary>
public class RolePermission
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public Guid? GrantedBy { get; set; } // Кто предоставил разрешение

    // Навигационные свойства
    public ApplicationRole Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}





