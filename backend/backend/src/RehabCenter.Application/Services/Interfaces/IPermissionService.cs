using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для управления разрешениями
/// </summary>
public interface IPermissionService
{
    /// <summary>
    /// Получить все разрешения
    /// </summary>
    Task<List<Permission>> GetAllPermissionsAsync();

    /// <summary>
    /// Получить разрешения по категории
    /// </summary>
    Task<List<Permission>> GetPermissionsByCategoryAsync(string category);

    /// <summary>
    /// Получить разрешения роли
    /// </summary>
    Task<List<Permission>> GetRolePermissionsAsync(Guid roleId);

    /// <summary>
    /// Назначить разрешения роли
    /// </summary>
    Task AssignPermissionsToRoleAsync(Guid roleId, List<Guid> permissionIds, Guid? grantedBy = null);

    /// <summary>
    /// Удалить разрешения у роли
    /// </summary>
    Task RemovePermissionsFromRoleAsync(Guid roleId, List<Guid> permissionIds);

    /// <summary>
    /// Проверить, имеет ли роль разрешение
    /// </summary>
    Task<bool> RoleHasPermissionAsync(Guid roleId, string permissionName);

    /// <summary>
    /// Проверить, имеет ли пользователь разрешение
    /// </summary>
    Task<bool> UserHasPermissionAsync(Guid userId, string permissionName);
}





