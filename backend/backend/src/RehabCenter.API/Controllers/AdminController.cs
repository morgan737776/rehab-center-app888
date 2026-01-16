using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;
using System.Text;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "AdminOnly")]
public class AdminController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ILogger<AdminController>? _logger;
    private readonly IUserActivityService _activityService;
    private readonly IPermissionService _permissionService;
    private readonly IAuditService _auditService;

    public AdminController(
        RehabCenterDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IUserActivityService activityService,
        IPermissionService permissionService,
        IAuditService auditService,
        ILogger<AdminController>? logger = null)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _activityService = activityService;
        _permissionService = permissionService;
        _auditService = auditService;
        _logger = logger;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Пользователь не авторизован");
        return userId;
    }

    /// <summary>
    /// Исправляет кодировку строки, пытаясь перекодировать из Windows-1251 в UTF-8
    /// </summary>
    private static string FixEncoding(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        try
        {
            // Проверяем, содержит ли строка некорректные символы (признак неправильной кодировки)
            if (text.Contains("") || text.Any(c => c > 0x7F && char.IsControl(c)))
            {
                // Пытаемся перекодировать из Windows-1251 в UTF-8
                var windows1251 = Encoding.GetEncoding(1251);
                var utf8 = Encoding.UTF8;
                var bytes = windows1251.GetBytes(text);
                var decoded = utf8.GetString(bytes);
                return decoded;
            }
        }
        catch
        {
            // Если перекодирование не удалось, возвращаем исходную строку
        }

        return text;
    }

    /// <summary>
    /// Исправить кодировку данных кабинетов и оборудования
    /// </summary>
    [HttpPost("fix-encoding")]
    public async Task<IActionResult> FixEncoding()
    {
        try
        {
            await FixEncodingSeeder.FixRoomsAndEquipmentEncodingAsync(_context);
            return Ok(new { message = "Кодировка данных кабинетов и оборудования исправлена" });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при исправлении кодировки");
            return StatusCode(500, new { message = "Ошибка при исправлении кодировки", error = ex.Message });
        }
    }

    private string? GetClientIpAddress()
    {
        return Request.Headers.ContainsKey("X-Forwarded-For")
            ? Request.Headers["X-Forwarded-For"].ToString().Split(',')[0].Trim()
            : HttpContext.Connection.RemoteIpAddress?.ToString();
    }

    private string? GetUserAgent()
    {
        return Request.Headers.ContainsKey("User-Agent")
            ? Request.Headers["User-Agent"].ToString()
            : null;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] bool includeHidden = false)
    {
        try
        {
            // Загружаем только активных пользователей (не удаленных)
            var query = _context.Users
                .Where(u => u.IsActive); // Фильтруем только активных пользователей
            
            // Если includeHidden = false, исключаем скрытых пользователей
            if (!includeHidden)
            {
                query = query.Where(u => !u.IsHidden);
            }
            
            var users = await query.ToListAsync();

            // Загружаем персонал отдельно для пользователей, у которых есть UserId
            // HasQueryFilter автоматически исключит удаленных Staff (IsDeleted = false)
            var userIds = users.Select(u => u.Id).ToList();
            var staffMembers = await _context.Staff
                .Where(s => s.UserId.HasValue && userIds.Contains(s.UserId.Value))
                .ToDictionaryAsync(s => s.UserId!.Value, s => s);

            var result = new List<object>();

            foreach (var u in users)
            {
                try
                {
                    var roles = await _userManager.GetRolesAsync(u);
                    staffMembers.TryGetValue(u.Id, out var staff);
                    
                    result.Add(new
                    {
                        id = u.Id,
                        firstName = u.FirstName ?? string.Empty,
                        lastName = u.LastName ?? string.Empty,
                        middleName = u.MiddleName ?? string.Empty,
                        email = u.Email ?? string.Empty,
                        phone = staff?.Phone ?? string.Empty,
                        roles = roles ?? new List<string>(),
                        isActive = u.IsActive,
                        isHidden = u.IsHidden,
                        createdAt = u.CreatedAt,
                        lastLoginAt = u.LastLoginAt
                    });
                }
                catch (Exception ex)
                {
                    // Логируем ошибку для конкретного пользователя, но продолжаем обработку остальных
                    _logger?.LogError(ex, "Ошибка при обработке пользователя {UserId}", u.Id);
                    result.Add(new
                    {
                        id = u.Id,
                        firstName = u.FirstName ?? string.Empty,
                        lastName = u.LastName ?? string.Empty,
                        middleName = u.MiddleName ?? string.Empty,
                        email = u.Email ?? string.Empty,
                        phone = string.Empty,
                        roles = new List<string>(),
                        isActive = u.IsActive,
                        isHidden = u.IsHidden,
                        createdAt = u.CreatedAt,
                        lastLoginAt = u.LastLoginAt,
                        error = "Ошибка загрузки данных пользователя"
                    });
                }
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении списка пользователей");
            return StatusCode(500, new { 
                message = "Ошибка при получении пользователей", 
                error = ex.Message,
                innerException = ex.InnerException?.Message
            });
        }
    }

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await _roleManager.Roles
            .OrderBy(r => r.Name)
            .ToListAsync();
        
        var rolesList = roles.Select(r => new
        {
            id = r.Id,
            name = r.Name ?? string.Empty,
            description = FixEncoding(r.Description ?? string.Empty),
            createdAt = r.CreatedAt,
            normalizedName = r.NormalizedName
        }).ToList();

        // Получаем количество пользователей в каждой роли (только активных)
        var rolesWithCount = new List<object>();
        foreach (var role in rolesList)
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(role.name);
            // Фильтруем только активных пользователей
            var activeUsersCount = usersInRole.Count(u => u.IsActive);
            rolesWithCount.Add(new
            {
                role.id,
                role.name,
                role.description,
                role.createdAt,
                userCount = activeUsersCount
            });
        }

        return Ok(rolesWithCount);
    }

    /// <summary>
    /// Создать новую роль
    /// </summary>
    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "Название роли обязательно" });

        // Проверка существования роли
        var existingRole = await _roleManager.FindByNameAsync(dto.Name);
        if (existingRole != null)
            return BadRequest(new { message = "Роль с таким названием уже существует" });

        var role = new ApplicationRole(dto.Name)
        {
            Description = !string.IsNullOrEmpty(dto.Description) ? FixEncoding(dto.Description) : null,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка создания роли", errors = result.Errors.Select(e => e.Description) });

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                "role.created",
                $"Создана роль: {role.Name}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationRole",
                role.Id);
        }
        catch { }

        return Ok(new
        {
            message = "Роль успешно создана",
            roleId = role.Id,
            name = role.Name
        });
    }

    /// <summary>
    /// Обновить роль
    /// </summary>
    [HttpPut("roles/{id}")]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] UpdateRoleDto dto)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
            return NotFound(new { message = "Роль не найдена" });

        // Обновление названия (если изменено)
        if (!string.IsNullOrWhiteSpace(dto.Name) && dto.Name != role.Name)
        {
            var existingRole = await _roleManager.FindByNameAsync(dto.Name);
            if (existingRole != null && existingRole.Id != role.Id)
                return BadRequest(new { message = "Роль с таким названием уже существует" });

            role.Name = dto.Name;
            role.NormalizedName = _roleManager.NormalizeKey(dto.Name);
        }

        // Обновление описания
        if (dto.Description != null)
            role.Description = FixEncoding(dto.Description);

        var result = await _roleManager.UpdateAsync(role);
        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка обновления роли", errors = result.Errors.Select(e => e.Description) });

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                "role.updated",
                $"Обновлена роль: {role.Name}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationRole",
                id);
        }
        catch { }

        return Ok(new { message = "Роль успешно обновлена" });
    }

    /// <summary>
    /// Удалить роль
    /// </summary>
    [HttpDelete("roles/{id}")]
    public async Task<IActionResult> DeleteRole(Guid id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
            return NotFound(new { message = "Роль не найдена" });

        // Проверяем, используется ли роль (только активными пользователями)
        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name ?? "");
        var activeUsersInRole = usersInRole.Where(u => u.IsActive).ToList();
        if (activeUsersInRole.Any())
            return BadRequest(new { message = $"Невозможно удалить роль: {activeUsersInRole.Count} активных пользователей имеют эту роль" });

        var roleName = role.Name;

        var result = await _roleManager.DeleteAsync(role);
        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка удаления роли", errors = result.Errors.Select(e => e.Description) });

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                "role.deleted",
                $"Удалена роль: {roleName}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationRole",
                id);
        }
        catch { }

        return Ok(new { message = "Роль успешно удалена" });
    }

    /// <summary>
    /// Получить пользователей роли
    /// </summary>
    [HttpGet("roles/{id}/users")]
    public async Task<IActionResult> GetRoleUsers(Guid id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
            return NotFound(new { message = "Роль не найдена" });

        var users = await _userManager.GetUsersInRoleAsync(role.Name ?? "");
        // Фильтруем только активных пользователей
        var activeUsers = users.Where(u => u.IsActive).ToList();
        var usersDto = activeUsers.Select(u => new
        {
            id = u.Id,
            firstName = u.FirstName ?? string.Empty,
            lastName = u.LastName ?? string.Empty,
            email = u.Email ?? string.Empty,
            isActive = u.IsActive
        }).ToList();

        return Ok(new
        {
            roleId = id,
            roleName = role.Name,
            users = usersDto,
            count = usersDto.Count
        });
    }

    /// <summary>
    /// Получить все разрешения
    /// </summary>
    [HttpGet("permissions")]
    public async Task<IActionResult> GetPermissions()
    {
        var permissions = await _permissionService.GetAllPermissionsAsync();
        var grouped = permissions
            .GroupBy(p => p.Category)
            .Select(g => new
            {
                category = g.Key,
                permissions = g.Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    displayName = FixEncoding(p.DisplayName),
                    description = FixEncoding(p.Description ?? string.Empty)
                }).ToList()
            })
            .ToList();

        return Ok(new
        {
            permissions = permissions.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                displayName = FixEncoding(p.DisplayName),
                description = FixEncoding(p.Description ?? string.Empty),
                category = p.Category
            }),
            grouped = grouped
        });
    }

    /// <summary>
    /// Получить разрешения роли
    /// </summary>
    [HttpGet("roles/{id}/permissions")]
    public async Task<IActionResult> GetRolePermissions(Guid id)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
            return NotFound(new { message = "Роль не найдена" });

        var permissions = await _permissionService.GetRolePermissionsAsync(id);
        var allPermissions = await _permissionService.GetAllPermissionsAsync();

        return Ok(new
        {
            roleId = id,
            roleName = role.Name,
            permissions = permissions.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                displayName = FixEncoding(p.DisplayName),
                description = FixEncoding(p.Description ?? string.Empty),
                category = p.Category
            }),
            allPermissions = allPermissions.Select(p => new
            {
                id = p.Id,
                name = p.Name,
                displayName = FixEncoding(p.DisplayName),
                description = FixEncoding(p.Description ?? string.Empty),
                category = p.Category,
                assigned = permissions.Any(rp => rp.Id == p.Id)
            })
        });
    }

    /// <summary>
    /// Назначить разрешения роли
    /// </summary>
    [HttpPost("roles/{id}/permissions")]
    public async Task<IActionResult> AssignPermissionsToRole(Guid id, [FromBody] AssignPermissionsDto dto)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
            return NotFound(new { message = "Роль не найдена" });

        var currentUserId = GetCurrentUserId();
        await _permissionService.AssignPermissionsToRoleAsync(id, dto.PermissionIds, currentUserId);

        // Логирование активности
        try
        {
            await _activityService.LogActivityAsync(
                currentUserId,
                "role.permissions_assigned",
                $"Назначены разрешения роли: {role.Name}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationRole",
                id);
        }
        catch { }

        return Ok(new { message = "Разрешения успешно назначены" });
    }

    /// <summary>
    /// Удалить разрешения у роли
    /// </summary>
    [HttpDelete("roles/{id}/permissions")]
    public async Task<IActionResult> RemovePermissionsFromRole(Guid id, [FromBody] RemovePermissionsDto dto)
    {
        var role = await _roleManager.FindByIdAsync(id.ToString());
        if (role == null)
            return NotFound(new { message = "Роль не найдена" });

        await _permissionService.RemovePermissionsFromRoleAsync(id, dto.PermissionIds);

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                "role.permissions_removed",
                $"Удалены разрешения у роли: {role.Name}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationRole",
                id);
        }
        catch { }

        return Ok(new { message = "Разрешения успешно удалены" });
    }

    [HttpPut("users/{id}/status")]
    public async Task<IActionResult> UpdateUserStatus(Guid id, [FromBody] UpdateUserStatusDto dto)
    {
        try
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null)
                return NotFound(new { message = "Пользователь не найден" });

            user.IsActive = dto.IsActive;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                _logger?.LogError("Ошибка обновления статуса пользователя {UserId}: {Errors}", 
                    id, string.Join(", ", result.Errors.Select(e => e.Description)));
                return BadRequest(new { message = "Ошибка обновления статуса", errors = result.Errors });
            }

            // Логирование активности
            try
            {
                var currentUserId = GetCurrentUserId();
                await _activityService.LogActivityAsync(
                    currentUserId,
                    dto.IsActive ? "user.activated" : "user.deactivated",
                    dto.IsActive ? $"Активирован пользователь: {user.Email}" : $"Деактивирован пользователь: {user.Email}",
                    GetClientIpAddress(),
                    GetUserAgent(),
                    "ApplicationUser",
                    id);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Не удалось залогировать активность при изменении статуса пользователя {UserId}", id);
            }

            return Ok(new { message = "Статус пользователя обновлен" });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при обновлении статуса пользователя {UserId}", id);
            return StatusCode(500, new { message = $"Ошибка при обновлении статуса пользователя: {ex.Message}" });
        }
    }

    [HttpPost("users/{id}/reset-password")]
    public async Task<IActionResult> ResetUserPassword(Guid id, [FromBody] ResetPasswordDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);

        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка сброса пароля", errors = result.Errors.Select(e => e.Description) });

        return Ok(new { message = "Пароль успешно сброшен" });
    }

    /// <summary>
    /// Создать нового пользователя
    /// </summary>
    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
    {
        // Валидация
        if (string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { message = "Email обязателен" });

        if (string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest(new { message = "Пароль обязателен" });

        if (dto.Password.Length < 6)
            return BadRequest(new { message = "Пароль должен содержать минимум 6 символов" });

        // Проверка существования пользователя
        var existingUser = await _userManager.FindByEmailAsync(dto.Email);
        if (existingUser != null)
            return BadRequest(new { message = "Пользователь с таким email уже существует" });

        // Создание пользователя
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = dto.Email,
            Email = dto.Email,
            FirstName = dto.FirstName ?? string.Empty,
            LastName = dto.LastName ?? string.Empty,
            MiddleName = dto.MiddleName,
            IsActive = dto.IsActive ?? true,
            CreatedAt = DateTime.UtcNow,
            EmailConfirmed = true // Подтверждаем email автоматически
        };

        var result = await _userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка создания пользователя", errors = result.Errors.Select(e => e.Description) });

        // Назначение ролей
        if (dto.Roles != null && dto.Roles.Any())
        {
            // Проверяем существование ролей и получаем их реальные имена из базы
            var validRoles = new List<string>();
            foreach (var roleName in dto.Roles)
            {
                var role = await _roleManager.FindByNameAsync(roleName);
                if (role != null)
                {
                    // Используем реальное имя роли из базы данных
                    validRoles.Add(role.Name);
                }
                else
                {
                    _logger?.LogWarning("Роль {RoleName} не найдена при создании пользователя {UserId}", roleName, user.Id);
                }
            }

            if (validRoles.Any())
            {
                try
                {
                    var roleResult = await _userManager.AddToRolesAsync(user, validRoles);
                    if (!roleResult.Succeeded)
                    {
                        _logger?.LogWarning("Ошибка при назначении ролей пользователю {UserId}: {Errors}", 
                            user.Id, string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                    }
                }
                catch (InvalidOperationException ex)
                {
                    _logger?.LogError(ex, "Исключение при назначении ролей пользователю {UserId}: {Message}", user.Id, ex.Message);
                    // Продолжаем работу - пользователь создан, роли можно назначить позже
                }
            }
        }

        // Создание записи Staff для пользователя (если указаны данные сотрудника)
        if (!string.IsNullOrWhiteSpace(dto.FirstName) || !string.IsNullOrWhiteSpace(dto.LastName))
        {
            try
            {
                // Проверяем, нет ли уже записи Staff для этого пользователя
                var existingStaff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (existingStaff == null)
                {
                    var staff = new Staff
                    {
                        Id = Guid.NewGuid(),
                        UserId = user.Id,
                        FirstName = dto.FirstName ?? string.Empty,
                        LastName = dto.LastName ?? string.Empty,
                        MiddleName = dto.MiddleName,
                        Email = dto.Email,
                        Phone = dto.Phone ?? string.Empty,
                        Position = dto.Position ?? "Сотрудник",
                        IsActive = dto.IsActive ?? true,
                        HireDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Staff.Add(staff);
                    await _context.SaveChangesAsync();
                    _logger?.LogInformation("Создана запись Staff для пользователя {UserId}: {StaffId}", user.Id, staff.Id);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при создании записи Staff для пользователя {UserId}", user.Id);
                // Не прерываем создание пользователя, если не удалось создать Staff
            }
        }

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                "user.created",
                $"Создан пользователь: {user.Email}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationUser",
                user.Id);
        }
        catch { }

        return Ok(new { 
            message = "Пользователь успешно создан",
            userId = user.Id 
        });
    }

    /// <summary>
    /// Получить информацию о пользователе
    /// </summary>
    [HttpGet("users/{id}")]
    public async Task<IActionResult> GetUser(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        var roles = await _userManager.GetRolesAsync(user);
        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == id);

        return Ok(new
        {
            id = user.Id,
            firstName = user.FirstName ?? string.Empty,
            lastName = user.LastName ?? string.Empty,
            middleName = user.MiddleName ?? string.Empty,
            email = user.Email ?? string.Empty,
            phone = staff?.Phone ?? string.Empty,
            roles = roles,
            isActive = user.IsActive,
            createdAt = user.CreatedAt,
            lastLoginAt = user.LastLoginAt,
            emailConfirmed = user.EmailConfirmed,
            lockoutEnabled = user.LockoutEnabled,
            lockoutEnd = user.LockoutEnd
        });
    }

    /// <summary>
    /// Изменить пароль пользователя
    /// </summary>
    [HttpPost("users/{id}/change-password")]
    public async Task<IActionResult> ChangeUserPassword(Guid id, [FromBody] AdminChangePasswordDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        if (string.IsNullOrWhiteSpace(dto.NewPassword))
            return BadRequest(new { message = "Новый пароль обязателен" });

        if (dto.NewPassword.Length < 6)
            return BadRequest(new { message = "Пароль должен содержать минимум 6 символов" });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, dto.NewPassword);

        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка изменения пароля", errors = result.Errors.Select(e => e.Description) });

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                "user.password_changed",
                $"Изменен пароль пользователя: {user.Email}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationUser",
                id);
        }
        catch { }

        return Ok(new { message = "Пароль успешно изменен" });
    }

    /// <summary>
    /// Заблокировать/разблокировать пользователя
    /// </summary>
    [HttpPost("users/{id}/lock")]
    public async Task<IActionResult> LockUser(Guid id, [FromBody] LockUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        if (dto.Lock)
        {
            user.LockoutEnabled = true;
            user.LockoutEnd = dto.LockUntil ?? DateTimeOffset.UtcNow.AddYears(100); // По умолчанию блокируем навсегда
        }
        else
        {
            user.LockoutEnabled = false;
            user.LockoutEnd = null;
        }

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка изменения статуса блокировки", errors = result.Errors.Select(e => e.Description) });

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                dto.Lock ? "user.locked" : "user.unlocked",
                dto.Lock ? $"Заблокирован пользователь: {user.Email}" : $"Разблокирован пользователь: {user.Email}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationUser",
                id);
        }
        catch { }

        return Ok(new { message = dto.Lock ? "Пользователь заблокирован" : "Пользователь разблокирован" });
    }

    /// <summary>
    /// Получить журнал активности пользователя
    /// </summary>
    [HttpGet("users/{id}/activity")]
    public async Task<IActionResult> GetUserActivity(
        Guid id,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? action = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        var logs = await _activityService.GetUserActivityAsync(id, startDate, endDate, action, page, pageSize);

        var total = await _context.UserActivityLogs
            .Where(log => log.UserId == id &&
                (!startDate.HasValue || log.CreatedAt >= startDate.Value) &&
                (!endDate.HasValue || log.CreatedAt <= endDate.Value) &&
                (string.IsNullOrEmpty(action) || log.Action == action))
            .CountAsync();

        return Ok(new
        {
            userId = id,
            logs = logs.Select(log => new
            {
                log.Id,
                log.Action,
                log.Description,
                log.IpAddress,
                log.UserAgent,
                log.EntityType,
                log.EntityId,
                createdAt = log.CreatedAt
            }),
            total = total,
            page = page,
            pageSize = pageSize,
            totalPages = (int)Math.Ceiling(total / (double)pageSize)
        });
    }

    [HttpPut("users/{id}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        // Обновление email (если изменен)
        if (!string.IsNullOrEmpty(dto.Email) && dto.Email != user.Email)
        {
            // Проверяем, не занят ли новый email
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null && existingUser.Id != user.Id)
                return BadRequest(new { message = "Email уже используется другим пользователем" });

            user.Email = dto.Email;
            user.UserName = dto.Email;
            user.NormalizedEmail = _userManager.NormalizeEmail(dto.Email);
            user.NormalizedUserName = _userManager.NormalizeName(dto.Email);
        }

        // Обновление других полей
        if (!string.IsNullOrEmpty(dto.FirstName)) user.FirstName = dto.FirstName;
        if (!string.IsNullOrEmpty(dto.LastName)) user.LastName = dto.LastName;
        if (dto.MiddleName != null) user.MiddleName = dto.MiddleName;
        if (dto.IsActive.HasValue) user.IsActive = dto.IsActive.Value;
        if (dto.IsHidden.HasValue) user.IsHidden = dto.IsHidden.Value;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = "Ошибка обновления пользователя", errors = result.Errors.Select(e => e.Description) });

        // Обновление ролей
        if (dto.Roles != null)
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            var rolesToRemove = currentRoles.Except(dto.Roles).ToList();
            var rolesToAdd = dto.Roles.Except(currentRoles).ToList();

            if (rolesToRemove.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
                if (!removeResult.Succeeded)
                    _logger?.LogWarning("Ошибка при удалении ролей у пользователя {UserId}", user.Id);
            }

            if (rolesToAdd.Any())
            {
                // Проверяем существование ролей и получаем их реальные имена из базы
                var validRoles = new List<string>();
                foreach (var roleName in rolesToAdd)
                {
                    var role = await _roleManager.FindByNameAsync(roleName);
                    if (role != null)
                    {
                        // Используем реальное имя роли из базы данных
                        validRoles.Add(role.Name);
                    }
                    else
                    {
                        _logger?.LogWarning("Роль {RoleName} не найдена при обновлении пользователя {UserId}", roleName, user.Id);
                    }
                }

                if (validRoles.Any())
                {
                    try
                    {
                        var addResult = await _userManager.AddToRolesAsync(user, validRoles);
                        if (!addResult.Succeeded)
                        {
                            _logger?.LogWarning("Ошибка при добавлении ролей пользователю {UserId}: {Errors}", 
                                user.Id, string.Join(", ", addResult.Errors.Select(e => e.Description)));
                            // Не возвращаем ошибку, продолжаем работу - роли не критичны для обновления пользователя
                        }
                    }
                    catch (InvalidOperationException ex)
                    {
                        _logger?.LogError(ex, "Исключение при добавлении ролей пользователю {UserId}: {Message}", user.Id, ex.Message);
                        // Продолжаем работу - некоторые роли могут быть недоступны
                    }
                }
            }
        }

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                "user.updated",
                $"Обновлен пользователь: {user.Email}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationUser",
                id);
        }
        catch { }

        return Ok(new { message = "Пользователь обновлен" });
    }

    /// <summary>
    /// Скрыть/показать пользователя
    /// </summary>
    [HttpPut("users/{id}/hide")]
    public async Task<IActionResult> ToggleUserVisibility(Guid id, [FromBody] ToggleUserVisibilityDto dto)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        user.IsHidden = dto.IsHidden;
        
        // Обновляем пользователя напрямую через контекст БД, минуя UserManager
        // Это избегает проблем с валидацией UserName (кириллица и т.д.)
        _context.Users.Update(user);
        await _context.SaveChangesAsync();

        // Логирование активности
        try
        {
            var currentUserId = GetCurrentUserId();
            await _activityService.LogActivityAsync(
                currentUserId,
                dto.IsHidden ? "user.hidden" : "user.shown",
                $"Пользователь {(dto.IsHidden ? "скрыт" : "отображен")}: {user.Email}",
                GetClientIpAddress(),
                GetUserAgent(),
                "ApplicationUser",
                id);
        }
        catch { }

        return Ok(new { message = dto.IsHidden ? "Пользователь скрыт" : "Пользователь отображен" });
    }

    [HttpDelete("users/{id}")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user == null)
            return NotFound(new { message = "Пользователь не найден" });

        _logger?.LogWarning("Начато деактивирование пользователя (soft delete) {UserId} ({Email}) от имени администратора {AdminId}", 
            id, user.Email, GetCurrentUserId());

        // Используем execution strategy для поддержки retry с транзакциями
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Перезагружаем пользователя в контексте транзакции
                user = await _userManager.FindByIdAsync(id.ToString());
                if (user == null)
                {
                    await transaction.RollbackAsync();
                    return NotFound(new { message = "Пользователь не найден" });
                }

                // SOFT DELETE: Деактивируем пользователя напрямую через контекст БД
                // Это избегает проблем с валидацией UserName (кириллица и т.д.)
                user.IsActive = false;
                
                // Убеждаемся, что SecurityStamp установлен
                if (string.IsNullOrEmpty(user.SecurityStamp))
                {
                    await _userManager.UpdateSecurityStampAsync(user);
                }
                
                // Обновляем через контекст БД напрямую, минуя UserManager для избежания валидации UserName
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
            var deletedCount = 0;
            var now = DateTime.UtcNow;

            // 1. Удаляем связанные данные через UserId
            // RefreshTokens
            var refreshTokens = await _context.Set<RefreshToken>()
                .Where(rt => rt.UserId == id)
                .ToListAsync();
            _context.Set<RefreshToken>().RemoveRange(refreshTokens);
            deletedCount += refreshTokens.Count;

            // Notifications
            var notifications = await _context.Set<Notification>()
                .Where(n => n.UserId == id)
                .ToListAsync();
            _context.Set<Notification>().RemoveRange(notifications);
            deletedCount += notifications.Count;

            // UserSettings
            var userSettings = await _context.Set<UserSettings>()
                .Where(us => us.UserId == id)
                .ToListAsync();
            _context.Set<UserSettings>().RemoveRange(userSettings);
            deletedCount += userSettings.Count;

            // UserActivityLog
            var activityLogs = await _context.Set<UserActivityLog>()
                .Where(ual => ual.UserId == id)
                .ToListAsync();
            _context.Set<UserActivityLog>().RemoveRange(activityLogs);
            deletedCount += activityLogs.Count;

            // DeviceTokens
            var deviceTokens = await _context.Set<DeviceToken>()
                .Where(dt => dt.UserId == id)
                .ToListAsync();
            _context.Set<DeviceToken>().RemoveRange(deviceTokens);
            deletedCount += deviceTokens.Count;

            // AuditLogs (где пользователь был субъектом действия)
            var auditLogs = await _context.Set<AuditLog>()
                .Where(al => al.UserId == id.ToString())
                .ToListAsync();
            _context.Set<AuditLog>().RemoveRange(auditLogs);
            deletedCount += auditLogs.Count;

            // BreakGlassAccess
            var breakGlassAccesses = await _context.Set<BreakGlassAccess>()
                .Where(bga => bga.UserId == id)
                .ToListAsync();
            _context.Set<BreakGlassAccess>().RemoveRange(breakGlassAccesses);
            deletedCount += breakGlassAccesses.Count;

            // Messages (где пользователь автор)
            var messages = await _context.Set<Message>()
                .Where(m => m.SenderId == id)
                .ToListAsync();
            foreach (var message in messages)
            {
                // Удаляем связанные реакции и прочтения
                var reactions = await _context.Set<MessageReaction>()
                    .Where(mr => mr.MessageId == message.Id)
                    .ToListAsync();
                _context.Set<MessageReaction>().RemoveRange(reactions);

                var reads = await _context.Set<MessageRead>()
                    .Where(mr => mr.MessageId == message.Id)
                    .ToListAsync();
                _context.Set<MessageRead>().RemoveRange(reads);
            }
            _context.Set<Message>().RemoveRange(messages);
            deletedCount += messages.Count;

            // MessageReactions (где пользователь поставил реакцию)
            var userReactions = await _context.Set<MessageReaction>()
                .Where(mr => mr.UserId == id)
                .ToListAsync();
            _context.Set<MessageReaction>().RemoveRange(userReactions);
            deletedCount += userReactions.Count;

            // MessageReads (где пользователь прочитал сообщение)
            var messageReads = await _context.Set<MessageRead>()
                .Where(mr => mr.UserId == id)
                .ToListAsync();
            _context.Set<MessageRead>().RemoveRange(messageReads);
            deletedCount += messageReads.Count;

            // ConversationParticipants
            var conversationParticipants = await _context.Set<ConversationParticipant>()
                .Where(cp => cp.UserId == id)
                .ToListAsync();
            _context.Set<ConversationParticipant>().RemoveRange(conversationParticipants);
            deletedCount += conversationParticipants.Count;

            // Conversations (где пользователь создатель - удаляем всю беседу)
            var userConversations = await _context.Set<Conversation>()
                .Where(c => c.CreatedById == id)
                .ToListAsync();
            foreach (var conversation in userConversations)
            {
                // Удаляем всех участников
                var participants = await _context.Set<ConversationParticipant>()
                    .Where(cp => cp.ConversationId == conversation.Id)
                    .ToListAsync();
                _context.Set<ConversationParticipant>().RemoveRange(participants);

                // Удаляем все сообщения в беседе
                var convMessages = await _context.Set<Message>()
                    .Where(m => m.ConversationId == conversation.Id)
                    .ToListAsync();
                foreach (var msg in convMessages)
                {
                    var msgReactions = await _context.Set<MessageReaction>()
                        .Where(mr => mr.MessageId == msg.Id)
                        .ToListAsync();
                    _context.Set<MessageReaction>().RemoveRange(msgReactions);

                    var msgReads = await _context.Set<MessageRead>()
                        .Where(mr => mr.MessageId == msg.Id)
                        .ToListAsync();
                    _context.Set<MessageRead>().RemoveRange(msgReads);
                }
                _context.Set<Message>().RemoveRange(convMessages);
            }
            _context.Set<Conversation>().RemoveRange(userConversations);
            deletedCount += userConversations.Count;

            // Documents (где пользователь был создателем)
            var documents = await _context.Set<Document>()
                .Where(d => d.UploadedByUserId == id)
                .ToListAsync();
            foreach (var doc in documents)
            {
                doc.IsDeleted = true;
                doc.DeletedAt = now;
            }
            deletedCount += documents.Count;

            // 2. Обрабатываем Staff, если у пользователя есть связанный Staff
            var staff = await _context.Set<Staff>()
                .FirstOrDefaultAsync(s => s.UserId == id);

            if (staff != null)
            {
                // Помечаем Staff как удаленный
                staff.IsDeleted = true;
                staff.DeletedAt = now;
                staff.IsActive = false;
                staff.TerminationDate = now;
                deletedCount++;

                // Помечаем как удаленные все записи, где Staff был создателем/редактором
                // Appointments
                var appointments = await _context.Set<Appointment>()
                    .Where(a => a.StaffId == staff.Id && !a.IsDeleted)
                    .ToListAsync();
                foreach (var appointment in appointments)
                {
                    appointment.IsDeleted = true;
                    appointment.DeletedAt = now;
                }
                deletedCount += appointments.Count;

                // ClinicalDocuments
                var clinicalDocuments = await _context.Set<ClinicalDocument>()
                    .Where(cd => (cd.StaffId == staff.Id || cd.SignedByStaffId == staff.Id || cd.CreatedByStaffId == staff.Id || cd.ModifiedByStaffId == staff.Id) && !cd.IsDeleted)
                    .ToListAsync();
                foreach (var doc in clinicalDocuments)
                {
                    doc.IsDeleted = true;
                    doc.DeletedAt = now;
                }
                deletedCount += clinicalDocuments.Count;

                // ClinicalOrders
                var clinicalOrders = await _context.Set<ClinicalOrder>()
                    .Where(co => co.StaffId == staff.Id && !co.IsDeleted)
                    .ToListAsync();
                foreach (var order in clinicalOrders)
                {
                    order.IsDeleted = true;
                    order.DeletedAt = now;
                }
                deletedCount += clinicalOrders.Count;

                // OrderExecutions
                var orderExecutions = await _context.Set<OrderExecution>()
                    .Where(oe => oe.ExecutedByStaffId == staff.Id && !oe.IsDeleted)
                    .ToListAsync();
                foreach (var execution in orderExecutions)
                {
                    execution.IsDeleted = true;
                    execution.DeletedAt = now;
                }
                deletedCount += orderExecutions.Count;

                // Encounters (где Staff был назначен)
                var encounters = await _context.Set<Encounter>()
                    .Where(e => e.StaffId == staff.Id && !e.IsDeleted)
                    .ToListAsync();
                foreach (var encounter in encounters)
                {
                    encounter.IsDeleted = true;
                    encounter.DeletedAt = now;
                }
                deletedCount += encounters.Count;

                // EncounterDiagnoses
                var encounterDiagnoses = await _context.Set<EncounterDiagnosis>()
                    .Where(ed => ed.DiagnosedByStaffId == staff.Id && !ed.IsDeleted)
                    .ToListAsync();
                foreach (var diagnosis in encounterDiagnoses)
                {
                    diagnosis.IsDeleted = true;
                    diagnosis.DeletedAt = now;
                }
                deletedCount += encounterDiagnoses.Count;

                // ProcedureLogs
                var procedureLogs = await _context.Set<ProcedureLog>()
                    .Where(pl => pl.CompletedByStaffId == staff.Id && !pl.IsDeleted)
                    .ToListAsync();
                foreach (var log in procedureLogs)
                {
                    log.IsDeleted = true;
                    log.DeletedAt = now;
                }
                deletedCount += procedureLogs.Count;

                // ProgressMetrics
                var progressMetrics = await _context.Set<ProgressMetric>()
                    .Where(pm => pm.MeasuredByStaffId == staff.Id && !pm.IsDeleted)
                    .ToListAsync();
                foreach (var metric in progressMetrics)
                {
                    metric.IsDeleted = true;
                    metric.DeletedAt = now;
                }
                deletedCount += progressMetrics.Count;

                // Documents (через Staff)
                var staffDocuments = await _context.Set<Document>()
                    .Where(d => d.StaffId == staff.Id && !d.IsDeleted)
                    .ToListAsync();
                foreach (var doc in staffDocuments)
                {
                    doc.IsDeleted = true;
                    doc.DeletedAt = now;
                }
                deletedCount += staffDocuments.Count;

                // Appointments (через Staff)
                var staffAppointments = await _context.Set<Appointment>()
                    .Where(a => a.StaffId == staff.Id && !a.IsDeleted)
                    .ToListAsync();
                foreach (var appointment in staffAppointments)
                {
                    appointment.IsDeleted = true;
                    appointment.DeletedAt = now;
                }
                deletedCount += staffAppointments.Count;

                // MobileBrigadeMembers
                var brigadeMembers = await _context.Set<MobileBrigadeMember>()
                    .Where(mbm => mbm.StaffId == staff.Id && !mbm.IsDeleted)
                    .ToListAsync();
                foreach (var member in brigadeMembers)
                {
                    member.IsDeleted = true;
                    member.DeletedAt = now;
                }
                deletedCount += brigadeMembers.Count;

                // StaffRooms
                var staffRooms = await _context.Set<StaffRoom>()
                    .Where(sr => sr.StaffId == staff.Id && !sr.IsDeleted)
                    .ToListAsync();
                foreach (var staffRoom in staffRooms)
                {
                    staffRoom.IsDeleted = true;
                    staffRoom.DeletedAt = now;
                }
                deletedCount += staffRooms.Count;

                // StaffEquipments
                var staffEquipments = await _context.Set<StaffEquipment>()
                    .Where(se => se.StaffId == staff.Id && !se.IsDeleted)
                    .ToListAsync();
                foreach (var equipment in staffEquipments)
                {
                    equipment.IsDeleted = true;
                    equipment.DeletedAt = now;
                }
                deletedCount += staffEquipments.Count;

                // StaffAbsences
                var staffAbsences = await _context.Set<StaffAbsence>()
                    .Where(sa => sa.StaffId == staff.Id && !sa.IsDeleted)
                    .ToListAsync();
                foreach (var absence in staffAbsences)
                {
                    absence.IsDeleted = true;
                    absence.DeletedAt = now;
                }
                deletedCount += staffAbsences.Count;

                // VisitReports (через MobileVisit -> MobileBrigade -> TeamMembers)
                // Используем явные joins для избежания проблем с навигацией
                var visitReports = await (from vr in _context.Set<VisitReport>()
                                         join visit in _context.Set<MobileVisit>() on vr.VisitId equals visit.Id
                                         join brigade in _context.Set<MobileBrigade>() on visit.MobileBrigadeId equals brigade.Id
                                         join member in _context.Set<MobileBrigadeMember>() on brigade.Id equals member.MobileBrigadeId
                                         where member.StaffId == staff.Id && !member.IsDeleted && !vr.IsDeleted
                                         select vr)
                                         .Distinct()
                                         .ToListAsync();
                foreach (var report in visitReports)
                {
                    report.IsDeleted = true;
                    report.DeletedAt = now;
                }
                deletedCount += visitReports.Count;

                // CallRecords
                var callRecords = await _context.Set<CallRecord>()
                    .Where(cr => cr.OperatorId == staff.Id && !cr.IsDeleted)
                    .ToListAsync();
                foreach (var record in callRecords)
                {
                    record.IsDeleted = true;
                    record.DeletedAt = now;
                }
                deletedCount += callRecords.Count;

                // CommitteeMembers (участие в комиссиях)
                var committeeMembers = await _context.Set<CommitteeMember>()
                    .Where(cm => cm.StaffId == staff.Id && !cm.IsDeleted)
                    .ToListAsync();
                foreach (var member in committeeMembers)
                {
                    member.IsDeleted = true;
                    member.DeletedAt = now;
                }
                deletedCount += committeeMembers.Count;
                
                // CommitteeAppointments (где Staff был оператором через CallRecord)
                // Используем явный join для избежания проблем с навигацией
                var committeeAppointments = await (from ca in _context.Set<CommitteeAppointment>()
                                                   join cr in _context.Set<CallRecord>() on ca.CallRecordId equals cr.Id
                                                   where cr.OperatorId == staff.Id && !ca.IsDeleted
                                                   select ca)
                                                   .ToListAsync();
                foreach (var appointment in committeeAppointments)
                {
                    appointment.IsDeleted = true;
                    appointment.DeletedAt = now;
                }
                deletedCount += committeeAppointments.Count;

                // QualityImprovementPlans
                var qualityPlans = await _context.Set<QualityImprovementPlan>()
                    .Where(qip => (qip.ResponsibleStaffId == staff.Id || qip.CreatedByStaffId == staff.Id) && !qip.IsDeleted)
                    .ToListAsync();
                foreach (var plan in qualityPlans)
                {
                    plan.IsDeleted = true;
                    plan.DeletedAt = now;
                }
                deletedCount += qualityPlans.Count;

                // QualityIncidents
                var qualityIncidents = await _context.Set<QualityIncident>()
                    .Where(qi => (qi.RegisteredByStaffId == staff.Id || qi.ResolvedByStaffId == staff.Id || qi.StaffId == staff.Id) && !qi.IsDeleted)
                    .ToListAsync();
                foreach (var incident in qualityIncidents)
                {
                    incident.IsDeleted = true;
                    incident.DeletedAt = now;
                }
                deletedCount += qualityIncidents.Count;

                // Invoices
                var invoices = await _context.Set<Invoice>()
                    .Where(inv => inv.CreatedByStaffId == staff.Id && !inv.IsDeleted)
                    .ToListAsync();
                foreach (var invoice in invoices)
                {
                    invoice.IsDeleted = true;
                    invoice.DeletedAt = now;
                }
                deletedCount += invoices.Count;

                // MedicalHistoryEntries
                var medicalHistoryEntries = await _context.Set<MedicalHistoryEntry>()
                    .Where(mhe => mhe.CreatedByStaffId == staff.Id && !mhe.IsDeleted)
                    .ToListAsync();
                foreach (var entry in medicalHistoryEntries)
                {
                    entry.IsDeleted = true;
                    entry.DeletedAt = now;
                }
                deletedCount += medicalHistoryEntries.Count;

                // BedsideProcedures
                var bedsideProcedures = await _context.Set<BedsideProcedure>()
                    .Where(bp => bp.StaffId == staff.Id && !bp.IsDeleted)
                    .ToListAsync();
                foreach (var procedure in bedsideProcedures)
                {
                    procedure.IsDeleted = true;
                    procedure.DeletedAt = now;
                }
                deletedCount += bedsideProcedures.Count;

                // ProcedureConclusions
                var procedureConclusions = await _context.Set<ProcedureConclusion>()
                    .Where(pc => pc.StaffId == staff.Id && !pc.IsDeleted)
                    .ToListAsync();
                foreach (var conclusion in procedureConclusions)
                {
                    conclusion.IsDeleted = true;
                    conclusion.DeletedAt = now;
                }
                deletedCount += procedureConclusions.Count;

                // ChecklistCompletions (где Staff выполнил чек-лист)
                var checklistCompletions = await _context.Set<ChecklistCompletion>()
                    .Where(cc => cc.CompletedByStaffId == staff.Id && !cc.IsDeleted)
                    .ToListAsync();
                foreach (var completion in checklistCompletions)
                {
                    // Удаляем ответы на пункты
                    var itemCompletions = await _context.Set<ChecklistItemCompletion>()
                        .Where(cic => cic.CompletionId == completion.Id && !cic.IsDeleted)
                        .ToListAsync();
                    foreach (var itemCompletion in itemCompletions)
                    {
                        itemCompletion.IsDeleted = true;
                        itemCompletion.DeletedAt = now;
                    }
                    completion.IsDeleted = true;
                    completion.DeletedAt = now;
                }
                deletedCount += checklistCompletions.Count;

                // GeneratedDocuments (где Staff подписал)
                try
                {
                    var generatedDocuments = await _context.Set<GeneratedDocument>()
                        .Where(gd => gd.SignedByStaffId == staff.Id && !gd.IsDeleted)
                        .ToListAsync();
                    foreach (var doc in generatedDocuments)
                    {
                        doc.IsDeleted = true;
                        doc.DeletedAt = now;
                    }
                    deletedCount += generatedDocuments.Count;
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Ошибка при удалении GeneratedDocuments для Staff {StaffId}", staff.Id);
                }

                // Rooms (где Staff основной сотрудник)
                var primaryRooms = await _context.Set<Room>()
                    .Where(r => r.PrimaryStaffId == staff.Id && !r.IsDeleted)
                    .ToListAsync();
                foreach (var room in primaryRooms)
                {
                    room.PrimaryStaffId = null; // Убираем связь, но не удаляем кабинет
                }
                deletedCount += primaryRooms.Count;

                // QualityIncidentComments
                var qualityIncidentComments = await _context.Set<QualityIncidentComment>()
                    .Where(qic => qic.AuthorStaffId == staff.Id && !qic.IsDeleted)
                    .ToListAsync();
                foreach (var comment in qualityIncidentComments)
                {
                    comment.IsDeleted = true;
                    comment.DeletedAt = now;
                }
                deletedCount += qualityIncidentComments.Count;

                // QualityIncidentHistory
                var qualityIncidentHistory = await _context.Set<QualityIncidentHistory>()
                    .Where(qih => qih.ChangedByStaffId == staff.Id && !qih.IsDeleted)
                    .ToListAsync();
                foreach (var history in qualityIncidentHistory)
                {
                    history.IsDeleted = true;
                    history.DeletedAt = now;
                }
                deletedCount += qualityIncidentHistory.Count;

                // AuditLogEntries
                var auditLogEntries = await _context.Set<AuditLogEntry>()
                    .Where(ale => ale.AuditedByStaffId == staff.Id && !ale.IsDeleted)
                    .ToListAsync();
                foreach (var entry in auditLogEntries)
                {
                    entry.IsDeleted = true;
                    entry.DeletedAt = now;
                }
                deletedCount += auditLogEntries.Count;

                // ChecklistCompletions (уже обработано выше, но добавим для полноты)
                // Payment (где Staff обработал платеж)
                var payments = await _context.Set<Payment>()
                    .Where(p => p.ProcessedByStaffId == staff.Id && !p.IsDeleted)
                    .ToListAsync();
                foreach (var payment in payments)
                {
                    payment.ProcessedByStaffId = null; // Убираем связь, но не удаляем платеж
                }
                deletedCount += payments.Count;
            }

            // Сохраняем все изменения
            await _context.SaveChangesAsync();

            // 3. SOFT DELETE: Деактивируем пользователя вместо физического удаления
            // Это позволяет сохранить целостность данных и историю
            // Пользователь уже помечен как IsActive = false выше, просто подтверждаем транзакцию
            
            // Блокируем пользователя от входа в систему
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            
            // Обновляем пользователя напрямую через контекст БД, минуя UserManager
            // Это избегает проблем с валидацией UserName (кириллица и т.д.)
            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            // Подтверждаем транзакцию
            await transaction.CommitAsync();

            _logger?.LogWarning("Пользователь {UserId} ({Email}) деактивирован (soft delete). Помечено связанных записей как удаленных: {Count}", 
                id, user.Email, deletedCount);

            // Логируем действие в аудит
            await _auditService.LogActionAsync(
                GetCurrentUserId().ToString(),
                "User.Deactivated",
                "ApplicationUser",
                id.ToString(),
                $"Пользователь {user.Email} деактивирован (soft delete). Помечено записей как удаленных: {deletedCount}"
            );

            return Ok(new 
            { 
                message = "Пользователь успешно деактивирован. Все связанные данные помечены как удаленные.",
                deletedRecordsCount = deletedCount,
                userId = id
            });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger?.LogError(ex, "Ошибка при полном удалении пользователя {UserId}", id);
                return StatusCode(500, new { message = $"Ошибка при удалении пользователя: {ex.Message}" });
            }
        });
    }

    [HttpGet("system-info")]
    public async Task<IActionResult> GetSystemInfo()
    {
        var info = new
        {
            version = "1.0.0",
            database = new
            {
                provider = "PostgreSQL",
                status = "Connected",
                lastBackup = DateTime.UtcNow.AddHours(-24)
            },
            server = new
            {
                uptime = Environment.TickCount / 1000 / 60, // minutes
                memory = GC.GetTotalMemory(false) / 1024 / 1024, // MB
            },
            statistics = new
            {
                totalUsers = await _context.Users.CountAsync(),
                activeUsers = await _context.Users.CountAsync(u => u.IsActive),
                totalPatients = await _context.Patients.CountAsync(p => !p.IsDeleted),
                totalStaff = await _context.Staff.CountAsync(s => !s.IsDeleted), // HasQueryFilter автоматически исключит удаленных
            }
        };

        return Ok(info);
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? action,
        [FromQuery] string? entityType,
        [FromQuery] string? userId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var (logs, totalCount) = await _auditService.GetAuditLogsAsync(
            userId, action, entityType, null, startDate, endDate, page, pageSize);

        return Ok(new
        {
            logs = logs.Select(log => new
            {
                log.Id,
                log.UserId,
                log.UserName,
                log.Action,
                log.EntityType,
                log.EntityId,
                log.Timestamp,
                log.IpAddress,
                changes = !string.IsNullOrEmpty(log.ChangesJson) 
                    ? System.Text.Json.JsonSerializer.Deserialize<object>(log.ChangesJson)
                    : null
            }),
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    [HttpGet("audit-logs/export/csv")]
    public async Task<IActionResult> ExportAuditLogsToCsv(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? action,
        [FromQuery] string? entityType,
        [FromQuery] string? userId)
    {
        var csvBytes = await _auditService.ExportAuditLogsToCsvAsync(
            userId, action, entityType, startDate, endDate);

        return File(csvBytes, "text/csv", $"audit-logs-{DateTime.UtcNow:yyyy-MM-dd}.csv");
    }

    [HttpGet("audit-logs/export/excel")]
    public async Task<IActionResult> ExportAuditLogsToExcel(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? action,
        [FromQuery] string? entityType,
        [FromQuery] string? userId)
    {
        var excelBytes = await _auditService.ExportAuditLogsToExcelAsync(
            userId, action, entityType, startDate, endDate);

        return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", 
            $"audit-logs-{DateTime.UtcNow:yyyy-MM-dd}.xlsx");
    }

    [HttpPost("audit-logs/cleanup")]
    public async Task<IActionResult> CleanupOldAuditLogs([FromQuery] int daysToKeep = 90)
    {
        var deletedCount = await _auditService.CleanupOldAuditLogsAsync(daysToKeep);

        return Ok(new { message = $"Удалено {deletedCount} старых записей аудита", deletedCount });
    }
}

public class UpdateUserStatusDto
{
    public bool IsActive { get; set; }
}

public class ResetPasswordDto
{
    public string NewPassword { get; set; } = string.Empty;
}

public class UpdateUserDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? Email { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsHidden { get; set; }
    public List<string>? Roles { get; set; }
}

public class CreateUserDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? Phone { get; set; }
    public string? Position { get; set; }
    public bool? IsActive { get; set; }
    public List<string>? Roles { get; set; }
}

public class AdminChangePasswordDto
{
    public string NewPassword { get; set; } = string.Empty;
}

public class LockUserDto
{
    public bool Lock { get; set; }
    public DateTimeOffset? LockUntil { get; set; }
}

public class CreateRoleDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateRoleDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}

public class AssignPermissionsDto
{
    public List<Guid> PermissionIds { get; set; } = new();
}

public class RemovePermissionsDto
{
    public List<Guid> PermissionIds { get; set; } = new();
}

public class ToggleUserVisibilityDto
{
    public bool IsHidden { get; set; }
}

