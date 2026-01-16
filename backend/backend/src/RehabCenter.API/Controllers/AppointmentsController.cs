using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MediatR;
using RehabCenter.Core.Enums;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Exceptions;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.DTOs.Schedule;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Application.Queries;
using RehabCenter.Application.Commands;
using DotNetCore.CAP;
using RehabCenter.Application.Events;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")] // Обратная совместимость: старый маршрут без версии
[ApiVersion("1.0")] // Версия по умолчанию
[Authorize]
public class AppointmentsController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly RehabCenter.API.Services.ISignalRService _signalRService;
    private readonly RehabCenter.Application.Services.Interfaces.IAuditService _auditService;
    private readonly RehabCenter.Application.Services.IResourceAllocationService _resourceAllocationService;
    private readonly RehabCenter.Application.Services.StaffAvailabilityService _staffAvailabilityService;
    private readonly RehabCenter.Application.Services.Interfaces.IAppointmentValidationService _appointmentValidationService;
    private readonly ILogger<AppointmentsController> _logger;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;
    private readonly IMediator _mediator;
    private readonly ICapPublisher _capPublisher;
    private readonly IEncounterService _encounterService;
    private readonly RehabCenter.Application.Services.Interfaces.IEncounterSyncService _encounterSyncService;

    public AppointmentsController(
        RehabCenterDbContext context,
        RehabCenter.API.Services.ISignalRService signalRService,
        RehabCenter.Application.Services.Interfaces.IAuditService auditService,
        RehabCenter.Application.Services.IResourceAllocationService resourceAllocationService,
        RehabCenter.Application.Services.StaffAvailabilityService staffAvailabilityService,
        RehabCenter.Application.Services.Interfaces.IAppointmentValidationService appointmentValidationService,
        ILogger<AppointmentsController> logger,
        ICacheService cache,
        IConfiguration configuration,
        IMediator mediator,
        ICapPublisher capPublisher,
        IEncounterService encounterService,
        RehabCenter.Application.Services.Interfaces.IEncounterSyncService encounterSyncService)
    {
        _context = context;
        _signalRService = signalRService;
        _auditService = auditService;
        _resourceAllocationService = resourceAllocationService;
        _staffAvailabilityService = staffAvailabilityService;
        _appointmentValidationService = appointmentValidationService;
        _logger = logger;
        _cache = cache;
        _configuration = configuration;
        _mediator = mediator;
        _capPublisher = capPublisher;
        _encounterService = encounterService;
        _encounterSyncService = encounterSyncService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] DateTime? startDate, 
        [FromQuery] DateTime? endDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        try
        {
        // Кэшируем назначения по диапазону дат (TTL 3 минуты для баланса между актуальностью и производительностью)
        var cacheKey = $"appointments:list:start:{startDate?.ToString("yyyy-MM-dd") ?? "all"}:end:{endDate?.ToString("yyyy-MM-dd") ?? "all"}:page:{page}:size:{pageSize}";
        var cacheTTL = TimeSpan.FromMinutes(3); // Увеличено для снижения нагрузки
        
        var cached = await _cache.GetAsync<object>(cacheKey);
        if (cached != null)
        {
            return Ok(cached);
        }

        var baseQuery = _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted);

        if (startDate.HasValue)
            baseQuery = baseQuery.Where(a => a.ScheduledDateTime >= startDate.Value);

        if (endDate.HasValue)
            baseQuery = baseQuery.Where(a => a.ScheduledDateTime <= endDate.Value);

        var totalCount = await baseQuery.CountAsync();

        var appointmentIds = await baseQuery
            .OrderBy(a => a.ScheduledDateTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => a.Id)
            .ToListAsync();

        // Загружаем назначения с основными данными (с защитой от null)
        var appointments = await baseQuery
            .Where(a => appointmentIds.Contains(a.Id))
            .OrderBy(a => a.ScheduledDateTime)
            .Select(a => new
            {
                a.Id,
                a.PatientId,
                PatientName = a.Patient != null 
                    ? $"{a.Patient.LastName} {a.Patient.FirstName} {a.Patient.MiddleName ?? ""}".Trim() 
                    : null,
                a.StaffId,
                StaffName = a.Staff != null 
                    ? $"{a.Staff.LastName} {a.Staff.FirstName} {a.Staff.MiddleName ?? ""}".Trim() 
                    : null,
                a.ServiceId,
                ServiceName = a.Service != null ? a.Service.Name : null,
                a.ResourceId,
                ResourceName = a.Resource != null ? a.Resource.Name : null,
                a.RoomId,
                RoomName = a.Room != null ? a.Room.Name : null,
                RoomNumber = a.Room != null ? a.Room.Number : null,
                a.ScheduledDateTime,
                EndTime = a.ScheduledDateTime.AddMinutes(a.DurationMinutes),
                a.DurationMinutes,
                Status = a.Status.ToString(),
                a.FormType,
                a.Notes,
                // Повторяющиеся назначения (RRULE)
                RecurrenceRule = a.RecurrenceRule,
                RecurrenceEndDate = a.RecurrenceEndDate,
                RecurrenceCount = a.RecurrenceCount,
                ParentAppointmentId = a.ParentAppointmentId
            })
            .ToListAsync();

        // Загружаем ресурсы для всех назначений одним запросом
        // Используем безопасную проекцию с проверкой на null
        var appointmentResources = await _context.AppointmentResources
            .AsNoTracking()
            .Where(ar => appointmentIds.Contains(ar.AppointmentId) && !ar.IsDeleted)
            .Join(_context.Resources.Where(r => !r.IsDeleted),
                ar => ar.ResourceId,
                r => r.Id,
                (ar, r) => new
                {
                    ar.AppointmentId,
                    ResourceId = ar.ResourceId,
                    ResourceName = r != null ? r.Name : null,
                    ResourceType = r != null ? (int)r.ResourceType : 0,
                    ar.Role,
                    ar.StartTime,
                    ar.EndTime
                })
            .ToListAsync();

        // Группируем ресурсы по назначениям
        var resourcesByAppointment = appointmentResources
            .GroupBy(ar => ar.AppointmentId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Загружаем сотрудников для всех назначений (используем существующий appointmentIds)
        var appointmentStaffList = await _context.AppointmentStaff
            .Where(as_ => appointmentIds.Contains(as_.AppointmentId) && !as_.IsDeleted)
            .Include(as_ => as_.Staff)
            .ToListAsync();

        var staffByAppointment = appointmentStaffList
            .GroupBy(as_ => as_.AppointmentId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Объединяем данные
        var result = appointments.Select(a =>
        {
            object resources;
            if (resourcesByAppointment.ContainsKey(a.Id))
            {
                resources = resourcesByAppointment[a.Id].Select(ar => new
                {
                    ar.ResourceId,
                    ar.ResourceName,
                    ar.ResourceType,
                    ar.Role,
                    ar.StartTime,
                    ar.EndTime
                }).ToList();
            }
            else
            {
                resources = new List<object>();
            }

            object staffMembers;
            if (staffByAppointment.ContainsKey(a.Id))
            {
                staffMembers = staffByAppointment[a.Id].Select(as_ => new
                {
                    as_.StaffId,
                    StaffName = $"{as_.Staff.LastName} {as_.Staff.FirstName} {as_.Staff.MiddleName ?? ""}".Trim(),
                    as_.Role,
                    as_.IsPrimary,
                    as_.Notes
                }).ToList();
            }
            else
            {
                // Для обратной совместимости - создаем запись из основного сотрудника
                staffMembers = new List<object>
                {
                    new
                    {
                        StaffId = a.StaffId,
                        StaffName = a.StaffName,
                        Role = "Primary",
                        IsPrimary = true,
                        Notes = (string?)null
                    }
                };
            }

            return new
            {
                a.Id,
                a.PatientId,
                a.PatientName,
                a.StaffId,
                a.StaffName,
                StaffMembers = staffMembers,
                a.ServiceId,
                a.ServiceName,
                a.ResourceId,
                a.ResourceName,
                a.RoomId,
                a.RoomName,
                a.RoomNumber,
                Resources = resources,
                a.ScheduledDateTime,
                a.EndTime,
                a.DurationMinutes,
                a.Status,
                a.FormType,
                a.Notes,
                // Повторяющиеся назначения (RRULE)
                RecurrenceRule = a.RecurrenceRule,
                RecurrenceEndDate = a.RecurrenceEndDate,
                RecurrenceCount = a.RecurrenceCount,
                ParentAppointmentId = a.ParentAppointmentId
            };
        }).ToList();

        var response = new
        {
            data = result,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        };

        // Кэшируем назначения с TTL 3 минуты (увеличено для снижения нагрузки)
        await _cache.SetWithTagsAsync(
            cacheKey, 
            response, 
            new[] { "appointments", "appointments:list" }, 
            cacheTTL);

        return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка назначений");
            return StatusCode(500, new { message = "Ошибка при получении списка назначений", error = ex.Message });
        }
    }

    [HttpGet("today")]
    public async Task<IActionResult> GetToday()
    {
        var today = DateTime.UtcNow.Date;
        return await GetAll(today, today.AddDays(1));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        // Используем CQRS Query для получения назначения
        var query = new GetAppointmentByIdQuery(id);
        var appointment = await _mediator.Send(query);

        if (appointment == null)
            return NotFound();

        return Ok(appointment);
    }

    /// <summary>
    /// Создать назначение с множественными ресурсами (новый метод)
    /// </summary>
    [HttpPost("with-resources")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> CreateWithResources([FromBody] RehabCenter.Application.DTOs.Schedule.CreateAppointmentWithResourcesDto dto)
    {
        try
        {
            // Если включена автоматическая оптимизация, используем сервис
            if (dto.AutoOptimizeResources)
            {
                var service = await _context.Services
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s => s.Id == dto.ServiceId && !s.IsDeleted);

                if (service == null)
                    return BadRequest(new { message = "Услуга не найдена" });

                var requiredTypes = dto.Resources
                    .Select(r => _context.Resources
                        .AsNoTracking()
                        .Where(res => res.Id == r.ResourceId && !res.IsDeleted)
                        .Select(res => res.ResourceType)
                        .FirstOrDefault())
                    .Where(t => t != default)
                    .Distinct()
                    .ToList();

                var allocationRequest = new RehabCenter.Application.DTOs.Schedule.ResourceAllocationRequestDto
                {
                    ServiceId = dto.ServiceId,
                    PreferredDateTime = dto.ScheduledDateTime,
                    DurationMinutes = dto.DurationMinutes,
                    RequiredResourceTypes = requiredTypes,
                    PreferredResourceIds = dto.PreferredResourceIds,
                    SearchRangeDays = 7,
                    MaxSuggestions = 5
                };

                var optimized = await _resourceAllocationService.OptimizeResourceAllocationAsync(allocationRequest);
                
                // Используем оптимизированное время и ресурсы
                dto.ScheduledDateTime = optimized.RecommendedDateTime;
                dto.Resources = optimized.AllocatedResources.Select(r => new RehabCenter.Application.DTOs.Schedule.AppointmentResourceRequestDto
                {
                    ResourceId = r.ResourceId,
                    Role = r.Role,
                    StartTime = r.StartTime,
                    EndTime = r.EndTime
                }).ToList();
            }

            // Проверяем доступность всех ресурсов
            var resourceIds = dto.Resources.Select(r => r.ResourceId).ToList();
            if (dto.PrimaryResourceId.HasValue && !resourceIds.Contains(dto.PrimaryResourceId.Value))
                resourceIds.Add(dto.PrimaryResourceId.Value);

            var availabilityRequest = new RehabCenter.Application.DTOs.Schedule.CheckResourceAvailabilityRequestDto
            {
                ResourceIds = resourceIds,
                StartTime = dto.ScheduledDateTime,
                EndTime = dto.ScheduledDateTime.AddMinutes(dto.DurationMinutes)
            };

            var availability = await _resourceAllocationService.CheckResourceAvailabilityAsync(availabilityRequest);
            
            if (!availability.AllAvailable)
            {
                return BadRequest(new
                {
                    message = "Не все ресурсы доступны в указанное время",
                    unavailableResources = availability.UnavailableResourceNames,
                    details = availability.Resources.Where(r => !r.IsAvailable).Select(r => new
                    {
                        r.ResourceName,
                        r.UnavailabilityReason,
                        r.Conflicts,
                        r.AvailableSlots
                    })
                });
            }

            // Проверяем доступность сотрудника (график работы и отпуска)
            var staffAvailability = await _staffAvailabilityService.CheckAvailabilityAsync(
                dto.StaffId,
                dto.ScheduledDateTime,
                dto.DurationMinutes);

            if (!staffAvailability.IsAvailable)
            {
                await _signalRService.ConflictDetectedAsync(
                    dto.StaffId.ToString(),
                    string.Empty,
                    dto.ScheduledDateTime,
                    "staff_unavailable"
                );
                return BadRequest(new { 
                    message = staffAvailability.Reason ?? "Сотрудник недоступен в это время",
                    reason = staffAvailability.Reason,
                    absenceType = staffAvailability.AbsenceType
                });
            }

            // Проверяем конфликт сотрудника (другие назначения)
            var staffConflicts = await _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted &&
                           a.Status != AppointmentStatus.Cancelled &&
                           a.StaffId == dto.StaffId &&
                           ((a.ScheduledDateTime <= dto.ScheduledDateTime &&
                             a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > dto.ScheduledDateTime) ||
                            (a.ScheduledDateTime < dto.ScheduledDateTime.AddMinutes(dto.DurationMinutes) &&
                             a.ScheduledDateTime >= dto.ScheduledDateTime)))
                .ToListAsync();

            if (staffConflicts.Any())
            {
                await _signalRService.ConflictDetectedAsync(
                    dto.StaffId.ToString(),
                    string.Empty,
                    dto.ScheduledDateTime,
                    "staff_busy"
                );
                return BadRequest(new { message = "Конфликт расписания: сотрудник уже занят в это время" });
            }

            // Создаем назначение
            var appointment = new Appointment
            {
                PatientId = dto.PatientId,
                CourseId = dto.CourseId,
                ServiceId = dto.ServiceId,
                StaffId = dto.StaffId,
                ResourceId = dto.PrimaryResourceId, // Для обратной совместимости
                FormType = dto.FormType,
                ScheduledDateTime = dto.ScheduledDateTime,
                DurationMinutes = dto.DurationMinutes,
                Status = AppointmentStatus.Scheduled,
                Notes = dto.Notes,
                LocationAddress = dto.LocationAddress,
                LocationLatitude = dto.LocationLatitude,
                LocationLongitude = dto.LocationLongitude,
                MobileBrigadeId = dto.MobileBrigadeId,
                // Повторяющиеся назначения (RRULE)
                RecurrenceRule = dto.RecurrenceRule,
                RecurrenceEndDate = dto.RecurrenceEndDate,
                RecurrenceCount = dto.RecurrenceCount
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            // Создаем связи с ресурсами
            foreach (var resourceRequest in dto.Resources)
            {
                var appointmentResource = new AppointmentResource
                {
                    AppointmentId = appointment.Id,
                    ResourceId = resourceRequest.ResourceId,
                    Role = resourceRequest.Role,
                    StartTime = resourceRequest.StartTime ?? appointment.ScheduledDateTime,
                    EndTime = resourceRequest.EndTime ?? appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes),
                    Notes = resourceRequest.Notes
                };
                _context.AppointmentResources.Add(appointmentResource);
            }

            await _context.SaveChangesAsync();

            // Инвалидируем кэш списков назначений
            await _cache.InvalidateByTagAsync("appointments:list");
            
            // Публикация события через MediatR для инвалидации Redis кэша
            await _mediator.Publish(new AppointmentCreatedNotification(
                appointment.Id,
                dto.PatientId,
                dto.StaffId,
                dto.ServiceId,
                dto.ScheduledDateTime,
                DateTime.UtcNow
            ));

            // Логируем создание с Correlation ID
            var correlationId = GetCorrelationId();
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown";
            await _auditService.LogScheduleChangeAsync(
                userId,
                appointment.Id,
                "Create",
                new Dictionary<string, object>
                {
                    ["PatientId"] = dto.PatientId,
                    ["StaffId"] = dto.StaffId,
                    ["ServiceId"] = dto.ServiceId,
                    ["ScheduledDateTime"] = dto.ScheduledDateTime,
                    ["DurationMinutes"] = dto.DurationMinutes,
                    ["ResourceIds"] = resourceIds
                },
                HttpContext.Connection.RemoteIpAddress?.ToString()
            );
            
            // Также логируем в AuditLog с Correlation ID
            await _auditService.LogActionAsync(
                userId,
                "CREATE_APPOINTMENT",
                "Appointment",
                appointment.Id.ToString(),
                correlationId: correlationId,
                changes: new Dictionary<string, object>
                {
                    ["PatientId"] = dto.PatientId,
                    ["StaffId"] = dto.StaffId,
                    ["ServiceId"] = dto.ServiceId,
                    ["ScheduledDateTime"] = dto.ScheduledDateTime
                },
                ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString()
            );

            // Real-time уведомления
            // ⭐ ИНТЕГРАЦИЯ С ЕМИАС: Автоматическое создание Encounter при создании Appointment
            try
            {
                // Проверяем настройку: автоматически создавать Encounter для амбулаторных приемов
                var autoCreateEncounter = _configuration.GetValue<bool>("Clinical:AutoCreateEncounterFromAppointment", true);
                
                if (autoCreateEncounter && dto.FormType == Core.Enums.RehabFormType.Outpatient)
                {
                    var encounterUserId = Guid.TryParse(userId, out var encounterUid) ? encounterUid : Guid.Empty;
                    var encounterDto = new CreateEncounterDto
                    {
                        PatientId = appointment.PatientId,
                        StaffId = appointment.StaffId,
                        StartTime = appointment.ScheduledDateTime,
                        Type = EncounterType.Visit,
                        Class = EncounterClass.Ambulatory,
                        AppointmentId = appointment.Id,
                        ChiefComplaint = appointment.Notes
                    };
                    
                    await _encounterService.CreateAsync(encounterDto, encounterUserId);
                    
                    _logger.LogInformation("Auto-created Encounter for Appointment {AppointmentId}", appointment.Id);
                }
            }
            catch (Exception ex)
            {
                // Логируем ошибку, но не прерываем создание Appointment
                _logger.LogWarning(ex, "Failed to auto-create Encounter for Appointment {AppointmentId}", appointment.Id);
            }

            await _signalRService.AppointmentCreatedAsync(appointment.Id.ToString());
            await _signalRService.ScheduleUpdatedAsync(appointment.ScheduledDateTime.Date);
            await _signalRService.ScheduleUpdatedAsync(appointment.StaffId.ToString(), appointment.ScheduledDateTime.Date);

            // Уведомляем об обновлении расписания для всех задействованных ресурсов
            foreach (var resourceId in resourceIds)
            {
                await _signalRService.ScheduleUpdatedAsync(resourceId.ToString(), appointment.ScheduledDateTime.Date);
            }

            // Публикация события через CAP для асинхронной обработки
            var capUserId = Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var capUid) ? capUid : (Guid?)null;
            await _capPublisher.PublishAsync("appointment.created", new AppointmentCreatedEvent
            {
                AppointmentId = appointment.Id,
                PatientId = appointment.PatientId,
                StaffId = appointment.StaffId,
                ServiceId = appointment.ServiceId,
                ScheduledDateTime = appointment.ScheduledDateTime,
                DurationMinutes = appointment.DurationMinutes,
                Notes = appointment.Notes,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = capUserId
            });
            
            _logger.LogInformation("Published appointment.created event for AppointmentId: {AppointmentId}", appointment.Id);

            return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, new
            {
                appointment.Id,
                appointment.PatientId,
                appointment.StaffId,
                appointment.ServiceId,
                appointment.ScheduledDateTime,
                Resources = dto.Resources.Select(r => new { r.ResourceId, r.Role })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании назначения с ресурсами");
            return StatusCode(500, new { message = "Ошибка при создании назначения" });
        }
    }

    [HttpPost]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> Create([FromBody] CreateAppointmentDto dto)
    {
        // Проверяем доступность сотрудника (график работы и отпуска)
        var availability = await _staffAvailabilityService.CheckAvailabilityAsync(
            dto.StaffId,
            dto.ScheduledDateTime,
            dto.DurationMinutes);

        if (!availability.IsAvailable)
        {
            await _signalRService.ConflictDetectedAsync(
                dto.StaffId.ToString(),
                dto.ResourceId?.ToString() ?? string.Empty,
                dto.ScheduledDateTime,
                "staff_unavailable"
            );
            return BadRequest(new { 
                message = availability.Reason ?? "Сотрудник недоступен в это время",
                reason = availability.Reason,
                absenceType = availability.AbsenceType
            });
        }

        // Валидация конфликтов через централизованный сервис
        var validationResult = await _appointmentValidationService.ValidateConcurrencyAsync(
            dto.StaffId,
            dto.RoomId,
            dto.ResourceId,
            dto.ScheduledDateTime,
            dto.DurationMinutes);

        if (!validationResult.IsValid)
        {
            // Real-time уведомление о конфликте
            var conflictType = validationResult.StaffConflicts.Any() ? "staff_busy" :
                              validationResult.RoomConflicts.Any() ? "room_unavailable" :
                              "resource_unavailable";

            await _signalRService.ConflictDetectedAsync(
                dto.StaffId.ToString(),
                dto.ResourceId?.ToString() ?? dto.RoomId?.ToString() ?? string.Empty,
                dto.ScheduledDateTime,
                conflictType
            );

            return BadRequest(new
            {
                message = validationResult.ErrorMessage,
                conflicts = new
                {
                    staffConflicts = validationResult.StaffConflicts,
                    roomConflicts = validationResult.RoomConflicts,
                    resourceConflicts = validationResult.ResourceConflicts
                }
            });
        }

        var appointment = new Appointment
        {
            PatientId = dto.PatientId,
            CourseId = dto.CourseId,
            ServiceId = dto.ServiceId,
            StaffId = dto.StaffId,
            ResourceId = dto.ResourceId,
            RoomId = dto.RoomId, // Кабинет для назначения
            FormType = dto.FormType,
            ScheduledDateTime = dto.ScheduledDateTime,
            DurationMinutes = dto.DurationMinutes,
            Status = AppointmentStatus.Scheduled,
            Notes = dto.Notes,
            LocationAddress = dto.LocationAddress,
            LocationLatitude = dto.LocationLatitude,
            LocationLongitude = dto.LocationLongitude,
            MobileBrigadeId = dto.MobileBrigadeId
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Добавляем сотрудников
        var staffMembersToAdd = new List<AppointmentStaff>();
        
        if (dto.StaffMembers != null && dto.StaffMembers.Any())
        {
            // Проверяем, что все сотрудники существуют
            var staffIds = dto.StaffMembers.Select(s => s.StaffId).ToList();
            var existingStaff = await _context.Staff
                .Where(s => staffIds.Contains(s.Id) && !s.IsDeleted)
                .ToListAsync();
            
            if (existingStaff.Count != staffIds.Count)
            {
                var missingIds = staffIds.Except(existingStaff.Select(s => s.Id)).ToList();
                return BadRequest(new { message = $"One or more staff members not found: {string.Join(", ", missingIds)}" });
            }
            
            staffMembersToAdd = dto.StaffMembers.Select(s => new AppointmentStaff
            {
                AppointmentId = appointment.Id,
                StaffId = s.StaffId,
                Role = s.Role ?? "Primary",
                IsPrimary = s.IsPrimary,
                Notes = s.Notes,
                CreatedAt = DateTime.UtcNow
            }).ToList();
        }
        else
        {
            // Для обратной совместимости создаем запись для основного сотрудника
            staffMembersToAdd.Add(new AppointmentStaff
            {
                AppointmentId = appointment.Id,
                StaffId = dto.StaffId,
                Role = "Primary",
                IsPrimary = true,
                CreatedAt = DateTime.UtcNow
            });
        }

        _context.AppointmentStaff.AddRange(staffMembersToAdd);

        // Создаем связи с оборудованием через AppointmentResources
        if (dto.EquipmentIds != null && dto.EquipmentIds.Any())
        {
            foreach (var equipmentId in dto.EquipmentIds)
            {
                // Получаем Resource для оборудования
                var equipment = await _context.Equipment
                    .AsNoTracking()
                    .Where(e => e.Id == equipmentId && !e.IsDeleted)
                    .FirstOrDefaultAsync();

                if (equipment?.ResourceId != null)
                {
                    var appointmentResource = new AppointmentResource
                    {
                        AppointmentId = appointment.Id,
                        ResourceId = equipment.ResourceId.Value,
                        Role = "Equipment",
                        StartTime = appointment.ScheduledDateTime,
                        EndTime = appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes),
                        Notes = $"Оборудование: {equipment.Name}"
                    };
                    _context.AppointmentResources.Add(appointmentResource);
                }
            }
            await _context.SaveChangesAsync();
        }

        // Инвалидируем кэш списков назначений
        await _cache.InvalidateByTagAsync("appointments:list");
        
        // Публикация события через MediatR для инвалидации Redis кэша
        await _mediator.Publish(new AppointmentCreatedNotification(
            appointment.Id,
            dto.PatientId,
            dto.StaffId,
            dto.ServiceId,
            dto.ScheduledDateTime,
            DateTime.UtcNow
        ));

        // Логируем создание с Correlation ID
        var correlationId = GetCorrelationId();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown";
        await _auditService.LogScheduleChangeAsync(
            userId,
            appointment.Id,
            "Create",
            new Dictionary<string, object>
            {
                ["PatientId"] = dto.PatientId,
                ["StaffId"] = dto.StaffId,
                ["ServiceId"] = dto.ServiceId,
                ["ScheduledDateTime"] = dto.ScheduledDateTime,
                ["DurationMinutes"] = dto.DurationMinutes,
            },
            HttpContext.Connection.RemoteIpAddress?.ToString()
        );
        
        // Также логируем в AuditLog с Correlation ID
        await _auditService.LogActionAsync(
            userId,
            "CREATE_APPOINTMENT",
            "Appointment",
            appointment.Id.ToString(),
            correlationId: correlationId,
            changes: new Dictionary<string, object>
            {
                ["PatientId"] = dto.PatientId,
                ["StaffId"] = dto.StaffId,
                ["ServiceId"] = dto.ServiceId,
                ["ScheduledDateTime"] = dto.ScheduledDateTime
            },
            ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString()
        );

        // Real-time уведомление о создании назначения
        await _signalRService.AppointmentCreatedAsync(appointment.Id.ToString());
        await _signalRService.ScheduleUpdatedAsync(appointment.ScheduledDateTime.Date);
        
        // ⭐ ИНТЕГРАЦИЯ С ЕМИАС: Автоматическое создание Encounter при создании Appointment
        try
        {
            // Проверяем настройку: автоматически создавать Encounter для амбулаторных приемов
            var autoCreateEncounter = _configuration.GetValue<bool>("Clinical:AutoCreateEncounterFromAppointment", true);
            
            if (autoCreateEncounter && dto.FormType == Core.Enums.RehabFormType.Outpatient)
            {
                var encounterUserId = Guid.TryParse(userId, out var encounterUid) ? encounterUid : Guid.Empty;
                var encounterDto = new CreateEncounterDto
                {
                    PatientId = appointment.PatientId,
                    StaffId = appointment.StaffId,
                    StartTime = appointment.ScheduledDateTime,
                    Type = EncounterType.Visit,
                    Class = EncounterClass.Ambulatory,
                    AppointmentId = appointment.Id,
                    ChiefComplaint = appointment.Notes
                };
                
                await _encounterService.CreateAsync(encounterDto, encounterUserId);
                
                _logger.LogInformation("Auto-created Encounter for Appointment {AppointmentId}", appointment.Id);
            }
        }
        catch (Exception ex)
        {
            // Логируем ошибку, но не прерываем создание Appointment
            _logger.LogWarning(ex, "Failed to auto-create Encounter for Appointment {AppointmentId}", appointment.Id);
        }

        // Публикация события через CAP для асинхронной обработки
        var capUserId = Guid.TryParse(userId, out var capUid) ? capUid : (Guid?)null;
        await _capPublisher.PublishAsync("appointment.created", new AppointmentCreatedEvent
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            StaffId = appointment.StaffId,
            ServiceId = appointment.ServiceId,
            ScheduledDateTime = appointment.ScheduledDateTime,
            DurationMinutes = appointment.DurationMinutes,
            Notes = appointment.Notes,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = capUserId
        });
        
        _logger.LogInformation("Published appointment.created event for AppointmentId: {AppointmentId}", appointment.Id);
        
        if (appointment.StaffId != Guid.Empty)
            await _signalRService.ScheduleUpdatedAsync(appointment.StaffId.ToString(), appointment.ScheduledDateTime.Date);

        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, appointment);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAppointmentDto dto)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null || appointment.IsDeleted)
            return NotFound();

        // Optimistic Concurrency: проверка версии строки
        if (dto.RowVersion != null && !appointment.RowVersion.SequenceEqual(dto.RowVersion))
        {
            // Данные были изменены другим пользователем
            return StatusCode(409, new { 
                message = "Данные были изменены другим пользователем. Пожалуйста, обновите страницу и попробуйте снова.",
                currentRowVersion = appointment.RowVersion
            });
        }

        // Проверка конфликтов при изменении времени
        if (dto.ScheduledDateTime.HasValue || dto.DurationMinutes.HasValue || dto.StaffId.HasValue)
        {
            var scheduledTime = dto.ScheduledDateTime ?? appointment.ScheduledDateTime;
            var duration = dto.DurationMinutes ?? appointment.DurationMinutes;
            var staffId = dto.StaffId ?? appointment.StaffId;

            var conflicts = await _context.Appointments
                .AsNoTracking()
                .Where(a => !a.IsDeleted &&
                           a.Id != id &&
                           a.Status != AppointmentStatus.Cancelled &&
                           a.StaffId == staffId &&
                           ((a.ScheduledDateTime <= scheduledTime &&
                             a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > scheduledTime) ||
                            (a.ScheduledDateTime < scheduledTime.AddMinutes(duration) &&
                             a.ScheduledDateTime >= scheduledTime)))
                .ToListAsync();

            if (conflicts.Any())
            {
                return BadRequest(new { message = "Конфликт расписания" });
            }
        }

        if (dto.ScheduledDateTime.HasValue) appointment.ScheduledDateTime = dto.ScheduledDateTime.Value;
        if (dto.DurationMinutes.HasValue) appointment.DurationMinutes = dto.DurationMinutes.Value;
        if (dto.StaffId.HasValue) appointment.StaffId = dto.StaffId.Value;
        if (dto.ServiceId.HasValue) appointment.ServiceId = dto.ServiceId.Value;
        if (dto.ResourceId.HasValue) appointment.ResourceId = dto.ResourceId.Value;
        if (dto.Status.HasValue) appointment.Status = dto.Status.Value;
        appointment.Notes = dto.Notes ?? appointment.Notes;
        appointment.UpdatedAt = DateTime.UtcNow;

        // Обновляем сотрудников, если указаны
        if (dto.StaffMembers != null)
        {
            // Удаляем старые записи
            var existingStaffMembers = await _context.AppointmentStaff
                .Where(as_ => as_.AppointmentId == appointment.Id && !as_.IsDeleted)
                .ToListAsync();
            _context.AppointmentStaff.RemoveRange(existingStaffMembers);

            // Добавляем новые записи
            if (dto.StaffMembers.Any())
            {
                var staffIds = dto.StaffMembers.Select(s => s.StaffId).ToList();
                var existingStaff = await _context.Staff
                    .Where(s => staffIds.Contains(s.Id) && !s.IsDeleted)
                    .ToListAsync();
                
                if (existingStaff.Count != staffIds.Count)
                {
                    var missingIds = staffIds.Except(existingStaff.Select(s => s.Id)).ToList();
                    return BadRequest(new { message = $"One or more staff members not found: {string.Join(", ", missingIds)}" });
                }

                var newStaffMembers = dto.StaffMembers.Select(s => new AppointmentStaff
                {
                    AppointmentId = appointment.Id,
                    StaffId = s.StaffId,
                    Role = s.Role ?? "Primary",
                    IsPrimary = s.IsPrimary,
                    Notes = s.Notes,
                    CreatedAt = DateTime.UtcNow
                }).ToList();

                _context.AppointmentStaff.AddRange(newStaffMembers);
            }
            else if (dto.StaffId.HasValue)
            {
                // Если StaffMembers пустой, но StaffId указан - создаем запись для основного сотрудника
                var primaryStaff = new AppointmentStaff
                {
                    AppointmentId = appointment.Id,
                    StaffId = dto.StaffId.Value,
                    Role = "Primary",
                    IsPrimary = true,
                    CreatedAt = DateTime.UtcNow
                };
                _context.AppointmentStaff.Add(primaryStaff);
            }
        }

        // Логируем изменения с Correlation ID
        var correlationId = GetCorrelationId();
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown";
        var changes = new Dictionary<string, object>();
        if (dto.ScheduledDateTime.HasValue) changes["ScheduledDateTime"] = dto.ScheduledDateTime.Value;
        if (dto.DurationMinutes.HasValue) changes["DurationMinutes"] = dto.DurationMinutes.Value;
        if (dto.StaffId.HasValue) changes["StaffId"] = dto.StaffId.Value;
        if (dto.ServiceId.HasValue) changes["ServiceId"] = dto.ServiceId.Value;
        if (dto.ResourceId.HasValue) changes["ResourceId"] = dto.ResourceId.Value;
        if (dto.Status.HasValue) changes["Status"] = dto.Status.Value;
        if (dto.Notes != null) changes["Notes"] = dto.Notes;

        await _auditService.LogScheduleChangeAsync(
            userId,
            appointment.Id,
            "Update",
            changes,
            HttpContext.Connection.RemoteIpAddress?.ToString()
        );
        
        // Также логируем в AuditLog с Correlation ID
        await _auditService.LogActionAsync(
            userId,
            "UPDATE_APPOINTMENT",
            "Appointment",
            appointment.Id.ToString(),
            correlationId: correlationId,
            changes: changes,
            ipAddress: HttpContext.Connection.RemoteIpAddress?.ToString()
        );

        try
        {
            await _context.SaveChangesAsync();

            // Инвалидируем кэш списков назначений
            await _cache.InvalidateByTagAsync("appointments:list");
            
            // Публикация события через MediatR для инвалидации Redis кэша
            await _mediator.Publish(new AppointmentUpdatedNotification(appointment.Id, DateTime.UtcNow));
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            // Конфликт версий при сохранении
            await _context.Entry(appointment).ReloadAsync();
            return StatusCode(409, new { 
                message = "Данные были изменены другим пользователем. Пожалуйста, обновите страницу и попробуйте снова.",
                currentRowVersion = appointment.RowVersion
            });
        }

        // ⭐ V3.0: ИНТЕГРАЦИЯ С ЕМИАС: Синхронизация обновления Appointment в Encounter
        // Теперь бросает BusinessRuleException при блокировке
        try
        {
            var syncSuccess = await _encounterSyncService.SyncUpdateAsync(
                appointment.Id,
                dto.ScheduledDateTime,
                dto.StaffId,
                cancellationToken: default);
        }
        catch (BusinessRuleException ex)
        {
            _logger.LogWarning(
                "Бизнес-правило нарушено при обновлении Appointment {AppointmentId}: {RuleName}. {Message}",
                appointment.Id, ex.RuleName, ex.Message);

            return BadRequest(new
            {
                error = ex.Message,
                rule = ex.RuleName,
                context = ex.Context,
                type = "BusinessRuleViolation"
            });
        }
        catch (Exception ex)
        {
            // Логируем другие ошибки, но не прерываем обновление Appointment
            _logger.LogError(ex,
                "Error syncing Encounter update for Appointment {AppointmentId}",
                appointment.Id);
        }

        // Real-time уведомление об обновлении назначения (Delta Sync)
        await _signalRService.AppointmentUpdatedAsync(appointment.Id.ToString(), changes);
        await _signalRService.ScheduleUpdatedAsync(appointment.ScheduledDateTime.Date);
        if (appointment.StaffId != Guid.Empty)
            await _signalRService.ScheduleUpdatedAsync(appointment.StaffId.ToString(), appointment.ScheduledDateTime.Date);

        // Публикация события через CAP для асинхронной обработки
        var userIdGuid = Guid.TryParse(userId, out var uid) ? uid : (Guid?)null;
        await _capPublisher.PublishAsync("appointment.updated", new AppointmentUpdatedEvent
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            StaffId = appointment.StaffId,
            ScheduledDateTime = dto.ScheduledDateTime,
            Status = dto.Status,
            UpdatedAt = DateTime.UtcNow,
            UpdatedBy = userIdGuid
        });
        
        _logger.LogInformation("Published appointment.updated event for AppointmentId: {AppointmentId}", appointment.Id);

        return Ok(appointment);
    }

    [HttpPost("{id}/cancel")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelAppointmentDto dto)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null || appointment.IsDeleted)
            return NotFound();

        // ⭐ V3.0: ИНТЕГРАЦИЯ С ЕМИАС: Проверка возможности отмены Encounter
        // Теперь бросает BusinessRuleException при блокировке
        try
        {
            var cancellationResult = await _encounterSyncService.SyncCancellationAsync(
                appointment.Id,
                dto.Reason,
                cancellationToken: default);
        }
        catch (BusinessRuleException ex)
        {
            _logger.LogWarning(
                "Бизнес-правило нарушено при отмене Appointment {AppointmentId}: {RuleName}. {Message}",
                appointment.Id, ex.RuleName, ex.Message);

            return BadRequest(new
            {
                error = ex.Message,
                rule = ex.RuleName,
                context = ex.Context,
                type = "BusinessRuleViolation"
            });
        }

        appointment.Status = AppointmentStatus.Cancelled;
        appointment.CancellationReason = dto.Reason;
        appointment.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Инвалидируем кэш списков назначений
        await _cache.InvalidateByTagAsync("appointments:list");

        // Real-time уведомление об отмене назначения
        await _signalRService.AppointmentCancelledAsync(appointment.Id.ToString(), dto.Reason ?? "Не указана");
        await _signalRService.ScheduleUpdatedAsync(appointment.ScheduledDateTime.Date);
        if (appointment.StaffId != Guid.Empty)
            await _signalRService.ScheduleUpdatedAsync(appointment.StaffId.ToString(), appointment.ScheduledDateTime.Date);

        // Публикация события через CAP для асинхронной обработки
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown";
        var userIdGuid = Guid.TryParse(userId, out var uid) ? uid : (Guid?)null;
        await _capPublisher.PublishAsync("appointment.cancelled", new AppointmentCancelledEvent
        {
            AppointmentId = appointment.Id,
            PatientId = appointment.PatientId,
            StaffId = appointment.StaffId,
            ScheduledDateTime = appointment.ScheduledDateTime,
            CancellationReason = dto.Reason,
            CancelledAt = DateTime.UtcNow,
            CancelledBy = userIdGuid
        });
        
        _logger.LogInformation("Published appointment.cancelled event for AppointmentId: {AppointmentId}", appointment.Id);

        return Ok(appointment);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null || appointment.IsDeleted)
            return NotFound();

        var patientId = appointment.PatientId;
        var staffId = appointment.StaffId;
        
        appointment.IsDeleted = true;
        appointment.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Инвалидируем кэш списков назначений
        await _cache.InvalidateByTagAsync("appointments:list");
        
        // Публикация события через MediatR для инвалидации Redis кэша
        await _mediator.Publish(new AppointmentDeletedNotification(
            appointment.Id,
            patientId,
            staffId,
            DateTime.UtcNow
        ));

        return NoContent();
    }

    [HttpGet("conflicts")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> CheckConflicts(
        [FromQuery] Guid staffId,
        [FromQuery] DateTime scheduledDateTime,
        [FromQuery] int durationMinutes,
        [FromQuery] Guid? resourceId,
        [FromQuery] Guid? excludeAppointmentId)
    {
        try
        {
            // Проверяем доступность сотрудника (график работы и отпуска)
            var availability = await _staffAvailabilityService.CheckAvailabilityAsync(
                staffId,
                scheduledDateTime,
                durationMinutes);

            var staffConflicts = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Patient)
                .Where(a => !a.IsDeleted &&
                           a.Status != AppointmentStatus.Cancelled &&
                           a.StaffId == staffId &&
                           (excludeAppointmentId == null || a.Id != excludeAppointmentId) &&
                           ((a.ScheduledDateTime <= scheduledDateTime &&
                             a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > scheduledDateTime) ||
                            (a.ScheduledDateTime < scheduledDateTime.AddMinutes(durationMinutes) &&
                             a.ScheduledDateTime >= scheduledDateTime)))
                .Select(a => new
                {
                    a.Id,
                    a.ScheduledDateTime,
                    PatientName = a.Patient != null ? $"{a.Patient.LastName} {a.Patient.FirstName}" : "Неизвестный пациент",
                    a.DurationMinutes
                })
                .ToListAsync();

            object resourceConflictsList;
            if (resourceId.HasValue)
            {
                resourceConflictsList = await _context.Appointments
                    .AsNoTracking()
                    .Include(a => a.Patient)
                    .Where(a => !a.IsDeleted &&
                               a.Status != AppointmentStatus.Cancelled &&
                               a.ResourceId == resourceId &&
                               (excludeAppointmentId == null || a.Id != excludeAppointmentId) &&
                               ((a.ScheduledDateTime <= scheduledDateTime &&
                                 a.ScheduledDateTime.AddMinutes(a.DurationMinutes) > scheduledDateTime) ||
                                (a.ScheduledDateTime < scheduledDateTime.AddMinutes(durationMinutes) &&
                                 a.ScheduledDateTime >= scheduledDateTime)))
                    .Select(a => new
                    {
                        a.Id,
                        a.ScheduledDateTime,
                        PatientName = a.Patient != null ? $"{a.Patient.LastName} {a.Patient.FirstName}" : "Неизвестный пациент",
                        a.DurationMinutes
                    })
                    .ToListAsync();
            }
            else
            {
                resourceConflictsList = new List<object>();
            }

            var conflicts = new
            {
                StaffConflicts = staffConflicts,
                ResourceConflicts = resourceConflictsList,
                StaffAvailability = new
                {
                    IsAvailable = availability.IsAvailable,
                    Reason = availability.Reason,
                    AbsenceType = availability.AbsenceType
                }
            };

            return Ok(conflicts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке конфликтов для StaffId: {StaffId}, DateTime: {DateTime}", staffId, scheduledDateTime);
            return StatusCode(500, new { message = "Ошибка при проверке конфликтов", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить предложения свободных слотов времени
    /// </summary>
    [HttpGet("suggest-slots")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> SuggestSlots(
        [FromQuery] Guid? staffId,
        [FromQuery] Guid? serviceId,
        [FromQuery] DateTime? preferredDate,
        [FromQuery] int durationMinutes = 30,
        [FromQuery] int daysAhead = 7,
        [FromQuery] int maxSuggestions = 10)
    {
        var startDate = preferredDate?.Date ?? DateTime.UtcNow.Date;
        var endDate = startDate.AddDays(daysAhead);

        // Получаем все назначения в диапазоне
        var appointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => !a.IsDeleted &&
                       a.Status != AppointmentStatus.Cancelled &&
                       a.ScheduledDateTime >= startDate &&
                       a.ScheduledDateTime < endDate &&
                       (staffId == null || a.StaffId == staffId.Value))
            .Select(a => new
            {
                a.StaffId,
                a.ScheduledDateTime,
                a.DurationMinutes,
                EndTime = a.ScheduledDateTime.AddMinutes(a.DurationMinutes)
            })
            .OrderBy(a => a.ScheduledDateTime)
            .ToListAsync();

        // Получаем список специалистов
        var staffList = staffId.HasValue
            ? await _context.Staff
                .AsNoTracking()
                .Where(s => !s.IsDeleted && s.IsActive && s.Id == staffId.Value)
                .Select(s => new { s.Id, s.Position })
                .ToListAsync()
            : await _context.Staff
                .AsNoTracking()
                .Where(s => !s.IsDeleted && s.IsActive)
                .Select(s => new { s.Id, s.Position })
                .ToListAsync();

        var suggestions = new List<object>();
        var workStartHour = 9;
        var workEndHour = 18;

        foreach (var staff in staffList)
        {
            var staffAppointments = appointments
                .Where(a => a.StaffId == staff.Id)
                .ToList();

            // Генерируем слоты для каждого дня
            for (var date = startDate; date < endDate; date = date.AddDays(1))
            {
                var dayStart = date.AddHours(workStartHour);
                var dayEnd = date.AddHours(workEndHour);

                // Получаем занятые слоты для этого дня
                var dayAppointments = staffAppointments
                    .Where(a => a.ScheduledDateTime.Date == date.Date)
                    .OrderBy(a => a.ScheduledDateTime)
                    .ToList();

                // Находим свободные слоты
                var currentTime = dayStart;
                foreach (var apt in dayAppointments)
                {
                    if (currentTime.AddMinutes(durationMinutes) <= apt.ScheduledDateTime)
                    {
                        // Есть свободный слот
                        var slotEnd = apt.ScheduledDateTime;
                        while (currentTime.AddMinutes(durationMinutes) <= slotEnd && suggestions.Count < maxSuggestions)
                        {
                            var priority = CalculatePriority(currentTime, preferredDate, date);
                            suggestions.Add(new
                            {
                                dateTime = currentTime,
                                staffId = staff.Id,
                                priority = priority,
                                reason = GetReason(priority, preferredDate, date)
                            });
                            currentTime = currentTime.AddMinutes(30); // Следующий слот через 30 минут
                        }
                    }
                    currentTime = apt.EndTime;
                }

                // Проверяем слоты после последнего назначения
                while (currentTime.AddMinutes(durationMinutes) <= dayEnd && suggestions.Count < maxSuggestions)
                {
                    var priority = CalculatePriority(currentTime, preferredDate, date);
                    suggestions.Add(new
                    {
                        dateTime = currentTime,
                        staffId = staff.Id,
                        priority = priority,
                        reason = GetReason(priority, preferredDate, date)
                    });
                    currentTime = currentTime.AddMinutes(30);
                }
            }
        }

        // Сортируем по приоритету и возвращаем топ предложений
        var sortedSuggestions = suggestions
            .OrderBy(s => ((dynamic)s).priority)
            .ThenBy(s => ((dynamic)s).dateTime)
            .Take(maxSuggestions)
            .ToList();

        return Ok(sortedSuggestions);
    }

    /// <summary>
    /// Получить историю изменений назначения
    /// </summary>
    [HttpGet("{id}/history")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> GetHistory(Guid id)
    {
        var history = await _context.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityType == "Schedule" && a.EntityId == id.ToString())
            .OrderByDescending(a => a.Timestamp)
            .Select(a => new
            {
                a.Id,
                a.UserId,
                a.UserName,
                a.Action,
                a.Timestamp,
                a.ChangesJson,
            })
            .ToListAsync();

        return Ok(history);
    }

    private string CalculatePriority(DateTime slotTime, DateTime? preferredDate, DateTime slotDate)
    {
        if (preferredDate.HasValue && slotDate.Date == preferredDate.Value.Date)
        {
            var timeDiff = Math.Abs((slotTime - preferredDate.Value).TotalHours);
            if (timeDiff < 1) return "high";
            if (timeDiff < 3) return "medium";
        }
        if (slotDate.Date == DateTime.UtcNow.Date) return "medium";
        return "low";
    }

    private string GetReason(string priority, DateTime? preferredDate, DateTime slotDate)
    {
        if (priority == "high") return "Идеальное время";
        if (preferredDate.HasValue && slotDate.Date == preferredDate.Value.Date) return "Предпочтительная дата";
        if (slotDate.Date == DateTime.UtcNow.Date) return "Сегодня";
        return "Свободное время";
    }
}

// DTO классы для контроллера
public class CreateAppointmentDto
{
    public Guid PatientId { get; set; }
    public Guid? CourseId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid StaffId { get; set; } // Для обратной совместимости - основной сотрудник
    public List<AppointmentStaffRequestDto>? StaffMembers { get; set; } // Множественные сотрудники
    public Guid? ResourceId { get; set; }
    public Guid? RoomId { get; set; } // Кабинет для назначения
    public List<Guid>? EquipmentIds { get; set; } // Список ID оборудования
    public RehabFormType FormType { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public string? Notes { get; set; }
    public string? LocationAddress { get; set; }
    public double? LocationLatitude { get; set; }
    public double? LocationLongitude { get; set; }
    public Guid? MobileBrigadeId { get; set; }
}

public class AppointmentStaffRequestDto
{
    public Guid StaffId { get; set; }
    public string Role { get; set; } = "Primary"; // Primary, Secondary, Assistant, Observer
    public bool IsPrimary { get; set; } = false;
    public string? Notes { get; set; }
}

public class UpdateAppointmentDto
{
    public DateTime? ScheduledDateTime { get; set; }
    public int? DurationMinutes { get; set; }
    public Guid? StaffId { get; set; } // Для обратной совместимости - основной сотрудник
    public List<AppointmentStaffRequestDto>? StaffMembers { get; set; } // Обновленные сотрудники
    public Guid? ServiceId { get; set; }
    public Guid? ResourceId { get; set; }
    public AppointmentStatus? Status { get; set; }
    public string? Notes { get; set; }
    public byte[]? RowVersion { get; set; } // Для Optimistic Concurrency
}

public class CancelAppointmentDto
{
    public string? Reason { get; set; }
}
