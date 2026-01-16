using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Rooms;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.API.Hubs;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)] // Отключаем кэширование для real-time обновлений
public class RoomsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RoomsController> _logger;
    private readonly IReferenceDataService _referenceDataService;
    private readonly IHubContext<NotificationHub> _hubContext;

    public RoomsController(
        RehabCenterDbContext context,
        ILogger<RoomsController> logger,
        IReferenceDataService referenceDataService,
        IHubContext<NotificationHub> hubContext)
    {
        _context = context;
        _logger = logger;
        _referenceDataService = referenceDataService;
        _hubContext = hubContext;
    }

    /// <summary>
    /// Получить все кабинеты
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] bool? isActive,
        [FromQuery] ResourceAvailabilityStatus? availabilityStatus,
        [FromQuery] Guid? staffId)
    {
        try
        {
            var query = _context.Rooms
                .AsNoTracking()
                .Where(r => !r.IsDeleted)
                .AsQueryable();

            if (isActive.HasValue)
                query = query.Where(r => r.IsActive == isActive.Value);

            if (availabilityStatus.HasValue)
                query = query.Where(r => r.AvailabilityStatus == availabilityStatus.Value);

            if (staffId.HasValue)
            {
                query = query.Where(r => 
                    r.PrimaryStaffId == staffId.Value ||
                    r.StaffRooms.Any(sr => sr.StaffId == staffId.Value && !sr.IsDeleted));
            }

            var rooms = await query
                .Include(r => r.PrimaryStaff)
                .Include(r => r.StaffRooms.Where(sr => !sr.IsDeleted))
                    .ThenInclude(sr => sr.Staff)
                .Include(r => r.RoomEquipments.Where(re => !re.IsDeleted))
                    .ThenInclude(re => re.Equipment)
                .OrderBy(r => r.Building)
                .ThenBy(r => r.Floor)
                .ThenBy(r => r.Number)
                .ThenBy(r => r.Name)
                .ToListAsync();

            var result = rooms.Select(r => new RoomDto
            {
                Id = r.Id,
                Name = r.Name,
                Number = r.Number,
                Description = r.Description,
                Floor = r.Floor,
                Building = r.Building,
                Location = r.Location,
                Capacity = r.Capacity,
                Area = r.Area,
                IsActive = r.IsActive,
                AvailabilityStatus = r.AvailabilityStatus,
                PrimaryStaffId = r.PrimaryStaffId,
                PrimaryStaffName = r.PrimaryStaff != null 
                    ? $"{r.PrimaryStaff.LastName} {r.PrimaryStaff.FirstName} {r.PrimaryStaff.MiddleName}".Trim()
                    : null,
                Staff = r.StaffRooms.Select(sr => new RoomStaffDto
                {
                    StaffId = sr.StaffId,
                    StaffName = $"{sr.Staff.LastName} {sr.Staff.FirstName} {sr.Staff.MiddleName}".Trim(),
                    Position = sr.Staff.Position,
                    IsPrimary = sr.IsPrimary,
                    AssignedDate = sr.AssignedDate
                }).ToList(),
                Equipment = r.RoomEquipments.Select(re => new RoomEquipmentDto
                {
                    EquipmentId = re.EquipmentId,
                    EquipmentName = re.Equipment.Name,
                    Model = re.Equipment.Model,
                    IsPermanent = re.IsPermanent,
                    InstalledDate = re.InstalledDate
                }).ToList()
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка кабинетов");
            return StatusCode(500, new { message = "Ошибка при получении списка кабинетов", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить кабинет по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var room = await _context.Rooms
                .AsNoTracking()
                .Where(r => r.Id == id && !r.IsDeleted)
                .Include(r => r.PrimaryStaff)
                .Include(r => r.StaffRooms.Where(sr => !sr.IsDeleted))
                    .ThenInclude(sr => sr.Staff)
                .Include(r => r.RoomEquipments.Where(re => !re.IsDeleted))
                    .ThenInclude(re => re.Equipment)
                .Include(r => r.Appointments.Where(a => !a.IsDeleted))
                .FirstOrDefaultAsync();

            if (room == null)
                return NotFound(new { message = "Кабинет не найден" });

            var upcomingAppointments = room.Appointments
                .Where(a => a.ScheduledDateTime >= DateTime.UtcNow && 
                           a.Status != AppointmentStatus.Cancelled)
                .Count();

            var result = new RoomDto
            {
                Id = room.Id,
                Name = room.Name,
                Number = room.Number,
                Description = room.Description,
                Floor = room.Floor,
                Building = room.Building,
                Location = room.Location,
                Capacity = room.Capacity,
                Area = room.Area,
                IsActive = room.IsActive,
                AvailabilityStatus = room.AvailabilityStatus,
                PrimaryStaffId = room.PrimaryStaffId,
                PrimaryStaffName = room.PrimaryStaff != null 
                    ? $"{room.PrimaryStaff.LastName} {room.PrimaryStaff.FirstName} {room.PrimaryStaff.MiddleName}".Trim()
                    : null,
                Staff = room.StaffRooms.Select(sr => new RoomStaffDto
                {
                    StaffId = sr.StaffId,
                    StaffName = $"{sr.Staff.LastName} {sr.Staff.FirstName} {sr.Staff.MiddleName}".Trim(),
                    Position = sr.Staff.Position,
                    IsPrimary = sr.IsPrimary,
                    AssignedDate = sr.AssignedDate
                }).ToList(),
                Equipment = room.RoomEquipments.Select(re => new RoomEquipmentDto
                {
                    EquipmentId = re.EquipmentId,
                    EquipmentName = re.Equipment.Name,
                    Model = re.Equipment.Model,
                    IsPermanent = re.IsPermanent,
                    InstalledDate = re.InstalledDate
                }).ToList(),
                TotalAppointments = room.Appointments.Count,
                UpcomingAppointments = upcomingAppointments
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении кабинета {RoomId}", id);
            return StatusCode(500, new { message = "Ошибка при получении кабинета", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать кабинет
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRoomDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var room = new Room
            {
                Id = Guid.NewGuid(),
                Name = dto.Name,
                Number = dto.Number,
                Description = dto.Description,
                Floor = dto.Floor,
                Building = dto.Building,
                Location = dto.Location,
                Capacity = dto.Capacity,
                Area = dto.Area,
                IsActive = true,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                PrimaryStaffId = dto.PrimaryStaffId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Rooms.Add(room);

            // Назначение сотрудников
            if (dto.StaffIds != null && dto.StaffIds.Any())
            {
                foreach (var staffId in dto.StaffIds)
                {
                    var staffRoom = new StaffRoom
                    {
                        Id = Guid.NewGuid(),
                        StaffId = staffId,
                        RoomId = room.Id,
                        IsPrimary = staffId == dto.PrimaryStaffId,
                        AssignedDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.StaffRooms.Add(staffRoom);
                }
            }

            // Установка оборудования
            if (dto.EquipmentIds != null && dto.EquipmentIds.Any())
            {
                foreach (var equipmentId in dto.EquipmentIds)
                {
                    var roomEquipment = new RoomEquipment
                    {
                        Id = Guid.NewGuid(),
                        RoomId = room.Id,
                        EquipmentId = equipmentId,
                        IsPermanent = false,
                        InstalledDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.RoomEquipments.Add(roomEquipment);
                }
            }

            await _context.SaveChangesAsync();

            // Инвалидируем кэш справочников
            await _referenceDataService.InvalidateCacheAsync("rooms");

            // Отправляем SignalR уведомление всем подключенным клиентам
            await _hubContext.Clients.All.SendAsync("RoomCreated", new
            {
                id = room.Id,
                name = room.Name,
                number = room.Number,
                building = room.Building,
                floor = room.Floor
            });

            return CreatedAtAction(nameof(GetById), new { id = room.Id }, new { id = room.Id, message = "Кабинет успешно создан" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании кабинета");
            return StatusCode(500, new { message = "Ошибка при создании кабинета", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить кабинет
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRoomDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var room = await _context.Rooms
                .Where(r => r.Id == id && !r.IsDeleted)
                .FirstOrDefaultAsync();

            if (room == null)
                return NotFound(new { message = "Кабинет не найден" });

            room.Name = dto.Name;
            room.Number = dto.Number;
            room.Description = dto.Description;
            room.Floor = dto.Floor;
            room.Building = dto.Building;
            room.Location = dto.Location;
            room.Capacity = dto.Capacity;
            room.Area = dto.Area;
            room.IsActive = dto.IsActive;
            room.AvailabilityStatus = dto.AvailabilityStatus;
            room.PrimaryStaffId = dto.PrimaryStaffId;
            room.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Инвалидируем кэш справочников
            await _referenceDataService.InvalidateCacheAsync("rooms");

            // Отправляем SignalR уведомление всем подключенным клиентам
            await _hubContext.Clients.All.SendAsync("RoomUpdated", new
            {
                id = room.Id,
                name = room.Name,
                number = room.Number,
                building = room.Building,
                floor = room.Floor
            });

            return Ok(new { id = room.Id, message = "Кабинет успешно обновлен" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении кабинета {RoomId}", id);
            return StatusCode(500, new { message = "Ошибка при обновлении кабинета", error = ex.Message });
        }
    }

    /// <summary>
    /// Назначить сотрудника кабинету
    /// </summary>
    [HttpPost("{roomId}/staff/{staffId}")]
    [Authorize] // Убеждаемся, что требуется авторизация
    public async Task<IActionResult> AssignStaff(Guid roomId, Guid staffId, [FromBody] AssignStaffToRoomDto? dto = null)
    {
        try
        {
            _logger.LogInformation("Попытка назначения сотрудника {StaffId} кабинету {RoomId}", staffId, roomId);

            // Проверяем существование кабинета
            var room = await _context.Rooms
                .Where(r => r.Id == roomId && !r.IsDeleted)
                .FirstOrDefaultAsync();

            if (room == null)
            {
                _logger.LogWarning("Кабинет {RoomId} не найден", roomId);
                return NotFound(new { message = "Кабинет не найден" });
            }

            // Проверяем существование сотрудника
            var staff = await _context.Staff
                .Where(s => s.Id == staffId && !s.IsDeleted)
                .FirstOrDefaultAsync();

            if (staff == null)
            {
                _logger.LogWarning("Сотрудник {StaffId} не найден", staffId);
                return NotFound(new { message = "Сотрудник не найден" });
            }

            var existing = await _context.StaffRooms
                .Where(sr => sr.RoomId == roomId && sr.StaffId == staffId && !sr.IsDeleted)
                .FirstOrDefaultAsync();

            if (existing != null)
            {
                _logger.LogWarning("Сотрудник {StaffId} уже назначен кабинету {RoomId}", staffId, roomId);
                return BadRequest(new { message = "Сотрудник уже назначен этому кабинету" });
            }

            var staffRoom = new StaffRoom
            {
                Id = Guid.NewGuid(),
                StaffId = staffId,
                RoomId = roomId,
                IsPrimary = dto?.IsPrimary ?? false,
                AssignedDate = DateTime.UtcNow,
                Notes = dto?.Notes,
                CreatedAt = DateTime.UtcNow
            };

            _context.StaffRooms.Add(staffRoom);
            await _context.SaveChangesAsync();

            // Инвалидируем кэш справочников
            await _referenceDataService.InvalidateCacheAsync("rooms");

            // Отправляем SignalR уведомление
            await _hubContext.Clients.All.SendAsync("RoomUpdated", new
            {
                id = room.Id,
                name = room.Name,
                number = room.Number,
                building = room.Building,
                floor = room.Floor
            });

            _logger.LogInformation("Сотрудник {StaffId} успешно назначен кабинету {RoomId}", staffId, roomId);
            return Ok(new { message = "Сотрудник успешно назначен кабинету" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при назначении сотрудника {StaffId} кабинету {RoomId}", staffId, roomId);
            return StatusCode(500, new { message = "Ошибка при назначении сотрудника", error = ex.Message });
        }
    }

    /// <summary>
    /// Убрать сотрудника из кабинета
    /// </summary>
    [HttpDelete("{roomId}/staff/{staffId}")]
    public async Task<IActionResult> UnassignStaff(Guid roomId, Guid staffId)
    {
        try
        {
            var staffRoom = await _context.StaffRooms
                .Where(sr => sr.RoomId == roomId && sr.StaffId == staffId && !sr.IsDeleted)
                .FirstOrDefaultAsync();

            if (staffRoom == null)
                return NotFound(new { message = "Связь сотрудника с кабинетом не найдена" });

            staffRoom.IsDeleted = true;
            staffRoom.DeletedAt = DateTime.UtcNow;
            staffRoom.UnassignedDate = DateTime.UtcNow;
            staffRoom.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Сотрудник успешно убран из кабинета" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении сотрудника {StaffId} из кабинета {RoomId}", staffId, roomId);
            return StatusCode(500, new { message = "Ошибка при удалении сотрудника", error = ex.Message });
        }
    }

    /// <summary>
    /// Установить оборудование в кабинет
    /// </summary>
    [HttpPost("{roomId}/equipment/{equipmentId}")]
    public async Task<IActionResult> InstallEquipment(Guid roomId, Guid equipmentId, [FromBody] InstallEquipmentDto? dto = null)
    {
        try
        {
            var existing = await _context.RoomEquipments
                .Where(re => re.RoomId == roomId && re.EquipmentId == equipmentId && !re.IsDeleted)
                .FirstOrDefaultAsync();

            if (existing != null)
                return BadRequest(new { message = "Оборудование уже установлено в этом кабинете" });

            var roomEquipment = new RoomEquipment
            {
                Id = Guid.NewGuid(),
                RoomId = roomId,
                EquipmentId = equipmentId,
                IsPermanent = dto?.IsPermanent ?? false,
                InstalledDate = DateTime.UtcNow,
                Notes = dto?.Notes,
                CreatedAt = DateTime.UtcNow
            };

            // Обновляем текущее расположение оборудования
            var equipment = await _context.Equipment.FindAsync(equipmentId);
            if (equipment != null)
            {
                equipment.RoomId = roomId;
                equipment.UpdatedAt = DateTime.UtcNow;
            }

            _context.RoomEquipments.Add(roomEquipment);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Оборудование успешно установлено в кабинет" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при установке оборудования {EquipmentId} в кабинет {RoomId}", equipmentId, roomId);
            return StatusCode(500, new { message = "Ошибка при установке оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Убрать оборудование из кабинета
    /// </summary>
    [HttpDelete("{roomId}/equipment/{equipmentId}")]
    public async Task<IActionResult> RemoveEquipment(Guid roomId, Guid equipmentId)
    {
        try
        {
            var roomEquipment = await _context.RoomEquipments
                .Where(re => re.RoomId == roomId && re.EquipmentId == equipmentId && !re.IsDeleted)
                .FirstOrDefaultAsync();

            if (roomEquipment == null)
                return NotFound(new { message = "Оборудование не найдено в этом кабинете" });

            roomEquipment.IsDeleted = true;
            roomEquipment.DeletedAt = DateTime.UtcNow;
            roomEquipment.RemovedDate = DateTime.UtcNow;
            roomEquipment.UpdatedAt = DateTime.UtcNow;

            // Убираем текущее расположение, если оно указывало на этот кабинет
            var equipment = await _context.Equipment.FindAsync(equipmentId);
            if (equipment != null && equipment.RoomId == roomId)
            {
                equipment.RoomId = null;
                equipment.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(new { message = "Оборудование успешно убрано из кабинета" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении оборудования {EquipmentId} из кабинета {RoomId}", equipmentId, roomId);
            return StatusCode(500, new { message = "Ошибка при удалении оборудования", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить кабинет (мягкое удаление)
    /// ВАЖНО: Метод должен быть ПОСЛЕ всех более специфичных маршрутов
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            _logger.LogInformation("Попытка удаления кабинета {RoomId}", id);
            
            var room = await _context.Rooms
                .Where(r => r.Id == id && !r.IsDeleted)
                .FirstOrDefaultAsync();

            if (room == null)
            {
                _logger.LogWarning("Кабинет {RoomId} не найден или уже удален", id);
                return NotFound(new { message = "Кабинет не найден" });
            }

            // Мягкое удаление кабинета
            room.IsDeleted = true;
            room.DeletedAt = DateTime.UtcNow;
            room.UpdatedAt = DateTime.UtcNow;
            room.IsActive = false;

            // Также помечаем как удаленные связанные записи
            var staffRooms = await _context.StaffRooms
                .Where(sr => sr.RoomId == id && !sr.IsDeleted)
                .ToListAsync();
            foreach (var sr in staffRooms)
            {
                sr.IsDeleted = true;
                sr.DeletedAt = DateTime.UtcNow;
                sr.UnassignedDate = DateTime.UtcNow;
                sr.UpdatedAt = DateTime.UtcNow;
            }

            var roomEquipments = await _context.RoomEquipments
                .Where(re => re.RoomId == id && !re.IsDeleted)
                .ToListAsync();
            foreach (var re in roomEquipments)
            {
                re.IsDeleted = true;
                re.DeletedAt = DateTime.UtcNow;
                re.RemovedDate = DateTime.UtcNow;
                re.UpdatedAt = DateTime.UtcNow;
            }

            // Сохраняем все изменения в одной транзакции
            var savedCount = await _context.SaveChangesAsync();

            // Инвалидируем кэш справочников
            await _referenceDataService.InvalidateCacheAsync("rooms");

            // Отправляем SignalR уведомление всем подключенным клиентам
            await _hubContext.Clients.All.SendAsync("RoomDeleted", new { id = id });

            _logger.LogInformation("Кабинет {RoomId} успешно удален. Сохранено изменений: {Count}", id, savedCount);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении кабинета {RoomId}", id);
            return StatusCode(500, new { message = "Ошибка при удалении кабинета", error = ex.Message });
        }
    }

}

/// <summary>
/// DTO для назначения сотрудника кабинету
/// </summary>
public class AssignStaffToRoomDto
{
    public bool IsPrimary { get; set; } = false;
    public string? Notes { get; set; }
}

/// <summary>
/// DTO для установки оборудования в кабинет
/// </summary>
public class InstallEquipmentDto
{
    public bool IsPermanent { get; set; } = false;
    public string? Notes { get; set; }
}

