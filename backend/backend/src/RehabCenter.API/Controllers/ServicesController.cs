using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ServicesController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IReferenceDataService _referenceDataService;
    private readonly ILogger<ServicesController> _logger;

    public ServicesController(
        RehabCenterDbContext context,
        IReferenceDataService referenceDataService,
        ILogger<ServicesController> logger)
    {
        _context = context;
        _referenceDataService = referenceDataService;
        _logger = logger;
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] // Отключаем кэширование ответов для актуальности данных
    public async Task<IActionResult> GetAll(
        [FromQuery] ServiceCategory? category, 
        [FromQuery] bool? isActive,
        [FromQuery] Guid? staffId,
        [FromQuery] Guid? roomId)
    {
        var query = _context.Services
            .Where(s => !s.IsDeleted)
            .AsQueryable();

        if (category.HasValue)
        {
            query = query.Where(s => s.Category == category.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        // Фильтр по сотруднику
        if (staffId.HasValue)
        {
            query = query.Where(s => s.ServiceStaffs.Any(ss => ss.StaffId == staffId.Value && ss.IsActive && !ss.IsDeleted));
        }

        // Фильтр по кабинету
        if (roomId.HasValue)
        {
            query = query.Where(s => s.ServiceRooms.Any(sr => sr.RoomId == roomId.Value && sr.IsActive && !sr.IsDeleted));
        }

        var services = await query
            .Select(s => new
            {
                s.Id,
                s.Code,
                s.Name,
                Category = s.Category.ToString(),
                CategoryValue = (int)s.Category,
                s.Description,
                s.DurationMinutes,
                s.RequiredQualification,
                s.Price,
                s.Color,
                ServiceType = s.ServiceType.ToString(),
                ServiceTypeValue = (int)s.ServiceType,
                s.IsPaid,
                s.IsActive
            })
            .ToListAsync();

        return Ok(services);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var service = await _context.Services
            .Include(s => s.ServiceStaffs)
                .ThenInclude(ss => ss.Staff)
            .Include(s => s.ServiceRooms)
                .ThenInclude(sr => sr.Room)
            .Include(s => s.ServiceEquipments)
                .ThenInclude(se => se.Equipment)
            .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

        if (service == null)
            return NotFound();

        var result = new
        {
            service.Id,
            service.Code,
            service.Name,
            Category = service.Category.ToString(),
            CategoryValue = (int)service.Category,
            service.Description,
            service.DurationMinutes,
            service.RequiredQualification,
            service.Price,
            service.Color,
            ServiceType = service.ServiceType.ToString(),
            ServiceTypeValue = (int)service.ServiceType,
            service.IsPaid,
            service.IsActive,
            Staff = service.ServiceStaffs
                .Where(ss => !ss.IsDeleted && ss.IsActive)
                .Select(ss => new
                {
                    ss.StaffId,
                    StaffName = ss.Staff.FullName,
                    ss.IsActive,
                    ss.AssignedDate
                }),
            Rooms = service.ServiceRooms
                .Where(sr => !sr.IsDeleted && sr.IsActive)
                .Select(sr => new
                {
                    sr.RoomId,
                    RoomName = sr.Room.Name,
                    sr.IsActive,
                    sr.AssignedDate
                }),
            Equipment = service.ServiceEquipments
                .Where(se => !se.IsDeleted)
                .Select(se => new
                {
                    se.EquipmentId,
                    EquipmentName = se.Equipment.Name,
                    se.IsRequired,
                    se.Quantity
                })
        };

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateServiceDto dto)
    {
        // Генерируем Code, если не указан
        var code = !string.IsNullOrEmpty(dto.Code) 
            ? dto.Code 
            : GenerateCode(dto.Name);

        // Проверяем уникальность Code
        var existingService = await _context.Services
            .FirstOrDefaultAsync(s => s.Code == code && !s.IsDeleted);

        if (existingService != null)
        {
            return BadRequest(new { error = $"Услуга с кодом '{code}' уже существует" });
        }

        var service = new Service
        {
            Code = code,
            Name = dto.Name,
            Category = dto.Category,
            Description = dto.Description,
            DurationMinutes = dto.DurationMinutes,
            RequiredQualification = dto.RequiredQualification,
            Price = dto.Price,
            Color = dto.Color ?? GetDefaultColorForCategory(dto.Category),
            ServiceType = dto.ServiceType,
            IsPaid = dto.IsPaid,
            IsActive = true
        };

        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Инвалидируем кэш справочников
        await _referenceDataService.InvalidateCacheAsync("services");

        return CreatedAtAction(nameof(GetById), new { id = service.Id }, service);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateServiceDto dto)
    {
        var service = await _context.Services.FindAsync(id);
        if (service == null || service.IsDeleted)
            return NotFound();

        // Проверяем уникальность Code, если он изменяется
        if (!string.IsNullOrEmpty(dto.Code) && dto.Code != service.Code)
        {
            var existingService = await _context.Services
                .FirstOrDefaultAsync(s => s.Code == dto.Code && s.Id != id && !s.IsDeleted);

            if (existingService != null)
            {
                return BadRequest(new { error = $"Услуга с кодом '{dto.Code}' уже существует" });
            }

            service.Code = dto.Code;
        }

        service.Name = dto.Name ?? service.Name;
        if (dto.Category.HasValue) service.Category = dto.Category.Value;
        service.Description = dto.Description ?? service.Description;
        service.DurationMinutes = dto.DurationMinutes ?? service.DurationMinutes;
        service.RequiredQualification = dto.RequiredQualification ?? service.RequiredQualification;
        service.Price = dto.Price ?? service.Price;
        service.Color = dto.Color ?? service.Color;
        if (dto.ServiceType.HasValue) service.ServiceType = dto.ServiceType.Value;
        if (dto.IsPaid.HasValue) service.IsPaid = dto.IsPaid.Value;
        if (dto.IsActive.HasValue) service.IsActive = dto.IsActive.Value;
        service.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Инвалидируем кэш справочников
        await _referenceDataService.InvalidateCacheAsync("services");

        return Ok(service);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        _logger.LogInformation("DELETE /api/services/{ServiceId} requested", id);
        
        // Используем FirstOrDefaultAsync вместо FindAsync, чтобы проверить IsDeleted
        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Id == id);
            
        if (service == null)
        {
            _logger.LogWarning("Service with ID {ServiceId} not found in database", id);
            // Услуга не найдена в базе данных
            return NotFound(new { error = $"Услуга с ID {id} не найдена" });
        }
        
        if (service.IsDeleted)
        {
            _logger.LogInformation("Service with ID {ServiceId} is already deleted (soft delete), returning success", id);
            // Услуга уже удалена - возвращаем успех, так как желаемое состояние уже достигнуто
            // Инвалидируем кэш на всякий случай
            await _referenceDataService.InvalidateCacheAsync("services");
            return NoContent();
        }

        _logger.LogInformation("Deleting service {ServiceId} (Name: {ServiceName})", id, service.Name);
        
        service.IsDeleted = true;
        service.DeletedAt = DateTime.UtcNow;
        service.IsActive = false;
        service.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        
        _logger.LogInformation("Service {ServiceId} successfully deleted", id);

        // Инвалидируем кэш справочников
        await _referenceDataService.InvalidateCacheAsync("services");

        return NoContent();
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var categories = Enum.GetValues(typeof(ServiceCategory))
            .Cast<ServiceCategory>()
            .Select(c => new
            {
                Value = (int)c,
                Name = c.ToString(),
                DisplayName = GetCategoryDisplayName(c)
            })
            .ToList();

        return Ok(categories);
    }

    /// <summary>
    /// Получить услуги сотрудника
    /// GET /api/services/by-staff/{staffId}
    /// </summary>
    [HttpGet("by-staff/{staffId}")]
    public async Task<IActionResult> GetByStaff(Guid staffId, [FromQuery] bool? isActive)
    {
        var staff = await _context.Staff.FindAsync(staffId);
        if (staff == null || staff.IsDeleted)
            return NotFound(new { error = "Сотрудник не найден" });

        var query = _context.ServiceStaffs
            .Where(ss => ss.StaffId == staffId && !ss.IsDeleted)
            .Include(ss => ss.Service)
            .Where(ss => !ss.Service.IsDeleted);

        if (isActive.HasValue)
        {
            query = query.Where(ss => ss.IsActive == isActive.Value && ss.Service.IsActive == isActive.Value);
        }

        var services = await query
            .Select(ss => new
            {
                ss.ServiceId,
                ss.Service.Code,
                ss.Service.Name,
                Category = ss.Service.Category.ToString(),
                CategoryValue = (int)ss.Service.Category,
                ss.Service.DurationMinutes,
                ss.Service.Price,
                ss.Service.Color,
                ss.IsActive,
                ss.AssignedDate
            })
            .ToListAsync();

        return Ok(services);
    }

    /// <summary>
    /// Привязать услуги к сотруднику
    /// POST /api/staff/{staffId}/services
    /// </summary>
    [HttpPost("staff/{staffId}/services")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AssignServicesToStaff(Guid staffId, [FromBody] AssignServicesToStaffDto dto)
    {
        var staff = await _context.Staff.FindAsync(staffId);
        if (staff == null || staff.IsDeleted)
            return NotFound(new { error = "Сотрудник не найден" });

        var services = await _context.Services
            .Where(s => dto.ServiceIds.Contains(s.Id) && !s.IsDeleted)
            .ToListAsync();

        if (services.Count != dto.ServiceIds.Count)
        {
            return BadRequest(new { error = "Одна или несколько услуг не найдены" });
        }

        var existingLinks = await _context.ServiceStaffs
            .Where(ss => ss.StaffId == staffId && dto.ServiceIds.Contains(ss.ServiceId) && !ss.IsDeleted)
            .ToListAsync();

        var existingServiceIds = existingLinks.Select(ss => ss.ServiceId).ToList();

        foreach (var service in services)
        {
            if (existingServiceIds.Contains(service.Id))
            {
                // Обновляем существующую связь
                var link = existingLinks.First(ss => ss.ServiceId == service.Id);
                link.IsActive = dto.IsActive ?? true;
                if (dto.IsActive == false)
                {
                    link.UnassignedDate = DateTime.UtcNow;
                }
            }
            else
            {
                // Создаем новую связь
                _context.ServiceStaffs.Add(new ServiceStaff
                {
                    ServiceId = service.Id,
                    StaffId = staffId,
                    IsActive = dto.IsActive ?? true,
                    AssignedDate = DateTime.UtcNow
                });
            }
        }

        await _context.SaveChangesAsync();

        return Ok(new { message = "Услуги успешно привязаны к сотруднику" });
    }

    /// <summary>
    /// Отвязать услугу от сотрудника
    /// DELETE /api/staff/{staffId}/services/{serviceId}
    /// </summary>
    [HttpDelete("staff/{staffId}/services/{serviceId}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UnassignServiceFromStaff(Guid staffId, Guid serviceId)
    {
        var link = await _context.ServiceStaffs
            .FirstOrDefaultAsync(ss => ss.StaffId == staffId && ss.ServiceId == serviceId && !ss.IsDeleted);

        if (link == null)
            return NotFound(new { error = "Связь не найдена" });

        link.IsActive = false;
        link.UnassignedDate = DateTime.UtcNow;
        link.IsDeleted = true;
        link.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    private string GenerateCode(string name)
    {
        var code = name
            .Replace(" ", "_")
            .Replace("-", "_")
            .Replace(",", "")
            .Replace(".", "")
            .ToUpperInvariant();

        if (code.Length > 50)
        {
            code = code.Substring(0, 50);
        }

        return code;
    }

    private string GetDefaultColorForCategory(ServiceCategory category)
    {
        return category switch
        {
            ServiceCategory.Consultation => "#4CAF50",
            ServiceCategory.Procedure => "#2196F3",
            ServiceCategory.Diagnostics => "#FFC107",
            ServiceCategory.Rehab => "#FF9800",
            _ => "#757575"
        };
    }

    private string GetCategoryDisplayName(ServiceCategory category)
    {
        return category switch
        {
            ServiceCategory.Consultation => "Консультации",
            ServiceCategory.Procedure => "Процедуры",
            ServiceCategory.Diagnostics => "Диагностика",
            ServiceCategory.Rehab => "Реабилитация",
            _ => category.ToString()
        };
    }
}

public class CreateServiceDto
{
    public string? Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public ServiceCategory Category { get; set; }
    public string? Description { get; set; }
    public int DurationMinutes { get; set; }
    public string? RequiredQualification { get; set; }
    public decimal? Price { get; set; }
    public string? Color { get; set; }
    public ServiceType ServiceType { get; set; } = ServiceType.Medical;
    public bool IsPaid { get; set; } = false;
}

public class UpdateServiceDto
{
    public string? Code { get; set; }
    public string? Name { get; set; }
    public ServiceCategory? Category { get; set; }
    public string? Description { get; set; }
    public int? DurationMinutes { get; set; }
    public string? RequiredQualification { get; set; }
    public decimal? Price { get; set; }
    public string? Color { get; set; }
    public ServiceType? ServiceType { get; set; }
    public bool? IsPaid { get; set; }
    public bool? IsActive { get; set; }
}

public class AssignServicesToStaffDto
{
    public List<Guid> ServiceIds { get; set; } = new();
    public bool? IsActive { get; set; }
}

