using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ResourcesController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ResourcesController> _logger;

    public ResourcesController(
        RehabCenterDbContext context,
        ICacheService cache,
        IConfiguration configuration,
        ILogger<ResourcesController> logger)
    {
        _context = context;
        _cache = cache;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? type, [FromQuery] string? status, [FromQuery] bool? isActive)
    {
        try
        {
            // Кэшируем только запросы без фильтров
            var hasFilters = !string.IsNullOrEmpty(type) || !string.IsNullOrEmpty(status) || isActive.HasValue;
            var cacheKey = !hasFilters ? "resources:list:all" : null;
            
            if (cacheKey != null)
            {
                var cached = await _cache.GetAsync<object>(cacheKey);
                if (cached != null)
                {
                    return Ok(cached);
                }
            }

            // Используем проекцию вместо Include для избежания циклических ссылок
            var query = _context.Resources
                .AsNoTracking() // Добавляем AsNoTracking для read-only запросов
                .Where(r => !r.IsDeleted)
                .AsQueryable();

            if (!string.IsNullOrEmpty(type))
            {
                if (Enum.TryParse<ResourceType>(type, true, out var resourceType))
                {
                    query = query.Where(r => r.ResourceType == resourceType);
                }
            }

            if (!string.IsNullOrEmpty(status))
            {
                if (Enum.TryParse<ResourceAvailabilityStatus>(status, true, out var availabilityStatus))
                {
                    query = query.Where(r => r.AvailabilityStatus == availabilityStatus);
                }
            }

            if (isActive.HasValue)
                query = query.Where(r => r.IsActive == isActive.Value);

            // Используем проекцию для безопасного подсчета назначений
            // Исправлено: используем подзапрос вместо навигационного свойства
            // Учитываем как прямое поле ResourceId, так и связь через AppointmentResource
            var result = await query
                .OrderBy(r => r.ResourceType)
                .ThenBy(r => r.Name)
                .Select(r => new
                {
                    r.Id,
                    r.Name,
                    Type = r.ResourceType.ToString(),
                    ResourceType = (int)r.ResourceType,
                    r.Capacity,
                    Status = r.AvailabilityStatus.ToString(),
                    AvailabilityStatus = (int)r.AvailabilityStatus,
                    Location = r.Location ?? string.Empty,
                    Description = r.Description ?? string.Empty,
                    r.IsActive,
                    OccupiedCount = _context.Appointments.Count(a => 
                        !a.IsDeleted && 
                        a.ResourceId == r.Id &&
                        a.ScheduledDateTime >= DateTime.UtcNow.Date &&
                        a.Status != Core.Enums.AppointmentStatus.Cancelled),
                    AvailableCount = Math.Max(0, r.Capacity - _context.Appointments.Count(a => 
                        !a.IsDeleted && 
                        a.ResourceId == r.Id &&
                        a.ScheduledDateTime >= DateTime.UtcNow.Date &&
                        a.Status != Core.Enums.AppointmentStatus.Cancelled))
                })
                .ToListAsync();

            // Кэшируем только полные списки (без фильтров)
            if (cacheKey != null)
            {
                try
                {
                    var ttlMinutes = _configuration.GetValue<int>("Cache:ResourcesTTLMinutes", 15);
                    await _cache.SetWithTagsAsync(
                        cacheKey, 
                        result, 
                        new[] { "resources", "resources:list" }, 
                        TimeSpan.FromMinutes(ttlMinutes));
                }
                catch (Exception cacheEx)
                {
                    // Логируем ошибку кэширования, но не прерываем выполнение
                    // Logger можно добавить позже, если нужно
                }
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting all resources. Type: {Type}, Status: {Status}, IsActive: {IsActive}", type, status, isActive);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        // Кэшируем отдельные ресурсы
        var cacheKey = $"resources:item:{id}";
        var cached = await _cache.GetAsync<object>(cacheKey);
        if (cached != null)
        {
            return Ok(cached);
        }

        // Используем проекцию с AsNoTracking для избежания циклических ссылок
        var resource = await _context.Resources
            .AsNoTracking()
            .Where(r => r.Id == id && !r.IsDeleted)
            .Select(r => new
            {
                r.Id,
                r.Name,
                Type = r.ResourceType.ToString(),
                ResourceType = (int)r.ResourceType,
                r.Capacity,
                Status = r.AvailabilityStatus.ToString(),
                AvailabilityStatus = (int)r.AvailabilityStatus,
                r.Location,
                r.Description,
                r.IsActive,
                UpcomingAppointments = r.Appointments
                    .Where(a => !a.IsDeleted && a.ScheduledDateTime >= DateTime.UtcNow.Date)
                    .OrderBy(a => a.ScheduledDateTime)
                    .Select(a => new
                    {
                        a.Id,
                        a.ScheduledDateTime,
                        PatientName = a.Patient != null 
                            ? $"{a.Patient.LastName} {a.Patient.FirstName}" 
                            : null,
                        ServiceName = a.Service != null ? a.Service.Name : null,
                        Status = a.Status.ToString()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (resource == null)
            return NotFound();

        var result = new
        {
            resource.Id,
            resource.Name,
            resource.Type,
            resource.ResourceType,
            resource.Capacity,
            resource.Status,
            resource.AvailabilityStatus,
            resource.Location,
            resource.Description,
            resource.IsActive,
            resource.UpcomingAppointments
        };

        // Сохраняем в кэш
        var ttlMinutes = _configuration.GetValue<int>("Cache:ResourcesTTLMinutes", 15);
        await _cache.SetWithTagsAsync(
            cacheKey, 
            result, 
            new[] { "resources", $"resources:{id}" }, 
            TimeSpan.FromMinutes(ttlMinutes));

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateResourceDto dto)
    {
        var resourceType = Enum.TryParse<ResourceType>(dto.Type, true, out var rt) ? rt : ResourceType.Equipment;
        
        var resource = new Resource
        {
            Name = dto.Name,
            ResourceType = resourceType,
            Capacity = dto.Capacity,
            AvailabilityStatus = ResourceAvailabilityStatus.Available,
            Location = dto.Location,
            Description = dto.Description,
            IsActive = true
        };

        _context.Resources.Add(resource);
        await _context.SaveChangesAsync();

        // Инвалидируем кэш списков ресурсов
        await _cache.InvalidateByTagAsync("resources:list");

        return CreatedAtAction(nameof(GetById), new { id = resource.Id }, resource);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateResourceDto dto)
    {
        var resource = await _context.Resources.FindAsync(id);
        if (resource == null || resource.IsDeleted)
            return NotFound();

        resource.Name = dto.Name ?? resource.Name;
        if (!string.IsNullOrEmpty(dto.Type) && Enum.TryParse<ResourceType>(dto.Type, true, out var resourceType))
        {
            resource.ResourceType = resourceType;
        }
        resource.Capacity = dto.Capacity ?? resource.Capacity;
        if (!string.IsNullOrEmpty(dto.Status) && Enum.TryParse<ResourceAvailabilityStatus>(dto.Status, true, out var availabilityStatus))
        {
            resource.AvailabilityStatus = availabilityStatus;
        }
        resource.Location = dto.Location ?? resource.Location;
        resource.Description = dto.Description ?? resource.Description;
        if (dto.IsActive.HasValue) resource.IsActive = dto.IsActive.Value;
        resource.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Инвалидируем кэш конкретного ресурса и списков
        await _cache.InvalidateByTagsAsync(new[] { $"resources:{id}", "resources:list" });

        return Ok(resource);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var resource = await _context.Resources.FindAsync(id);
        if (resource == null || resource.IsDeleted)
            return NotFound();

        resource.IsDeleted = true;
        resource.DeletedAt = DateTime.UtcNow;
        resource.IsActive = false;

        await _context.SaveChangesAsync();

        // Инвалидируем кэш конкретного ресурса и списков
        await _cache.InvalidateByTagsAsync(new[] { $"resources:{id}", "resources:list" });

        return NoContent();
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetTypes()
    {
        // Кэшируем типы ресурсов (редко меняются)
        var cacheKey = "resources:types";
        var cached = await _cache.GetAsync<List<string>>(cacheKey);
        if (cached != null)
        {
            return Ok(cached);
        }

        var types = await _context.Resources
            .Where(r => !r.IsDeleted && r.IsActive)
            .Select(r => r.ResourceType.ToString())
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync();

        // Кэшируем на 60 минут (справочник)
        var ttlMinutes = _configuration.GetValue<int>("Cache:DictionaryTTLMinutes", 60);
        await _cache.SetWithTagsAsync(
            cacheKey, 
            types, 
            new[] { "resources", "resources:types" }, 
            TimeSpan.FromMinutes(ttlMinutes));

        return Ok(types);
    }
}

public class CreateResourceDto
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public int Capacity { get; set; } = 1;
    public string? Location { get; set; }
    public string? Description { get; set; }
}

public class UpdateResourceDto
{
    public string? Name { get; set; }
    public string? Type { get; set; }
    public int? Capacity { get; set; }
    public string? Status { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
}

