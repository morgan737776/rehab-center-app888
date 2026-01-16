using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

public class FeatureFlagService : IFeatureFlagService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMemoryCache _cache;
    private const string CachePrefix = "featureflag_";
    private const int CacheExpirationMinutes = 5;

    public FeatureFlagService(RehabCenterDbContext context, IMemoryCache cache)
    {
        _context = context;
        _cache = cache;
    }

    public async Task<bool> IsEnabledAsync(string flagName, Guid? userId = null, string? region = null, IEnumerable<string>? roles = null)
    {
        var cacheKey = $"{CachePrefix}{flagName}_{userId}_{region}_{string.Join(",", roles ?? Array.Empty<string>())}";
        
        if (_cache.TryGetValue(cacheKey, out bool cachedResult))
        {
            return cachedResult;
        }

        var flag = await _context.FeatureFlags
            .AsNoTracking()
            .FirstOrDefaultAsync(ff => ff.Name == flagName && !ff.IsDeleted);

        if (flag == null)
        {
            _cache.Set(cacheKey, false, TimeSpan.FromMinutes(CacheExpirationMinutes));
            return false;
        }

        // Проверка дат начала/окончания
        var now = DateTime.UtcNow;
        if (flag.StartDate.HasValue && now < flag.StartDate.Value)
        {
            _cache.Set(cacheKey, false, TimeSpan.FromMinutes(CacheExpirationMinutes));
            return false;
        }

        if (flag.EndDate.HasValue && now > flag.EndDate.Value)
        {
            _cache.Set(cacheKey, false, TimeSpan.FromMinutes(CacheExpirationMinutes));
            return false;
        }

        // Если флаг выключен глобально
        if (!flag.IsEnabled)
        {
            _cache.Set(cacheKey, false, TimeSpan.FromMinutes(CacheExpirationMinutes));
            return false;
        }

        // Проверка по типу флага
        var result = flag.Type switch
        {
            FeatureFlagType.Global => flag.IsEnabled,
            FeatureFlagType.User => await IsEnabledForUserAsync(flag, userId),
            FeatureFlagType.Region => await IsEnabledForRegionAsync(flag, region),
            FeatureFlagType.Role => await IsEnabledForRolesAsync(flag, roles),
            FeatureFlagType.Percentage => await IsEnabledByPercentageAsync(flag, userId),
            _ => false
        };

        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(CacheExpirationMinutes));
        return result;
    }

    private async Task<bool> IsEnabledForUserAsync(FeatureFlag flag, Guid? userId)
    {
        if (!userId.HasValue || string.IsNullOrEmpty(flag.Configuration))
            return false;

        try
        {
            var config = JsonSerializer.Deserialize<Dictionary<string, object>>(flag.Configuration);
            if (config != null && config.TryGetValue("users", out var usersObj))
            {
                var users = JsonSerializer.Deserialize<List<string>>(usersObj?.ToString() ?? "[]");
                return users != null && users.Contains(userId.Value.ToString());
            }
        }
        catch
        {
            // Если ошибка парсинга, возвращаем false
        }

        return false;
    }

    private async Task<bool> IsEnabledForRegionAsync(FeatureFlag flag, string? region)
    {
        if (string.IsNullOrEmpty(region) || string.IsNullOrEmpty(flag.Configuration))
            return false;

        try
        {
            var config = JsonSerializer.Deserialize<Dictionary<string, object>>(flag.Configuration);
            if (config != null && config.TryGetValue("regions", out var regionsObj))
            {
                var regions = JsonSerializer.Deserialize<List<string>>(regionsObj?.ToString() ?? "[]");
                return regions != null && regions.Any(r => r.Equals(region, StringComparison.OrdinalIgnoreCase));
            }
        }
        catch
        {
            // Если ошибка парсинга, возвращаем false
        }

        return false;
    }

    private async Task<bool> IsEnabledForRolesAsync(FeatureFlag flag, IEnumerable<string>? roles)
    {
        if (roles == null || !roles.Any() || string.IsNullOrEmpty(flag.Configuration))
            return false;

        try
        {
            var config = JsonSerializer.Deserialize<Dictionary<string, object>>(flag.Configuration);
            if (config != null && config.TryGetValue("roles", out var rolesObj))
            {
                var enabledRoles = JsonSerializer.Deserialize<List<string>>(rolesObj?.ToString() ?? "[]");
                return enabledRoles != null && enabledRoles.Any(r => roles.Contains(r, StringComparer.OrdinalIgnoreCase));
            }
        }
        catch
        {
            // Если ошибка парсинга, возвращаем false
        }

        return false;
    }

    private async Task<bool> IsEnabledByPercentageAsync(FeatureFlag flag, Guid? userId)
    {
        if (!flag.Percentage.HasValue || !userId.HasValue)
            return false;

        // Используем хэш от userId для детерминированного выбора
        var hash = userId.Value.GetHashCode();
        var percentage = Math.Abs(hash % 100);
        
        return percentage < flag.Percentage.Value;
    }

    public async Task<IEnumerable<FeatureFlagDto>> GetAllAsync()
    {
        var flags = await _context.FeatureFlags
            .AsNoTracking()
            .Where(ff => !ff.IsDeleted)
            .OrderBy(ff => ff.Priority)
            .ThenBy(ff => ff.Name)
            .ToListAsync();

        return flags.Select(ff => new FeatureFlagDto
        {
            Id = ff.Id,
            Name = ff.Name,
            Description = ff.Description,
            IsEnabled = ff.IsEnabled,
            Type = (int)ff.Type,
            Configuration = ff.Configuration,
            Priority = ff.Priority,
            StartDate = ff.StartDate,
            EndDate = ff.EndDate,
            Percentage = ff.Percentage,
            CreatedAt = ff.CreatedAt,
            UpdatedAt = ff.UpdatedAt
        });
    }

    public async Task<FeatureFlagDto?> GetByNameAsync(string name)
    {
        var flag = await _context.FeatureFlags
            .AsNoTracking()
            .FirstOrDefaultAsync(ff => ff.Name == name && !ff.IsDeleted);

        if (flag == null)
            return null;

        return new FeatureFlagDto
        {
            Id = flag.Id,
            Name = flag.Name,
            Description = flag.Description,
            IsEnabled = flag.IsEnabled,
            Type = (int)flag.Type,
            Configuration = flag.Configuration,
            Priority = flag.Priority,
            StartDate = flag.StartDate,
            EndDate = flag.EndDate,
            Percentage = flag.Percentage,
            CreatedAt = flag.CreatedAt,
            UpdatedAt = flag.UpdatedAt
        };
    }

    public async Task<FeatureFlagDto> CreateAsync(CreateFeatureFlagDto dto)
    {
        // Проверка уникальности имени
        var existing = await _context.FeatureFlags
            .FirstOrDefaultAsync(ff => ff.Name == dto.Name && !ff.IsDeleted);

        if (existing != null)
            throw new InvalidOperationException($"Feature flag with name '{dto.Name}' already exists");

        var flag = new FeatureFlag
        {
            Name = dto.Name,
            Description = dto.Description,
            IsEnabled = dto.IsEnabled,
            Type = (FeatureFlagType)dto.Type,
            Configuration = dto.Configuration,
            Priority = dto.Priority,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Percentage = dto.Percentage,
            CreatedAt = DateTime.UtcNow
        };

        _context.FeatureFlags.Add(flag);
        await _context.SaveChangesAsync();

        // Очищаем кэш
        _cache.Remove($"{CachePrefix}{flag.Name}");

        return new FeatureFlagDto
        {
            Id = flag.Id,
            Name = flag.Name,
            Description = flag.Description,
            IsEnabled = flag.IsEnabled,
            Type = (int)flag.Type,
            Configuration = flag.Configuration,
            Priority = flag.Priority,
            StartDate = flag.StartDate,
            EndDate = flag.EndDate,
            Percentage = flag.Percentage,
            CreatedAt = flag.CreatedAt,
            UpdatedAt = flag.UpdatedAt
        };
    }

    public async Task<FeatureFlagDto> UpdateAsync(string name, UpdateFeatureFlagDto dto)
    {
        var flag = await _context.FeatureFlags
            .FirstOrDefaultAsync(ff => ff.Name == name && !ff.IsDeleted);

        if (flag == null)
            throw new KeyNotFoundException($"Feature flag with name '{name}' not found");

        if (dto.Description != null)
            flag.Description = dto.Description;

        if (dto.IsEnabled.HasValue)
            flag.IsEnabled = dto.IsEnabled.Value;

        if (dto.Type.HasValue)
            flag.Type = (FeatureFlagType)dto.Type.Value;

        if (dto.Configuration != null)
            flag.Configuration = dto.Configuration;

        if (dto.Priority.HasValue)
            flag.Priority = dto.Priority.Value;

        if (dto.StartDate.HasValue)
            flag.StartDate = dto.StartDate;

        if (dto.EndDate.HasValue)
            flag.EndDate = dto.EndDate;

        if (dto.Percentage.HasValue)
            flag.Percentage = dto.Percentage;

        flag.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Очищаем кэш
        _cache.Remove($"{CachePrefix}{flag.Name}");

        return new FeatureFlagDto
        {
            Id = flag.Id,
            Name = flag.Name,
            Description = flag.Description,
            IsEnabled = flag.IsEnabled,
            Type = (int)flag.Type,
            Configuration = flag.Configuration,
            Priority = flag.Priority,
            StartDate = flag.StartDate,
            EndDate = flag.EndDate,
            Percentage = flag.Percentage,
            CreatedAt = flag.CreatedAt,
            UpdatedAt = flag.UpdatedAt
        };
    }

    public async Task EnableAsync(string name)
    {
        var flag = await _context.FeatureFlags
            .FirstOrDefaultAsync(ff => ff.Name == name && !ff.IsDeleted);

        if (flag == null)
            throw new KeyNotFoundException($"Feature flag with name '{name}' not found");

        flag.IsEnabled = true;
        flag.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Очищаем кэш
        _cache.Remove($"{CachePrefix}{name}");
    }

    public async Task DisableAsync(string name)
    {
        var flag = await _context.FeatureFlags
            .FirstOrDefaultAsync(ff => ff.Name == name && !ff.IsDeleted);

        if (flag == null)
            throw new KeyNotFoundException($"Feature flag with name '{name}' not found");

        flag.IsEnabled = false;
        flag.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Очищаем кэш
        _cache.Remove($"{CachePrefix}{name}");
    }

    public async Task DeleteAsync(string name)
    {
        var flag = await _context.FeatureFlags
            .FirstOrDefaultAsync(ff => ff.Name == name && !ff.IsDeleted);

        if (flag == null)
            throw new KeyNotFoundException($"Feature flag with name '{name}' not found");

        flag.IsDeleted = true;
        flag.DeletedAt = DateTime.UtcNow;
        flag.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Очищаем кэш
        _cache.Remove($"{CachePrefix}{name}");
    }

    public async Task<IEnumerable<Guid>> GetEnabledUsersAsync(string name)
    {
        var flag = await _context.FeatureFlags
            .AsNoTracking()
            .FirstOrDefaultAsync(ff => ff.Name == name && !ff.IsDeleted);

        if (flag == null || flag.Type != FeatureFlagType.User || string.IsNullOrEmpty(flag.Configuration))
            return Enumerable.Empty<Guid>();

        try
        {
            var config = JsonSerializer.Deserialize<Dictionary<string, object>>(flag.Configuration);
            if (config != null && config.TryGetValue("users", out var usersObj))
            {
                var userIds = JsonSerializer.Deserialize<List<string>>(usersObj?.ToString() ?? "[]");
                return userIds?.Where(id => Guid.TryParse(id, out _)).Select(Guid.Parse) ?? Enumerable.Empty<Guid>();
            }
        }
        catch
        {
            // Если ошибка парсинга, возвращаем пустой список
        }

        return Enumerable.Empty<Guid>();
    }
}


