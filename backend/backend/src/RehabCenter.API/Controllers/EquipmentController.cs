using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Equipment;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EquipmentController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<EquipmentController> _logger;

    public EquipmentController(
        RehabCenterDbContext context,
        ILogger<EquipmentController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить все оборудование
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] EquipmentStatus? status,
        [FromQuery] bool? isActive,
        [FromQuery] Guid? roomId,
        [FromQuery] Guid? staffId)
    {
        try
        {
            var query = _context.Equipment
                .AsNoTracking()
                .Where(e => !e.IsDeleted)
                .AsQueryable();

            if (status.HasValue)
                query = query.Where(e => e.Status == status.Value);

            if (isActive.HasValue)
                query = query.Where(e => e.IsActive == isActive.Value);

            if (roomId.HasValue)
            {
                query = query.Where(e => 
                    e.RoomId == roomId.Value ||
                    e.RoomEquipments.Any(re => re.RoomId == roomId.Value && !re.IsDeleted));
            }

            if (staffId.HasValue)
            {
                query = query.Where(e => 
                    e.StaffEquipments.Any(se => se.StaffId == staffId.Value && !se.IsDeleted));
            }

            var equipment = await query
                .Include(e => e.Room)
                .Include(e => e.RoomEquipments.Where(re => !re.IsDeleted))
                    .ThenInclude(re => re.Room)
                .Include(e => e.StaffEquipments.Where(se => !se.IsDeleted))
                    .ThenInclude(se => se.Staff)
                .OrderBy(e => e.Name)
                .ToListAsync();

            var result = equipment.Select(e => new EquipmentDto
            {
                Id = e.Id,
                Name = e.Name,
                Model = e.Model,
                SerialNumber = e.SerialNumber,
                Manufacturer = e.Manufacturer,
                Description = e.Description,
                PurchaseDate = e.PurchaseDate,
                LastMaintenanceDate = e.LastMaintenanceDate,
                NextMaintenanceDate = e.NextMaintenanceDate,
                WarrantyExpiryDate = e.WarrantyExpiryDate,
                Status = e.Status,
                IsActive = e.IsActive,
                Location = e.Location,
                RoomId = e.RoomId,
                RoomName = e.Room != null ? e.Room.Name : null,
                Rooms = e.RoomEquipments.Select(re => new EquipmentRoomDto
                {
                    RoomId = re.RoomId,
                    RoomName = re.Room.Name,
                    RoomNumber = re.Room.Number,
                    IsPermanent = re.IsPermanent,
                    InstalledDate = re.InstalledDate
                }).ToList(),
                Staff = e.StaffEquipments.Select(se => new EquipmentStaffDto
                {
                    StaffId = se.StaffId,
                    StaffName = $"{se.Staff.LastName} {se.Staff.FirstName} {se.Staff.MiddleName}".Trim(),
                    Position = se.Staff.Position,
                    IsResponsible = se.IsResponsible,
                    AssignedDate = se.AssignedDate
                }).ToList()
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка оборудования");
            return StatusCode(500, new { message = "Ошибка при получении списка оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить оборудование по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var equipment = await _context.Equipment
                .AsNoTracking()
                .Where(e => e.Id == id && !e.IsDeleted)
                .Include(e => e.Room)
                .Include(e => e.RoomEquipments.Where(re => !re.IsDeleted))
                    .ThenInclude(re => re.Room)
                .Include(e => e.StaffEquipments.Where(se => !se.IsDeleted))
                    .ThenInclude(se => se.Staff)
                .FirstOrDefaultAsync();

            if (equipment == null)
                return NotFound(new { message = "Оборудование не найдено" });

            var result = new EquipmentDto
            {
                Id = equipment.Id,
                Name = equipment.Name,
                Model = equipment.Model,
                SerialNumber = equipment.SerialNumber,
                Manufacturer = equipment.Manufacturer,
                Description = equipment.Description,
                PurchaseDate = equipment.PurchaseDate,
                LastMaintenanceDate = equipment.LastMaintenanceDate,
                NextMaintenanceDate = equipment.NextMaintenanceDate,
                WarrantyExpiryDate = equipment.WarrantyExpiryDate,
                Status = equipment.Status,
                IsActive = equipment.IsActive,
                Location = equipment.Location,
                RoomId = equipment.RoomId,
                RoomName = equipment.Room != null ? equipment.Room.Name : null,
                Rooms = equipment.RoomEquipments.Select(re => new EquipmentRoomDto
                {
                    RoomId = re.RoomId,
                    RoomName = re.Room.Name,
                    RoomNumber = re.Room.Number,
                    IsPermanent = re.IsPermanent,
                    InstalledDate = re.InstalledDate
                }).ToList(),
                Staff = equipment.StaffEquipments.Select(se => new EquipmentStaffDto
                {
                    StaffId = se.StaffId,
                    StaffName = $"{se.Staff.LastName} {se.Staff.FirstName} {se.Staff.MiddleName}".Trim(),
                    Position = se.Staff.Position,
                    IsResponsible = se.IsResponsible,
                    AssignedDate = se.AssignedDate
                }).ToList()
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении оборудования {EquipmentId}", id);
            return StatusCode(500, new { message = "Ошибка при получении оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать оборудование
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEquipmentDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var equipment = new Equipment
            {
                Id = Guid.NewGuid(),
                Name = dto.Name,
                Model = dto.Model,
                SerialNumber = dto.SerialNumber,
                Manufacturer = dto.Manufacturer,
                Description = dto.Description,
                PurchaseDate = dto.PurchaseDate,
                LastMaintenanceDate = dto.LastMaintenanceDate,
                NextMaintenanceDate = dto.NextMaintenanceDate,
                WarrantyExpiryDate = dto.WarrantyExpiryDate,
                Status = dto.Status,
                IsActive = true,
                Location = dto.Location,
                RoomId = dto.RoomId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Equipment.Add(equipment);

            // Установка в кабинеты
            if (dto.RoomIds != null && dto.RoomIds.Any())
            {
                foreach (var roomId in dto.RoomIds)
                {
                    var roomEquipment = new RoomEquipment
                    {
                        Id = Guid.NewGuid(),
                        RoomId = roomId,
                        EquipmentId = equipment.Id,
                        IsPermanent = false,
                        InstalledDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.RoomEquipments.Add(roomEquipment);
                }
            }

            // Назначение сотрудникам
            if (dto.StaffIds != null && dto.StaffIds.Any())
            {
                foreach (var staffId in dto.StaffIds)
                {
                    var staffEquipment = new StaffEquipment
                    {
                        Id = Guid.NewGuid(),
                        StaffId = staffId,
                        EquipmentId = equipment.Id,
                        IsResponsible = false,
                        AssignedDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.StaffEquipments.Add(staffEquipment);
                }
            }

            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = equipment.Id }, new { id = equipment.Id, message = "Оборудование успешно создано" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании оборудования");
            return StatusCode(500, new { message = "Ошибка при создании оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить оборудование
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEquipmentDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var equipment = await _context.Equipment
                .Where(e => e.Id == id && !e.IsDeleted)
                .FirstOrDefaultAsync();

            if (equipment == null)
                return NotFound(new { message = "Оборудование не найдено" });

            equipment.Name = dto.Name;
            equipment.Model = dto.Model;
            equipment.SerialNumber = dto.SerialNumber;
            equipment.Manufacturer = dto.Manufacturer;
            equipment.Description = dto.Description;
            equipment.PurchaseDate = dto.PurchaseDate;
            equipment.LastMaintenanceDate = dto.LastMaintenanceDate;
            equipment.NextMaintenanceDate = dto.NextMaintenanceDate;
            equipment.WarrantyExpiryDate = dto.WarrantyExpiryDate;
            equipment.Status = dto.Status;
            equipment.IsActive = dto.IsActive;
            equipment.Location = dto.Location;
            equipment.RoomId = dto.RoomId;
            equipment.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { id = equipment.Id, message = "Оборудование успешно обновлено" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении оборудования {EquipmentId}", id);
            return StatusCode(500, new { message = "Ошибка при обновлении оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить оборудование (мягкое удаление)
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            _logger.LogInformation("Попытка удаления оборудования {EquipmentId}", id);
            
            var equipment = await _context.Equipment
                .Where(e => e.Id == id && !e.IsDeleted)
                .FirstOrDefaultAsync();

            if (equipment == null)
            {
                _logger.LogWarning("Оборудование {EquipmentId} не найдено или уже удалено", id);
                return NotFound(new { message = "Оборудование не найдено" });
            }

            // Мягкое удаление оборудования
            equipment.IsDeleted = true;
            equipment.DeletedAt = DateTime.UtcNow;
            equipment.UpdatedAt = DateTime.UtcNow;
            equipment.IsActive = false;

            // Также помечаем как удаленные связанные записи
            var roomEquipments = await _context.RoomEquipments
                .Where(re => re.EquipmentId == id && !re.IsDeleted)
                .ToListAsync();
            foreach (var re in roomEquipments)
            {
                re.IsDeleted = true;
                re.DeletedAt = DateTime.UtcNow;
                re.RemovedDate = DateTime.UtcNow;
                re.UpdatedAt = DateTime.UtcNow;
            }

            var staffEquipments = await _context.StaffEquipments
                .Where(se => se.EquipmentId == id && !se.IsDeleted)
                .ToListAsync();
            foreach (var se in staffEquipments)
            {
                se.IsDeleted = true;
                se.DeletedAt = DateTime.UtcNow;
                se.UnassignedDate = DateTime.UtcNow;
                se.UpdatedAt = DateTime.UtcNow;
            }

            // Сохраняем все изменения в одной транзакции
            var savedCount = await _context.SaveChangesAsync();
            
            _logger.LogInformation("Оборудование {EquipmentId} успешно удалено. Сохранено изменений: {Count}", id, savedCount);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении оборудования {EquipmentId}", id);
            return StatusCode(500, new { message = "Ошибка при удалении оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Назначить оборудование сотруднику
    /// </summary>
    [HttpPost("{equipmentId}/staff/{staffId}")]
    public async Task<IActionResult> AssignStaff(Guid equipmentId, Guid staffId, [FromBody] AssignEquipmentToStaffDto? dto = null)
    {
        try
        {
            var existing = await _context.StaffEquipments
                .Where(se => se.EquipmentId == equipmentId && se.StaffId == staffId && !se.IsDeleted)
                .FirstOrDefaultAsync();

            if (existing != null)
                return BadRequest(new { message = "Оборудование уже назначено этому сотруднику" });

            var staffEquipment = new StaffEquipment
            {
                Id = Guid.NewGuid(),
                StaffId = staffId,
                EquipmentId = equipmentId,
                IsResponsible = dto?.IsResponsible ?? false,
                AssignedDate = DateTime.UtcNow,
                Notes = dto?.Notes,
                CreatedAt = DateTime.UtcNow
            };

            _context.StaffEquipments.Add(staffEquipment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Оборудование успешно назначено сотруднику" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при назначении оборудования {EquipmentId} сотруднику {StaffId}", equipmentId, staffId);
            return StatusCode(500, new { message = "Ошибка при назначении оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Убрать оборудование у сотрудника
    /// </summary>
    [HttpDelete("{equipmentId}/staff/{staffId}")]
    public async Task<IActionResult> UnassignStaff(Guid equipmentId, Guid staffId)
    {
        try
        {
            var staffEquipment = await _context.StaffEquipments
                .Where(se => se.EquipmentId == equipmentId && se.StaffId == staffId && !se.IsDeleted)
                .FirstOrDefaultAsync();

            if (staffEquipment == null)
                return NotFound(new { message = "Связь сотрудника с оборудованием не найдена" });

            staffEquipment.IsDeleted = true;
            staffEquipment.DeletedAt = DateTime.UtcNow;
            staffEquipment.UnassignedDate = DateTime.UtcNow;
            staffEquipment.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Оборудование успешно убрано у сотрудника" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении оборудования {EquipmentId} у сотрудника {StaffId}", equipmentId, staffId);
            return StatusCode(500, new { message = "Ошибка при удалении оборудования", error = ex.Message });
        }
    }
}

/// <summary>
/// DTO для назначения оборудования сотруднику
/// </summary>
public class AssignEquipmentToStaffDto
{
    public bool IsResponsible { get; set; } = false;
    public string? Notes { get; set; }
}

