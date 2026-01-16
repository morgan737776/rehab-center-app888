using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using MediatR;
using DotNetCore.CAP;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Queries;
using RehabCenter.Application.Commands;
using RehabCenter.Application.Events;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class StaffController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly IMediator _mediator;
    private readonly ICapPublisher _capPublisher;
    private readonly ILogger<StaffController> _logger;
    private const string CACHE_KEY_ACTIVE_STAFF = "active_staff_list";
    private static readonly TimeSpan CACHE_DURATION = TimeSpan.FromMinutes(5);

    public StaffController(RehabCenterDbContext context, IMemoryCache cache, IMediator mediator, ICapPublisher capPublisher, ILogger<StaffController> logger)
    {
        _context = context;
        _cache = cache;
        _mediator = mediator;
        _capPublisher = capPublisher;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? position, 
        [FromQuery] bool? isActive,
        [FromQuery] bool? excludeAdmins,
        [FromQuery] bool? excludeFromSchedule,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.Staff
            .AsNoTracking()
            .Where(s => !s.IsDeleted)
            .AsQueryable();

        // Исключаем системных администраторов, если указано
        if (excludeAdmins == true)
        {
            query = query.Where(s => s.Position != "System Administrator" && s.Position != "Системный администратор");
        }

        if (!string.IsNullOrEmpty(position))
            query = query.Where(s => s.Position.Contains(position));

        if (isActive.HasValue)
            query = query.Where(s => s.IsActive == isActive.Value);

        // Исключаем сотрудников из расписания, если указано
        if (excludeFromSchedule == true)
        {
            query = query.Where(s => s.ExcludeFromSchedule == false);
        }

        var totalCount = await query.CountAsync();

        // Оптимизация: загружаем ID сотрудников для последующих запросов
        var staffIds = await query
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => s.Id)
            .ToListAsync();

        // Загружаем данные сотрудников с оптимизированными подсчетами
        var staff = await _context.Staff
            .AsNoTracking()
            .Where(s => staffIds.Contains(s.Id) && !s.IsDeleted)
            .Select(s => new
            {
                s.Id,
                FullName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                s.FirstName,
                s.LastName,
                s.MiddleName,
                s.Position,
                s.Specialization,
                s.Email,
                s.Phone,
                s.IsActive,
                s.ExcludeFromSchedule,
                s.HireDate,
                s.TerminationDate,
                UserEmail = s.User != null ? s.User.Email : null,
                // Оптимизация: подсчеты выполняются в одном запросе
                UpcomingAbsences = s.Absences.Count(a => !a.IsDeleted && a.EndDate >= DateTime.UtcNow && !a.IsApproved),
                AppointmentsCount = s.Appointments.Count(a => !a.IsDeleted && a.ScheduledDateTime.Date == DateTime.UtcNow.Date)
            })
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .ToListAsync();

        return Ok(new
        {
            data = staff,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    /// <summary>
    /// Получить только активный персонал
    /// </summary>
    [HttpGet("active")]
    public async Task<IActionResult> GetActive()
    {
        if (_cache.TryGetValue(CACHE_KEY_ACTIVE_STAFF, out object? cachedStaff))
        {
            return Ok(cachedStaff);
        }

        var staff = await _context.Staff
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.IsActive && !s.ExcludeFromSchedule)
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .Select(s => new
            {
                s.Id,
                FullName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                s.FirstName,
                s.LastName,
                s.MiddleName,
                s.Position,
                s.Specialization,
                s.Email,
                s.Phone,
                s.IsActive,
                s.ExcludeFromSchedule,
                UserEmail = s.User != null ? s.User.Email : null
            })
            .ToListAsync();

        _cache.Set(CACHE_KEY_ACTIVE_STAFF, staff, CACHE_DURATION);
        return Ok(staff);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        // Используем CQRS Query для получения сотрудника
        var query = new GetStaffByIdQuery(id);
        var staff = await _mediator.Send(query);

        if (staff == null)
            return NotFound();

        return Ok(staff);
    }

    [HttpGet("{id}/details")]
    public async Task<IActionResult> GetByIdWithDetails(Guid id)
    {
        // Полная версия с дополнительными данными для обратной совместимости
        var staff = await _context.Staff
            .AsNoTracking()
            .Where(s => s.Id == id && !s.IsDeleted)
            .Select(s => new
            {
                s.Id,
                FullName = $"{s.LastName} {s.FirstName} {s.MiddleName ?? ""}".Trim(),
                s.FirstName,
                s.LastName,
                s.MiddleName,
                s.DateOfBirth,
                Age = s.DateOfBirth != DateTime.MinValue && s.DateOfBirth.Year > 1900 
                    ? DateTime.Today.Year - s.DateOfBirth.Year - (DateTime.Today.DayOfYear < s.DateOfBirth.DayOfYear ? 1 : 0)
                    : (int?)null,
                s.Gender,
                s.Position,
                s.Specialization,
                s.Email,
                s.Phone,
                s.Address,
                s.Qualifications,
                s.MedicalLicense,
                s.LicenseExpiryDate,
                s.CertificatesJson,
                s.IsActive,
                s.HireDate,
                s.TerminationDate,
                s.WorkScheduleJson,
                UserEmail = s.User != null ? s.User.Email : null,
                s.UserId,
                Absences = s.Absences
                    .Where(a => !a.IsDeleted)
                    .OrderByDescending(a => a.StartDate)
                    .Select(a => new
                    {
                        a.Id,
                        a.StartDate,
                        a.EndDate,
                        a.AbsenceType,
                        a.Reason,
                        a.IsApproved
                    }),
                UpcomingAppointments = s.Appointments
                    .Where(a => !a.IsDeleted && a.ScheduledDateTime >= DateTime.UtcNow.Date)
                    .OrderBy(a => a.ScheduledDateTime)
                    .Take(10)
                    .Select(a => new
                    {
                        a.Id,
                        a.ScheduledDateTime,
                        PatientName = $"{a.Patient.LastName} {a.Patient.FirstName}",
                        ServiceName = a.Service.Name,
                        a.Status
                    }),
                TotalAppointments = s.Appointments.Count(a => !a.IsDeleted),
                CompletedProcedures = s.CompletedProcedures.Count(p => !p.IsDeleted),
                // Связи с кабинетами
                Rooms = s.StaffRooms
                    .Where(sr => !sr.IsDeleted && sr.UnassignedDate == null)
                    .Select(sr => new
                    {
                        sr.Id,
                        sr.RoomId,
                        RoomName = sr.Room.Name,
                        RoomNumber = sr.Room.Number,
                        sr.IsPrimary,
                        sr.AssignedDate
                    })
                    .ToList(),
                // Связи с оборудованием
                Equipment = s.StaffEquipments
                    .Where(se => !se.IsDeleted && se.UnassignedDate == null)
                    .Select(se => new
                    {
                        se.Id,
                        se.EquipmentId,
                        EquipmentName = se.Equipment.Name,
                        EquipmentModel = se.Equipment.Model,
                        se.IsResponsible,
                        se.AssignedDate
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (staff == null)
            return NotFound();

        return Ok(staff);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateStaffDto dto)
    {
        // Используем CQRS Command для создания сотрудника
        var commandDto = new RehabCenter.Application.Commands.CreateStaffDto
        {
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            MiddleName = dto.MiddleName,
            DateOfBirth = dto.DateOfBirth,
            Gender = dto.Gender,
            Phone = dto.Phone,
            Email = dto.Email,
            Address = dto.Address,
            Position = dto.Position,
            Specialization = dto.Specialization,
            Qualifications = dto.Qualifications,
            MedicalLicense = dto.MedicalLicense,
            LicenseExpiryDate = dto.LicenseExpiryDate,
            CertificatesJson = dto.CertificatesJson,
            HireDate = dto.HireDate,
            WorkScheduleJson = dto.WorkScheduleJson,
            ExcludeFromSchedule = dto.ExcludeFromSchedule
        };
        var command = new CreateStaffCommand(commandDto);
        var staff = await _mediator.Send(command);

        // Инвалидация кэша
        _cache.Remove(CACHE_KEY_ACTIVE_STAFF);

        // Извлекаем данные из динамического объекта
        var staffId = ((dynamic)staff).Id;
        var firstName = ((dynamic)staff).FirstName?.ToString() ?? string.Empty;
        var lastName = ((dynamic)staff).LastName?.ToString() ?? string.Empty;
        var middleName = ((dynamic)staff).MiddleName?.ToString();
        var positionStr = ((dynamic)staff).Position?.ToString();
        var email = ((dynamic)staff).Email?.ToString();
        var phone = ((dynamic)staff).Phone?.ToString();
        var userId = Guid.TryParse(HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;

        // Публикация события через MediatR для инвалидации Redis кэша
        var fullName = $"{lastName} {firstName} {middleName ?? ""}".Trim();
        await _mediator.Publish(new RehabCenter.Application.Events.StaffCreatedNotification(
            Guid.Parse(staffId.ToString() ?? Guid.Empty.ToString()),
            fullName,
            positionStr ?? string.Empty,
            DateTime.UtcNow
        ));
        
        // Публикуем событие создания сотрудника
        await _capPublisher.PublishAsync("staff.created", new StaffCreatedEvent
        {
            StaffId = Guid.Parse(staffId.ToString() ?? Guid.Empty.ToString()),
            FirstName = firstName,
            LastName = lastName,
            MiddleName = middleName,
            Position = positionStr ?? string.Empty,
            Email = email,
            Phone = phone,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        });

        return CreatedAtAction(nameof(GetById), new { id = staffId }, staff);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateStaffDto dto)
    {
        var staff = await _context.Staff
            .Include(s => s.StaffRooms)
            .Include(s => s.StaffEquipments)
            .FirstOrDefaultAsync(s => s.Id == id);
            
        if (staff == null || staff.IsDeleted)
            return NotFound();

        // Обновление основных полей
        // Обновляем все поля, которые переданы в DTO (включая пустые строки)
        if (dto.FirstName != null) staff.FirstName = dto.FirstName;
        if (dto.LastName != null) staff.LastName = dto.LastName;
        if (dto.Phone != null) staff.Phone = dto.Phone;
        if (dto.Position != null) staff.Position = dto.Position;
        if (dto.HireDate.HasValue) staff.HireDate = dto.HireDate.Value;
        
        // Для опциональных полей обновляем если передано (включая пустые строки)
        // Пустая строка "" не равна null, поэтому проверка != null сработает
        if (dto.MiddleName != null) staff.MiddleName = dto.MiddleName;
        if (dto.Email != null) staff.Email = dto.Email;
        if (dto.Address != null) staff.Address = dto.Address;
        if (dto.Specialization != null) staff.Specialization = dto.Specialization;
        if (dto.Qualifications != null) staff.Qualifications = dto.Qualifications;
        if (dto.MedicalLicense != null) staff.MedicalLicense = dto.MedicalLicense;
        if (dto.LicenseExpiryDate.HasValue) staff.LicenseExpiryDate = dto.LicenseExpiryDate;
        if (dto.CertificatesJson != null) staff.CertificatesJson = dto.CertificatesJson;
        if (dto.WorkScheduleJson != null) staff.WorkScheduleJson = dto.WorkScheduleJson;
        if (dto.IsActive.HasValue) staff.IsActive = dto.IsActive.Value;
        if (dto.TerminationDate.HasValue) staff.TerminationDate = dto.TerminationDate;
        if (dto.ExcludeFromSchedule.HasValue) staff.ExcludeFromSchedule = dto.ExcludeFromSchedule.Value;
        staff.UpdatedAt = DateTime.UtcNow;

        // Обновление связей с кабинетами
        if (dto.RoomIds != null)
        {
            // Помечаем старые связи как удаленные (если они не в новом списке)
            var currentRoomIds = staff.StaffRooms
                .Where(sr => !sr.IsDeleted && sr.UnassignedDate == null)
                .Select(sr => sr.RoomId)
                .ToList();
            
            var roomsToRemove = staff.StaffRooms
                .Where(sr => !sr.IsDeleted && sr.UnassignedDate == null && !dto.RoomIds.Contains(sr.RoomId))
                .ToList();
            
            foreach (var staffRoom in roomsToRemove)
            {
                staffRoom.UnassignedDate = DateTime.UtcNow;
                staffRoom.IsDeleted = true;
                staffRoom.UpdatedAt = DateTime.UtcNow;
            }

            // Добавляем новые связи
            var roomsToAdd = dto.RoomIds
                .Where(roomId => !currentRoomIds.Contains(roomId))
                .ToList();

            foreach (var roomId in roomsToAdd)
            {
                // Проверяем, существует ли кабинет
                var roomExists = await _context.Rooms.AnyAsync(r => r.Id == roomId && !r.IsDeleted);
                if (roomExists)
                {
                    var isPrimary = dto.PrimaryRoomId == roomId;
                    // Если устанавливаем новый основной кабинет, снимаем флаг с остальных
                    if (isPrimary)
                    {
                        foreach (var sr in staff.StaffRooms.Where(sr => !sr.IsDeleted && sr.IsPrimary))
                        {
                            sr.IsPrimary = false;
                        }
                    }
                    
                    var staffRoom = new StaffRoom
                    {
                        Id = Guid.NewGuid(),
                        StaffId = staff.Id,
                        RoomId = roomId,
                        IsPrimary = isPrimary,
                        AssignedDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    staff.StaffRooms.Add(staffRoom);
                }
            }

            // Обновляем флаг основного кабинета, если указан
            if (dto.PrimaryRoomId.HasValue && dto.RoomIds.Contains(dto.PrimaryRoomId.Value))
            {
                foreach (var sr in staff.StaffRooms.Where(sr => !sr.IsDeleted && sr.RoomId == dto.PrimaryRoomId.Value))
                {
                    sr.IsPrimary = true;
                }
                // Снимаем флаг с остальных
                foreach (var sr in staff.StaffRooms.Where(sr => !sr.IsDeleted && sr.RoomId != dto.PrimaryRoomId.Value))
                {
                    sr.IsPrimary = false;
                }
            }
        }

        // Обновление связей с оборудованием
        if (dto.EquipmentIds != null)
        {
            // Помечаем старые связи как удаленные (если они не в новом списке)
            var currentEquipmentIds = staff.StaffEquipments
                .Where(se => !se.IsDeleted && se.UnassignedDate == null)
                .Select(se => se.EquipmentId)
                .ToList();
            
            var equipmentToRemove = staff.StaffEquipments
                .Where(se => !se.IsDeleted && se.UnassignedDate == null && !dto.EquipmentIds.Contains(se.EquipmentId))
                .ToList();
            
            foreach (var staffEquipment in equipmentToRemove)
            {
                staffEquipment.UnassignedDate = DateTime.UtcNow;
                staffEquipment.IsDeleted = true;
                staffEquipment.UpdatedAt = DateTime.UtcNow;
            }

            // Добавляем новые связи
            var equipmentToAdd = dto.EquipmentIds
                .Where(equipmentId => !currentEquipmentIds.Contains(equipmentId))
                .ToList();

            foreach (var equipmentId in equipmentToAdd)
            {
                // Проверяем, существует ли оборудование
                var equipmentExists = await _context.Equipment.AnyAsync(e => e.Id == equipmentId && !e.IsDeleted);
                if (equipmentExists)
                {
                    var staffEquipment = new StaffEquipment
                    {
                        Id = Guid.NewGuid(),
                        StaffId = staff.Id,
                        EquipmentId = equipmentId,
                        IsResponsible = false, // По умолчанию не ответственный
                        AssignedDate = DateTime.UtcNow,
                        CreatedAt = DateTime.UtcNow
                    };
                    staff.StaffEquipments.Add(staffEquipment);
                }
            }
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Конфликт обновления сотрудника {StaffId}", id);
            return Conflict(new { message = "Ресурс был изменен другим пользователем. Пожалуйста, обновите страницу и попробуйте снова." });
        }

        // Инвалидация кэша при изменении статуса активности
        if (dto.IsActive.HasValue)
        {
            _cache.Remove(CACHE_KEY_ACTIVE_STAFF);
        }

        // Публикация события через MediatR для инвалидации Redis кэша
        await _mediator.Publish(new RehabCenter.Application.Events.StaffUpdatedNotification(id, DateTime.UtcNow));

        // Публикация события через CAP для асинхронной обработки
        var userId = Guid.TryParse(HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;
        
        await _capPublisher.PublishAsync("staff.updated", new StaffUpdatedEvent
        {
            StaffId = staff.Id,
            Position = dto.Position ?? staff.Position,
            Email = dto.Email ?? staff.Email,
            Phone = dto.Phone ?? staff.Phone,
            UpdatedAt = DateTime.UtcNow,
            UpdatedBy = userId
        });

        // Возвращаем обновленные данные сотрудника через GetById endpoint
        var query = new GetStaffByIdQuery(id);
        var updatedStaff = await _mediator.Send(query);

        return Ok(updatedStaff);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        // Используем IgnoreQueryFilters() чтобы найти даже удаленного сотрудника для проверки
        var staff = await _context.Staff
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == id);
            
        if (staff == null)
            return NotFound(new { message = "Сотрудник не найден" });

        if (staff.IsDeleted)
            return NotFound(new { message = "Сотрудник уже удален" });

        // Помечаем сотрудника как удаленного
        staff.IsDeleted = true;
        staff.DeletedAt = DateTime.UtcNow;
        staff.IsActive = false;
        staff.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Инвалидация всех кэшей, связанных с персоналом
        _cache.Remove(CACHE_KEY_ACTIVE_STAFF);
        
        // Публикация события удаления через MediatR для инвалидации Redis кэша
        var userId = Guid.TryParse(HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;
        var fullName = $"{staff.LastName} {staff.FirstName} {staff.MiddleName ?? ""}".Trim();
        
        await _mediator.Publish(new RehabCenter.Application.Events.StaffDeletedNotification(
            staff.Id,
            fullName,
            DateTime.UtcNow
        ));
        
        // Публикация события удаления через CAP для распределенных систем
        // await _capPublisher.PublishAsync("staff.deleted", new { StaffId = staff.Id, DeletedAt = DateTime.UtcNow, DeletedBy = userId });

        return NoContent();
    }

    // Отпуска и больничные
    [HttpGet("{id}/absences")]
    public async Task<IActionResult> GetAbsences(Guid id, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var query = _context.StaffAbsences
            .AsNoTracking()
            .Where(a => a.StaffId == id && !a.IsDeleted)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(a => a.EndDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.StartDate <= endDate.Value);

        var absences = await query
            .OrderByDescending(a => a.StartDate)
            .Select(a => new
            {
                a.Id,
                a.StartDate,
                a.EndDate,
                a.AbsenceType,
                a.Reason,
                a.IsApproved
            })
            .ToListAsync();

        return Ok(absences);
    }

    [HttpPost("{id}/absences")]
    [Authorize(Policy = "AdminOrManager")]
    public async Task<IActionResult> AddAbsence(Guid id, [FromBody] CreateAbsenceDto dto)
    {
        var staff = await _context.Staff.FindAsync(id);
        if (staff == null || staff.IsDeleted)
            return NotFound();

        // Валидация дат
        if (dto.EndDate < dto.StartDate)
        {
            return BadRequest(new { message = "Дата окончания не может быть раньше даты начала" });
        }

        // Проверка пересечений с существующими отпусками
        var overlappingAbsences = await _context.StaffAbsences
            .Where(a => a.StaffId == id &&
                       !a.IsDeleted &&
                       ((a.StartDate <= dto.StartDate && a.EndDate >= dto.StartDate) ||
                        (a.StartDate <= dto.EndDate && a.EndDate >= dto.EndDate) ||
                        (a.StartDate >= dto.StartDate && a.EndDate <= dto.EndDate)))
            .ToListAsync();

        if (overlappingAbsences.Any())
        {
            return BadRequest(new { 
                message = "Период пересекается с существующим отпуском или больничным",
                overlappingAbsences = overlappingAbsences.Select(a => new
                {
                    a.Id,
                    a.StartDate,
                    a.EndDate,
                    a.AbsenceType
                })
            });
        }

        var absence = new StaffAbsence
        {
            Id = Guid.NewGuid(),
            StaffId = id,
            StartDate = dto.StartDate.Date,
            EndDate = dto.EndDate.Date,
            AbsenceType = dto.AbsenceType,
            Reason = dto.Reason,
            IsApproved = dto.IsApproved ?? false,
            CreatedAt = DateTime.UtcNow
        };

        _context.StaffAbsences.Add(absence);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAbsences), new { id }, new
        {
            absence.Id,
            absence.StartDate,
            absence.EndDate,
            absence.AbsenceType,
            absence.Reason,
            absence.IsApproved
        });
    }

    [HttpGet("schedule/{id}")]
    public async Task<IActionResult> GetSchedule(Guid id, [FromQuery] DateTime startDate, [FromQuery] DateTime endDate)
    {
        var appointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.StaffId == id && 
                       !a.IsDeleted && 
                       a.ScheduledDateTime >= startDate && 
                       a.ScheduledDateTime <= endDate)
            .OrderBy(a => a.ScheduledDateTime)
            .Select(a => new
            {
                a.Id,
                a.ScheduledDateTime,
                a.DurationMinutes,
                a.Status,
                PatientName = $"{a.Patient.LastName} {a.Patient.FirstName}",
                ServiceName = a.Service.Name,
                ResourceName = a.Resource != null ? a.Resource.Name : null,
                a.Notes
            })
            .ToListAsync();

        return Ok(appointments);
    }
}

public class CreateStaffDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public int Gender { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string Position { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public string? Qualifications { get; set; }
    public string? MedicalLicense { get; set; }
    public DateTime? LicenseExpiryDate { get; set; }
    public string? CertificatesJson { get; set; }
    public DateTime? HireDate { get; set; }
    public string? WorkScheduleJson { get; set; }
    public bool ExcludeFromSchedule { get; set; } = false;
}

public class UpdateStaffDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Position { get; set; }
    public string? Specialization { get; set; }
    public string? Qualifications { get; set; }
    public string? MedicalLicense { get; set; }
    public DateTime? LicenseExpiryDate { get; set; }
    public string? CertificatesJson { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? TerminationDate { get; set; }
    public string? WorkScheduleJson { get; set; }
    public DateTime? HireDate { get; set; }
    public bool? ExcludeFromSchedule { get; set; }
    // Связи с кабинетами и оборудованием
    public List<Guid>? RoomIds { get; set; }
    public List<Guid>? EquipmentIds { get; set; }
    public Guid? PrimaryRoomId { get; set; } // Основной кабинет
}

public class CreateAbsenceDto
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string AbsenceType { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public bool? IsApproved { get; set; }
}
