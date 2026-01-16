using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы со справочниками с кэшированием
/// </summary>
public class ReferenceDataService : IReferenceDataService
{
    private readonly RehabCenterDbContext _context;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ReferenceDataService> _logger;

    // Ключи кэша
    private const string CACHE_KEY_SERVICES = "reference:services";
    private const string CACHE_KEY_ROOMS = "reference:rooms";
    private const string CACHE_KEY_DIAGNOSES = "reference:diagnoses";
    
    // Теги для групповой инвалидации
    private const string TAG_REFERENCE = "reference";
    private const string TAG_SERVICES = "reference:services";
    private const string TAG_ROOMS = "reference:rooms";
    private const string TAG_DIAGNOSES = "reference:diagnoses";

    public ReferenceDataService(
        RehabCenterDbContext context,
        ICacheService cache,
        IConfiguration configuration,
        ILogger<ReferenceDataService> logger)
    {
        _context = context;
        _cache = cache;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Получить все услуги (Services) с кэшированием
    /// </summary>
    public async Task<IEnumerable<object>> GetServicesAsync(bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{CACHE_KEY_SERVICES}:active:{isActive?.ToString() ?? "all"}";
        
        // Пытаемся получить из кэша
        var cached = await _cache.GetAsync<IEnumerable<object>>(cacheKey, cancellationToken);
        if (cached != null)
        {
            _logger.LogDebug("Services получены из кэша: {Count} записей", cached.Count());
            return cached;
        }

        // Загружаем из БД
        var query = _context.Services
            .AsNoTracking()
            .Where(s => !s.IsDeleted)
            .AsQueryable();

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        var services = await query
            .OrderBy(s => s.Category)
            .ThenBy(s => s.Name)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.Category,
                s.DurationMinutes,
                s.Price,
                s.IsActive,
                s.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Сохраняем в кэш
        var ttlMinutes = _configuration.GetValue<int>("Cache:ReferenceDataTTLMinutes", 60); // 1 час по умолчанию
        await _cache.SetWithTagsAsync(
            cacheKey,
            services,
            new[] { TAG_REFERENCE, TAG_SERVICES },
            TimeSpan.FromMinutes(ttlMinutes),
            cancellationToken);

        _logger.LogDebug("Services загружены из БД и сохранены в кэш: {Count} записей", services.Count);
        return services;
    }

    /// <summary>
    /// Получить все кабинеты (Rooms) с кэшированием
    /// </summary>
    public async Task<IEnumerable<object>> GetRoomsAsync(bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{CACHE_KEY_ROOMS}:active:{isActive?.ToString() ?? "all"}";
        
        // Пытаемся получить из кэша
        var cached = await _cache.GetAsync<IEnumerable<object>>(cacheKey, cancellationToken);
        if (cached != null)
        {
            _logger.LogDebug("Rooms получены из кэша: {Count} записей", cached.Count());
            return cached;
        }

        // Загружаем из БД
        var query = _context.Rooms
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .AsQueryable();

        if (isActive.HasValue)
        {
            query = query.Where(r => r.IsActive == isActive.Value);
        }

        var rooms = await query
            .OrderBy(r => r.Building)
            .ThenBy(r => r.Floor)
            .ThenBy(r => r.Number)
            .ThenBy(r => r.Name)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Number,
                r.Description,
                r.Floor,
                r.Building,
                r.Location,
                r.Capacity,
                r.Area,
                r.IsActive,
                r.AvailabilityStatus,
                PrimaryStaffId = r.PrimaryStaffId,
                PrimaryStaffName = r.PrimaryStaff != null
                    ? $"{r.PrimaryStaff.LastName} {r.PrimaryStaff.FirstName}"
                    : null,
                r.CreatedAt
            })
            .ToListAsync(cancellationToken);

        // Сохраняем в кэш
        var ttlMinutes = _configuration.GetValue<int>("Cache:ReferenceDataTTLMinutes", 60);
        await _cache.SetWithTagsAsync(
            cacheKey,
            rooms,
            new[] { TAG_REFERENCE, TAG_ROOMS },
            TimeSpan.FromMinutes(ttlMinutes),
            cancellationToken);

        _logger.LogDebug("Rooms загружены из БД и сохранены в кэш: {Count} записей", rooms.Count);
        return rooms;
    }

    /// <summary>
    /// Получить все диагнозы ICD-10 с кэшированием
    /// </summary>
    public async Task<IEnumerable<object>> GetDiagnosesAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        // Кэшируем только полные списки без поиска
        var cacheKey = string.IsNullOrEmpty(search)
            ? CACHE_KEY_DIAGNOSES
            : $"{CACHE_KEY_DIAGNOSES}:search:{search.ToLower()}";
        
        // Для поиска не кэшируем (или кэшируем на короткое время)
        if (!string.IsNullOrEmpty(search))
        {
            var cached = await _cache.GetAsync<IEnumerable<object>>(cacheKey, cancellationToken);
            if (cached != null)
            {
                return cached;
            }
        }
        else
        {
            // Для полного списка проверяем кэш
            var cached = await _cache.GetAsync<IEnumerable<object>>(cacheKey, cancellationToken);
            if (cached != null)
            {
                _logger.LogDebug("Diagnoses получены из кэша: {Count} записей", cached.Count());
                return cached;
            }
        }

        // Загружаем из БД
        var query = _context.ICD10Codes
            .AsNoTracking()
            .Where(c => !c.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(c => 
                c.Code.ToLower().Contains(searchLower) || 
                c.Description.ToLower().Contains(searchLower));
        }

        var diagnoses = await query
            .OrderBy(c => c.Code)
            .Select(c => new
            {
                c.Id,
                c.Code,
                name = c.Description,
                description = c.Description,
                isActive = !c.IsDeleted
            })
            .ToListAsync(cancellationToken);

        // Сохраняем в кэш
        var ttlMinutes = string.IsNullOrEmpty(search)
            ? _configuration.GetValue<int>("Cache:ReferenceDataTTLMinutes", 60) // 1 час для полного списка
            : _configuration.GetValue<int>("Cache:SearchTTLMinutes", 5); // 5 минут для поиска

        await _cache.SetWithTagsAsync(
            cacheKey,
            diagnoses,
            new[] { TAG_REFERENCE, TAG_DIAGNOSES },
            TimeSpan.FromMinutes(ttlMinutes),
            cancellationToken);

        _logger.LogDebug("Diagnoses загружены из БД и сохранены в кэш: {Count} записей", diagnoses.Count);
        return diagnoses;
    }

    /// <summary>
    /// Инвалидировать кэш справочников
    /// </summary>
    public async Task InvalidateCacheAsync(string referenceType, CancellationToken cancellationToken = default)
    {
        var tag = referenceType.ToLower() switch
        {
            "services" or "service" => TAG_SERVICES,
            "rooms" or "room" => TAG_ROOMS,
            "diagnoses" or "diagnosis" or "icd10" => TAG_DIAGNOSES,
            _ => TAG_REFERENCE // Инвалидируем все справочники
        };

        await _cache.InvalidateByTagAsync(tag, cancellationToken);
        _logger.LogInformation("Кэш справочника инвалидирован: {ReferenceType} (тег: {Tag})", referenceType, tag);
    }
}







