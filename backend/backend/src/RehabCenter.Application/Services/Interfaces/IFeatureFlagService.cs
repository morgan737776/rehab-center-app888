namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для управления Feature Flags
/// </summary>
public interface IFeatureFlagService
{
    /// <summary>
    /// Проверить, включен ли флаг для пользователя
    /// </summary>
    Task<bool> IsEnabledAsync(string flagName, Guid? userId = null, string? region = null, IEnumerable<string>? roles = null);

    /// <summary>
    /// Получить все флаги
    /// </summary>
    Task<IEnumerable<FeatureFlagDto>> GetAllAsync();

    /// <summary>
    /// Получить флаг по имени
    /// </summary>
    Task<FeatureFlagDto?> GetByNameAsync(string name);

    /// <summary>
    /// Создать новый флаг
    /// </summary>
    Task<FeatureFlagDto> CreateAsync(CreateFeatureFlagDto dto);

    /// <summary>
    /// Обновить флаг
    /// </summary>
    Task<FeatureFlagDto> UpdateAsync(string name, UpdateFeatureFlagDto dto);

    /// <summary>
    /// Включить флаг
    /// </summary>
    Task EnableAsync(string name);

    /// <summary>
    /// Выключить флаг
    /// </summary>
    Task DisableAsync(string name);

    /// <summary>
    /// Удалить флаг (мягкое удаление)
    /// </summary>
    Task DeleteAsync(string name);

    /// <summary>
    /// Получить список пользователей для которых включен флаг
    /// </summary>
    Task<IEnumerable<Guid>> GetEnabledUsersAsync(string name);
}

/// <summary>
/// DTO для Feature Flag
/// </summary>
public class FeatureFlagDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; }
    public int Type { get; set; }
    public string? Configuration { get; set; }
    public int Priority { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? Percentage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// DTO для создания Feature Flag
/// </summary>
public class CreateFeatureFlagDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsEnabled { get; set; } = false;
    public int Type { get; set; } = 0;
    public string? Configuration { get; set; }
    public int Priority { get; set; } = 0;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? Percentage { get; set; }
}

/// <summary>
/// DTO для обновления Feature Flag
/// </summary>
public class UpdateFeatureFlagDto
{
    public string? Description { get; set; }
    public bool? IsEnabled { get; set; }
    public int? Type { get; set; }
    public string? Configuration { get; set; }
    public int? Priority { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? Percentage { get; set; }
}


