using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class PermissionService : IPermissionService
{
    private readonly RehabCenterDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<PermissionService> _logger;

    public PermissionService(
        RehabCenterDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<PermissionService> logger)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<List<Permission>> GetAllPermissionsAsync()
    {
        return await _context.Permissions
            .OrderBy(p => p.Category)
            .ThenBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<List<Permission>> GetPermissionsByCategoryAsync(string category)
    {
        return await _context.Permissions
            .Where(p => p.Category == category)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<List<Permission>> GetRolePermissionsAsync(Guid roleId)
    {
        return await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .Include(rp => rp.Permission)
            .Select(rp => rp.Permission)
            .ToListAsync();
    }

    public async Task AssignPermissionsToRoleAsync(Guid roleId, List<Guid> permissionIds, Guid? grantedBy = null)
    {
        var existingPermissions = await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .Select(rp => rp.PermissionId)
            .ToListAsync();

        var permissionsToAdd = permissionIds.Except(existingPermissions).ToList();

        foreach (var permissionId in permissionsToAdd)
        {
            var rolePermission = new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionId,
                GrantedAt = DateTime.UtcNow,
                GrantedBy = grantedBy
            };

            _context.RolePermissions.Add(rolePermission);
        }

        await _context.SaveChangesAsync();
    }

    public async Task RemovePermissionsFromRoleAsync(Guid roleId, List<Guid> permissionIds)
    {
        var rolePermissions = await _context.RolePermissions
            .Where(rp => rp.RoleId == roleId && permissionIds.Contains(rp.PermissionId))
            .ToListAsync();

        _context.RolePermissions.RemoveRange(rolePermissions);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> RoleHasPermissionAsync(Guid roleId, string permissionName)
    {
        return await _context.RolePermissions
            .Include(rp => rp.Permission)
            .Where(rp => rp.RoleId == roleId && rp.Permission.Name == permissionName)
            .AnyAsync();
    }

    public async Task<bool> UserHasPermissionAsync(Guid userId, string permissionName)
    {
        // Получаем пользователя
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return false;

        // Получаем роли пользователя через UserManager
        var roleNames = await _userManager.GetRolesAsync(user);
        if (!roleNames.Any())
            return false;

        // Получаем ID ролей
        var roleIds = await _context.Roles
            .Where(r => roleNames.Contains(r.Name ?? ""))
            .Select(r => r.Id)
            .ToListAsync();

        if (!roleIds.Any())
            return false;

        // Проверяем, есть ли хотя бы одна роль пользователя с нужным разрешением
        return await _context.RolePermissions
            .Include(rp => rp.Permission)
            .Where(rp => roleIds.Contains(rp.RoleId) && rp.Permission.Name == permissionName)
            .AnyAsync();
    }
}

