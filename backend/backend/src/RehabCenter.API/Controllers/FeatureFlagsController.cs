using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления Feature Flags
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FeatureFlagsController : ControllerBase
{
    private readonly IFeatureFlagService _featureFlagService;
    private readonly ILogger<FeatureFlagsController> _logger;
    private readonly RehabCenterDbContext _context;

    public FeatureFlagsController(
        IFeatureFlagService featureFlagService,
        ILogger<FeatureFlagsController> logger,
        RehabCenterDbContext context)
    {
        _featureFlagService = featureFlagService;
        _logger = logger;
        _context = context;
    }

    /// <summary>
    /// Получить все Feature Flags
    /// </summary>
    /// <returns>Список всех Feature Flags</returns>
    [HttpGet]
    [Authorize(Policy = "AdminOrManager")]
    [ProducesResponseType(typeof(IEnumerable<FeatureFlagDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var flags = await _featureFlagService.GetAllAsync();
            return Ok(flags);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all feature flags");
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить Feature Flag по имени
    /// </summary>
    /// <param name="name">Имя флага</param>
    /// <returns>Feature Flag</returns>
    [HttpGet("{name}")]
    [Authorize(Policy = "AdminOrManager")]
    [ProducesResponseType(typeof(FeatureFlagDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByName(string name)
    {
        try
        {
            var flag = await _featureFlagService.GetByNameAsync(name);
            if (flag == null)
                return NotFound(new { message = $"Feature flag '{name}' not found" });

            return Ok(flag);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting feature flag {Name}", name);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Проверить, включен ли флаг для текущего пользователя
    /// </summary>
    /// <param name="name">Имя флага</param>
    /// <returns>Результат проверки</returns>
    [HttpGet("{name}/check")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> Check(string name)
    {
        try
        {
            var userId = Guid.TryParse(User.FindFirst("sub")?.Value ?? User.FindFirst("uid")?.Value, out var uid) ? uid : (Guid?)null;
            var roles = User.FindAll("role")?.Select(c => c.Value) ?? Enumerable.Empty<string>();
            
            // Получаем регион из настроек пользователя или профиля
            string? region = null;
            
            // 1. Пытаемся получить из Claims (если указан при аутентификации)
            region = User.FindFirst("region")?.Value;
            
            // 2. Если нет в Claims, пытаемся получить из UserSettings (Timezone может указывать на регион)
            if (string.IsNullOrEmpty(region) && userId.HasValue)
            {
                var userSettings = await _context.UserSettings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(us => us.UserId == userId.Value && !us.IsDeleted);
                
                if (userSettings != null && !string.IsNullOrEmpty(userSettings.Timezone))
                {
                    // Извлекаем регион из timezone (например, "Europe/Moscow" -> "Moscow")
                    var timezoneParts = userSettings.Timezone.Split('/');
                    if (timezoneParts.Length > 1)
                    {
                        region = timezoneParts[timezoneParts.Length - 1];
                    }
                }
            }
            
            // 3. Если регион все еще не найден, пытаемся получить из Staff (если пользователь связан со Staff)
            if (string.IsNullOrEmpty(region) && userId.HasValue)
            {
                var staff = await _context.Staff
                    .AsNoTracking()
                    .Include(s => s.User)
                    .FirstOrDefaultAsync(s => s.User != null && s.User.Id == userId.Value && !s.IsDeleted);
                
                if (staff != null && !string.IsNullOrEmpty(staff.Address))
                {
                    // Пытаемся извлечь регион из адреса (простая эвристика)
                    // Можно улучшить с помощью геокодинга или специальной таблицы регионов
                    var addressParts = staff.Address.Split(',');
                    if (addressParts.Length > 1)
                    {
                        region = addressParts[addressParts.Length - 1].Trim();
                    }
                }
            }
            
            // 4. Если регион не найден, используем значение по умолчанию из конфигурации или null
            // (null означает, что Feature Flag будет проверяться без учета региона)

            var isEnabled = await _featureFlagService.IsEnabledAsync(name, userId, region, roles);
            
            return Ok(new
            {
                name,
                enabled = isEnabled,
                userId = userId?.ToString(),
                region,
                roles = roles.ToArray()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking feature flag {Name}", name);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Создать новый Feature Flag
    /// </summary>
    /// <param name="dto">Данные для создания флага</param>
    /// <returns>Созданный Feature Flag</returns>
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(FeatureFlagDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateFeatureFlagDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var flag = await _featureFlagService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetByName), new { name = flag.Name }, flag);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Feature flag already exists: {Name}", dto.Name);
            return Conflict(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating feature flag");
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Обновить Feature Flag
    /// </summary>
    /// <param name="name">Имя флага</param>
    /// <param name="dto">Данные для обновления</param>
    /// <returns>Обновленный Feature Flag</returns>
    [HttpPut("{name}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(FeatureFlagDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(string name, [FromBody] UpdateFeatureFlagDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var flag = await _featureFlagService.UpdateAsync(name, dto);
            return Ok(flag);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Feature flag not found: {Name}", name);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating feature flag {Name}", name);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Включить Feature Flag
    /// </summary>
    /// <param name="name">Имя флага</param>
    /// <returns>Успешный результат</returns>
    [HttpPost("{name}/enable")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Enable(string name)
    {
        try
        {
            await _featureFlagService.EnableAsync(name);
            return Ok(new { message = $"Feature flag '{name}' enabled successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Feature flag not found: {Name}", name);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enabling feature flag {Name}", name);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Выключить Feature Flag
    /// </summary>
    /// <param name="name">Имя флага</param>
    /// <returns>Успешный результат</returns>
    [HttpPost("{name}/disable")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Disable(string name)
    {
        try
        {
            await _featureFlagService.DisableAsync(name);
            return Ok(new { message = $"Feature flag '{name}' disabled successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Feature flag not found: {Name}", name);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disabling feature flag {Name}", name);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Удалить Feature Flag (мягкое удаление)
    /// </summary>
    /// <param name="name">Имя флага</param>
    /// <returns>Успешный результат</returns>
    [HttpDelete("{name}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string name)
    {
        try
        {
            await _featureFlagService.DeleteAsync(name);
            return Ok(new { message = $"Feature flag '{name}' deleted successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Feature flag not found: {Name}", name);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting feature flag {Name}", name);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить список пользователей для которых включен флаг
    /// </summary>
    /// <param name="name">Имя флага</param>
    /// <returns>Список ID пользователей</returns>
    [HttpGet("{name}/users")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(IEnumerable<Guid>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEnabledUsers(string name)
    {
        try
        {
            var userIds = await _featureFlagService.GetEnabledUsersAsync(name);
            return Ok(userIds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting enabled users for feature flag {Name}", name);
            return StatusCode(500, new { message = "Internal server error" });
        }
    }
}


