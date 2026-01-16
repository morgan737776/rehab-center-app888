using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MediatR;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Microsoft.Extensions.Logging;
using RehabCenter.API.Helpers;
using RehabCenter.Application.Queries;
using DotNetCore.CAP;
using RehabCenter.Application.Events;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Application.DTOs.Rehabilitation;
using RehabCenter.Application.Helpers;
using RehabCenter.Core.Events.Rehabilitation;
using Marten;
using Microsoft.EntityFrameworkCore;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RehabilitationCoursesController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabilitationCoursesController>? _logger;
    private readonly IMediator _mediator;
    private readonly ICapPublisher _capPublisher;
    private readonly IRehabilitationService _rehabilitationService;
    private readonly IDocumentStore _documentStore;

    public RehabilitationCoursesController(
        RehabCenterDbContext context, 
        IMediator mediator,
        ICapPublisher capPublisher,
        IRehabilitationService rehabilitationService,
        IDocumentStore documentStore,
        ILogger<RehabilitationCoursesController>? logger = null)
    {
        _context = context;
        _mediator = mediator;
        _capPublisher = capPublisher;
        _rehabilitationService = rehabilitationService;
        _documentStore = documentStore;
        _logger = logger;
    }

    /// <summary>
    /// Получить все курсы реабилитации
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] CourseStatus? status, 
        [FromQuery] RehabFormType? formType,
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? programId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.RehabilitationCourses
            .AsNoTracking() // Оптимизация: read-only запрос
            .Where(c => !c.IsDeleted)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        if (formType.HasValue)
            query = query.Where(c => c.FormType == formType.Value);

        if (patientId.HasValue)
            query = query.Where(c => c.PatientId == patientId.Value);

        if (programId.HasValue)
            query = query.Where(c => c.RehabProgramId == programId.Value);

        var totalCount = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(query);

        var coursesQuery = query
            .OrderByDescending(c => c.StartDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                PatientId = c.PatientId,
                PatientName = $"{c.Patient.FirstName} {c.Patient.LastName}",
                c.FormType,
                c.Status,
                c.StartDate,
                c.PlannedEndDate,
                c.EndDate,
                ProgramName = c.RehabProgram != null ? c.RehabProgram.Name : null
            });

        var courses = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(coursesQuery);

        return Ok(new
        {
            data = courses,
            totalCount,
            page,
            pageSize,
            totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    /// <summary>
    /// Получить курсы реабилитации пациента (устаревший маршрут, используйте /api/patients/{patientId}/rehabilitation-courses)
    /// </summary>
    [HttpGet("patient/{patientId}")]
    [Obsolete("Используйте GET /api/patients/{patientId}/rehabilitation-courses")]
    public async Task<IActionResult> GetByPatient(Guid patientId)
    {
        var coursesQuery = _context.RehabilitationCourses
            .AsNoTracking() // Оптимизация: read-only запрос
            .Where(c => c.PatientId == patientId && !c.IsDeleted)
            .OrderByDescending(c => c.StartDate)
            .Select(c => new
            {
                c.Id,
                c.FormType,
                c.Status,
                c.StartDate,
                c.PlannedEndDate,
                c.EndDate,
                c.Diagnosis,
                c.TreatmentPlan,
                c.Goals,
                c.OutcomeNotes,
                c.Recommendations,
                ProgramName = c.RehabProgram != null ? c.RehabProgram.Name : null,
                ProgressMetricsCount = c.ProgressMetrics.Count(m => !m.IsDeleted)
            });

        var courses = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(coursesQuery);

        return Ok(courses);
    }

    /// <summary>
    /// Получить полную историю событий курса реабилитации (Event Sourcing аудит)
    /// </summary>
    [HttpGet("{id}/history")]
    [ProducesResponseType(typeof(CourseHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCourseHistory(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            // Проверяем существование курса
            var course = await _context.RehabilitationCourses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, cancellationToken);

            if (course == null)
                return NotFound(new { error = $"Курс реабилитации {id} не найден" });

            // Загружаем поток событий из Marten
            using var session = _documentStore.QuerySession();
            var events = await session.Events.FetchStreamAsync(id, token: cancellationToken);

            var historyItems = new List<EventHistoryItemDto>();
            
            foreach (var evt in events)
            {
                var item = new EventHistoryItemDto
                {
                    EventId = evt.Id,
                    EventType = evt.EventTypeName,
                    Timestamp = evt.Timestamp,
                    Data = evt.Data,
                    Metadata = evt.Metadata?.ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                };

                // Извлекаем метаданные для аудита (кто, что, когда, почему) и маппим в улучшенный формат
                if (evt.Data is RehabCenter.Core.Events.Rehabilitation.CourseStarted started)
                {
                    item.ChangedByStaffId = started.ChangedByStaffId;
                    item.ReasonForChange = started.ReasonForChange;
                    item.Icon = RehabilitationEventMapper.GetIconForEventType(nameof(CourseStarted));
                    item.Description = RehabilitationEventMapper.GetDescriptionForEvent(started);
                }
                else if (evt.Data is RehabCenter.Core.Events.Rehabilitation.GoalAdded goalAdded)
                {
                    item.ChangedByStaffId = goalAdded.ChangedByStaffId;
                    item.ReasonForChange = goalAdded.ReasonForChange;
                    item.Icon = RehabilitationEventMapper.GetIconForEventType(nameof(GoalAdded));
                    item.Description = RehabilitationEventMapper.GetDescriptionForEvent(goalAdded);
                }
                else if (evt.Data is RehabCenter.Core.Events.Rehabilitation.WorkloadChanged workloadChanged)
                {
                    item.ChangedByStaffId = workloadChanged.ChangedByStaffId;
                    item.ReasonForChange = workloadChanged.Reason;
                    item.Icon = RehabilitationEventMapper.GetIconForEventType(nameof(WorkloadChanged));
                    item.Description = RehabilitationEventMapper.GetDescriptionForEvent(workloadChanged);
                }
                else if (evt.Data is RehabCenter.Core.Events.Rehabilitation.ProgressRecorded progressRecorded)
                {
                    item.ChangedByStaffId = progressRecorded.RecordedByStaffId;
                    item.ReasonForChange = progressRecorded.ReasonForChange;
                    item.Icon = RehabilitationEventMapper.GetIconForEventType(nameof(ProgressRecorded));
                    item.Description = RehabilitationEventMapper.GetDescriptionForEvent(progressRecorded);
                }
                else if (evt.Data is RehabCenter.Core.Events.Rehabilitation.CourseCompleted completed)
                {
                    item.ChangedByStaffId = completed.ChangedByStaffId;
                    item.ReasonForChange = completed.ReasonForChange;
                    item.Icon = RehabilitationEventMapper.GetIconForEventType(nameof(CourseCompleted));
                    item.Description = RehabilitationEventMapper.GetDescriptionForEvent(completed);
                }
                else
                {
                    // Для неизвестных типов событий
                    item.Icon = RehabilitationEventMapper.GetIconForEventType(evt.EventTypeName);
                    item.Description = "Событие реабилитации";
                }

                // Получаем имя сотрудника, если есть ID
                if (item.ChangedByStaffId.HasValue)
                {
                    var staff = await _context.Staff
                        .AsNoTracking()
                        .FirstOrDefaultAsync(s => s.Id == item.ChangedByStaffId.Value && !s.IsDeleted, cancellationToken);
                    
                    if (staff != null)
                    {
                        item.ChangedBy = $"{staff.LastName} {staff.FirstName} {staff.MiddleName ?? ""}".Trim();
                        item.DoctorName = item.ChangedBy;
                    }
                }

                historyItems.Add(item);
            }

            var history = new CourseHistoryDto
            {
                CourseId = id,
                PatientId = course.PatientId,
                Events = historyItems.OrderBy(e => e.Timestamp).ToList()
            };

            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении истории курса {CourseId}", id);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера", message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        // Используем CQRS Query для получения курса
        var query = new GetCourseByIdQuery(id);
        var course = await _mediator.Send(query);

        if (course == null)
            return NotFound();

        // Если нужны дополнительные данные (ProgressMetrics, MobileVisits), загружаем их отдельно
        var courseWithDetails = await _context.RehabilitationCourses
            .AsNoTracking()
            .Where(c => c.Id == id && !c.IsDeleted)
            .Select(c => new
            {
                MobileVisitsCount = c.FormType == RehabFormType.Mobile ? c.MobileVisits.Count(v => !v.IsDeleted) : 0,
                ProgressMetrics = c.ProgressMetrics.Where(m => !m.IsDeleted).Select(m => new
                {
                    m.Id,
                    m.MeasurementDate,
                    m.MetricType,
                    m.VASScore,
                    m.SixMinuteWalkDistance,
                    m.BarthelIndex,
                    m.FIMScore,
                    m.IsBaseline,
                    m.IsEndline
                }).ToList()
            })
            .FirstOrDefaultAsync();

        return Ok(course);
    }

    [HttpPost]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Create([FromBody] CreateCourseDto? dto)
    {
        // Если DTO не был десериализован, логируем ошибки ModelState
        if (dto == null)
        {
            // Пытаемся получить тело запроса для диагностики (если доступно)
            string? bodyContent = null;
            try
            {
                if (Request.Body.CanSeek && Request.Body.Position > 0)
                {
                    Request.Body.Position = 0;
                }
                // EnableBuffering если еще не включен
                Request.EnableBuffering();
                Request.Body.Position = 0;
                
                using var reader = new StreamReader(Request.Body, leaveOpen: true);
                bodyContent = await reader.ReadToEndAsync();
                Request.Body.Position = 0;
                
                _logger?.LogWarning("DTO равно null. Тело запроса: {BodyContent}, ContentType: {ContentType}", 
                    bodyContent?.Substring(0, Math.Min(500, bodyContent.Length)), Request.ContentType);
                
                // Попробуем десериализовать вручную с правильными настройками
                if (!string.IsNullOrEmpty(bodyContent))
                {
                    var options = new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                    };
                    options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
                    
                    dto = System.Text.Json.JsonSerializer.Deserialize<CreateCourseDto>(bodyContent, options);
                    if (dto != null)
                    {
                        _logger?.LogInformation("Успешно десериализовано вручную. PatientId={PatientId}, FormType={FormType}", 
                            dto.PatientId, dto.FormType);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Ошибка при попытке прочитать/десериализовать тело запроса");
            }
        }
        
        // Логирование для отладки
        _logger?.LogInformation("Создание курса реабилитации. DTO получен: {IsNull}, Данные: PatientId={PatientId}, FormType={FormType}, StartDate={StartDate}, AssignedMobileBrigadeId={BrigadeId}",
            dto == null, dto?.PatientId, dto?.FormType, dto?.StartDate, dto?.AssignedMobileBrigadeId);

        if (dto == null)
        {
            var modelStateErrors = ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .SelectMany(x => x.Value!.Errors.Select(e => new { Field = x.Key, Message = e.ErrorMessage, Exception = e.Exception?.ToString() }))
                .ToList();
            
            _logger?.LogWarning("DTO равно null. ModelState ошибки: {Errors}, Keys: {Keys}", 
                System.Text.Json.JsonSerializer.Serialize(modelStateErrors),
                string.Join(", ", ModelState.Keys));
            return BadRequest(new { message = "Данные запроса отсутствуют", errors = modelStateErrors, modelStateKeys = ModelState.Keys.ToList() });
        }

        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .SelectMany(x => x.Value!.Errors.Select(e => new { Field = x.Key, Message = e.ErrorMessage, Exception = e.Exception?.ToString() }))
                .ToList();
            
            _logger?.LogWarning("Валидация не прошла. Ошибки: {Errors}", System.Text.Json.JsonSerializer.Serialize(errors));
            return BadRequest(new { message = "Неверные данные запроса", errors });
        }

        if (dto.PatientId == Guid.Empty)
        {
            return BadRequest(new { message = "Не указан ID пациента" });
        }

        // Проверка валидности FormType
        if (!Enum.IsDefined(typeof(RehabFormType), dto.FormType))
        {
            _logger?.LogWarning("Неверный тип формы реабилитации: {FormType}", dto.FormType);
            return BadRequest(new { message = $"Неверный тип формы реабилитации: {dto.FormType}. Допустимые значения: Outpatient, Inpatient, Mobile" });
        }

        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == dto.PatientId && !p.IsDeleted);
        
        if (patient == null)
        {
            _logger?.LogWarning("Пациент не найден. PatientId={PatientId}", dto.PatientId);
            return NotFound(new { message = "Пациент не найден", patientId = dto.PatientId });
        }

        // Если назначена бригада, проверяем что она существует и активна
        if (dto.AssignedMobileBrigadeId.HasValue)
        {
            var brigade = await _context.MobileBrigades
                .FirstOrDefaultAsync(b => b.Id == dto.AssignedMobileBrigadeId.Value && !b.IsDeleted && b.IsActive);
            
            if (brigade == null)
            {
                return BadRequest(new { message = "Указанная мобильная бригада не найдена или неактивна" });
            }

            // Проверяем, что тип формы - Мобильная
            if (dto.FormType != RehabFormType.Mobile)
            {
                return BadRequest(new { message = "Бригада может быть назначена только для мобильных курсов" });
            }
        }

        var course = new RehabilitationCourse
        {
            PatientId = dto.PatientId,
            RehabProgramId = dto.RehabProgramId,
            FormType = dto.FormType,
            StartDate = dto.StartDate,
            PlannedEndDate = dto.PlannedEndDate,
            Status = CourseStatus.Planned,
            Diagnosis = dto.Diagnosis,
            TreatmentPlan = dto.TreatmentPlan,
            Goals = dto.Goals,
            AssignedMobileBrigadeId = dto.AssignedMobileBrigadeId // Для мобильных курсов
        };

        _context.RehabilitationCourses.Add(course);
        await _context.SaveChangesAsync();

        // Если это мобильный курс с назначенной бригадой, автоматически создаем выезды
        if (dto.FormType == RehabFormType.Mobile && dto.AssignedMobileBrigadeId.HasValue)
        {
            var brigade = await _context.MobileBrigades.FindAsync(dto.AssignedMobileBrigadeId.Value);
            if (brigade != null && patient != null)
            {
                // Загружаем полную информацию о курсе для создания выездов
                await _context.Entry(course).Reference(c => c.Patient).LoadAsync();
                
                // Создаем выезды
                await CreateDefaultVisitsForCourseAsync(course, brigade);
                
                // Отправляем уведомление через SignalR
                var signalRService = HttpContext.RequestServices.GetService<Services.ISignalRService>();
                if (signalRService != null)
                {
                    await signalRService.NotificationSentToGroupAsync("notifications-staff", new
                    {
                        type = "info",
                        title = "Новый мобильный курс реабилитации",
                        message = $"Пациент {patient.LastName} {patient.FirstName} назначен на мобильную бригаду {brigade.Name}. Созданы плановые выезды.",
                        courseId = course.Id.ToString(),
                        patientId = patient.Id.ToString(),
                        brigadeId = brigade.Id.ToString()
                    });
                }
            }
        }

        // Публикация события через CAP для асинхронной обработки
        var userId = Guid.TryParse(HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;
        await _capPublisher.PublishAsync("rehabilitation.course.created", new RehabilitationCourseCreatedEvent
        {
            CourseId = course.Id,
            PatientId = course.PatientId,
            FormType = course.FormType,
            Diagnosis = course.Diagnosis,
            StartDate = course.StartDate,
            EndDate = course.EndDate,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        });
        
        _logger?.LogInformation("Published rehabilitation.course.created event for CourseId: {CourseId}", course.Id);

        return CreatedAtAction(nameof(GetById), new { id = course.Id }, course);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCourseDto? dto)
    {
        // Проверка валидации модели
        if (dto == null)
        {
            var modelStateErrors = ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                );
            
            _logger?.LogWarning("UpdateCourseDto равно null. ModelState ошибки: {Errors}, Keys: {Keys}", 
                System.Text.Json.JsonSerializer.Serialize(modelStateErrors),
                string.Join(", ", ModelState.Keys));
            return BadRequest(new { message = "Данные запроса отсутствуют", errors = modelStateErrors, modelStateKeys = ModelState.Keys.ToList() });
        }

        if (!ModelState.IsValid)
        {
            var errors = ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray() ?? Array.Empty<string>()
                );
            return BadRequest(new { message = "Ошибка валидации данных", errors });
        }

        var course = await _context.RehabilitationCourses
            .Include(c => c.Patient)
            .Include(c => c.AssignedMobileBrigade)
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);
        
        if (course == null)
            return NotFound();

        var wasBrigadeAssigned = course.AssignedMobileBrigadeId.HasValue;
        var isBrigadeNowAssigned = dto.AssignedMobileBrigadeId.HasValue;
        var brigadeChanged = wasBrigadeAssigned != isBrigadeNowAssigned || 
                             (isBrigadeNowAssigned && course.AssignedMobileBrigadeId != dto.AssignedMobileBrigadeId);

        course.FormType = dto.FormType;
        course.Status = dto.Status;
        course.StartDate = dto.StartDate;
        course.PlannedEndDate = dto.PlannedEndDate;
        course.EndDate = dto.EndDate;
        course.Diagnosis = dto.Diagnosis;
        course.TreatmentPlan = dto.TreatmentPlan;
        course.Goals = dto.Goals;
        course.OutcomeNotes = dto.OutcomeNotes;
        course.Recommendations = dto.Recommendations;
        course.RehabProgramId = dto.RehabProgramId;
        course.AssignedMobileBrigadeId = dto.AssignedMobileBrigadeId; // Обновление назначенной бригады
        course.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Если бригада была назначена впервые, создаем выезды
        if (brigadeChanged && isBrigadeNowAssigned && course.FormType == RehabFormType.Mobile && course.Patient != null)
        {
            var brigade = await _context.MobileBrigades
                .FirstOrDefaultAsync(b => b.Id == dto.AssignedMobileBrigadeId.Value && !b.IsDeleted && b.IsActive);
            
            if (brigade != null)
            {
                // Проверяем, есть ли уже выезды для этого курса
                var existingVisits = await _context.MobileVisits
                    .Where(v => v.RehabilitationCourseId == course.Id && !v.IsDeleted)
                    .CountAsync();

                // Если выездов нет, создаем их автоматически
                if (existingVisits == 0)
                {
                    await CreateDefaultVisitsForCourseAsync(course, brigade);
                }
            }
        }

        // Публикация события через CAP для асинхронной обработки
        var userId = Guid.TryParse(HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;
        var previousStatus = course.Status; // Сохраняем статус до изменения
        if (dto.Status != null && dto.Status == CourseStatus.Completed && previousStatus != CourseStatus.Completed)
        {
            // Если курс завершен, публикуем событие завершения
            await _capPublisher.PublishAsync("rehabilitation.course.completed", new RehabilitationCourseCompletedEvent
            {
                CourseId = course.Id,
                PatientId = course.PatientId,
                EndDate = course.EndDate ?? DateTime.UtcNow,
                CompletionNotes = course.OutcomeNotes,
                CompletedAt = DateTime.UtcNow,
                CompletedBy = userId
            });
            
            _logger?.LogInformation("Published rehabilitation.course.completed event for CourseId: {CourseId}", course.Id);
        }
        else
        {
            // Иначе публикуем событие обновления
            await _capPublisher.PublishAsync("rehabilitation.course.updated", new RehabilitationCourseUpdatedEvent
            {
                CourseId = course.Id,
                PatientId = course.PatientId,
                Status = dto.Status,
                EndDate = dto.EndDate,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = userId
            });
            
            _logger?.LogInformation("Published rehabilitation.course.updated event for CourseId: {CourseId}", course.Id);
        }

        return Ok(course);
    }

    [HttpPost("{id}/start")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> StartCourse(Guid id)
    {
        var course = await _context.RehabilitationCourses.FindAsync(id);
        if (course == null || course.IsDeleted)
            return NotFound();

        if (course.Status != CourseStatus.Planned)
            return BadRequest(new { message = "Можно начать только запланированный курс" });

        course.Status = CourseStatus.Active;
        course.StartDate = DateTime.UtcNow;
        course.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(course);
    }

    [HttpGet("programs")]
    public async Task<IActionResult> GetPrograms()
    {
        var programs = await _context.RehabPrograms
            .Include(p => p.Services)
            .Where(p => !p.IsDeleted)
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                code = p.Type,
                name = p.Name,
                description = p.Description ?? string.Empty,
                type = p.Type,
                isActive = p.IsActive,
                coursesCount = p.RehabilitationCourses.Count(c => !c.IsDeleted),
                servicesCount = p.Services.Count(s => !s.IsDeleted)
            })
            .ToListAsync();

        return Ok(programs);
    }

    /// <summary>
    /// Создать курс реабилитации из программы с автоматическим созданием назначений
    /// </summary>
    [HttpPost("from-program")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> CreateFromProgram([FromBody] CreateCourseFromProgramDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        try
        {
            var course = await _rehabilitationService.CreateCourseFromProgramAsync(
                dto.PatientId,
                dto.ProgramId,
                dto.StartDate,
                dto.AutoSchedule,
                cancellationToken: default);

            return CreatedAtAction(nameof(GetById), new { id = course.Id }, course);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при создании курса из программы");
            return StatusCode(500, new { message = "Ошибка при создании курса", error = ex.Message });
        }
    }

    /// <summary>
    /// Автоматически создать назначения из программы реабилитации для существующего курса
    /// </summary>
    [HttpPost("{courseId}/create-appointments-from-program")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> CreateAppointmentsFromProgram(
        Guid courseId,
        [FromBody] CreateAppointmentsFromProgramDto? dto)
    {
        var course = await _context.RehabilitationCourses
            .FirstOrDefaultAsync(c => c.Id == courseId && !c.IsDeleted);

        if (course == null)
            return NotFound(new { message = "Курс реабилитации не найден" });

        if (course.RehabProgramId == null)
            return BadRequest(new { message = "Курс не связан с программой реабилитации" });

        try
        {
            var appointments = await _rehabilitationService.CreateAppointmentsFromProgramAsync(
                courseId,
                course.RehabProgramId.Value,
                dto?.StartDate ?? course.StartDate,
                cancellationToken: default);

            return Ok(new
            {
                message = $"Создано {appointments.Count} назначений",
                appointmentsCount = appointments.Count,
                appointments = appointments.Select(a => new
                {
                    a.Id,
                    a.ScheduledDateTime,
                    a.ServiceId,
                    a.RehabProgramServiceId
                })
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при создании назначений из программы");
            return StatusCode(500, new { message = "Ошибка при создании назначений", error = ex.Message });
        }
    }

    /// <summary>
    /// Рекомендовать программы реабилитации для пациента
    /// </summary>
    [HttpGet("recommend/{patientId}")]
    public async Task<IActionResult> RecommendPrograms(Guid patientId)
    {
        try
        {
            var recommendations = await _rehabilitationService.RecommendProgramsAsync(
                patientId,
                cancellationToken: default);

            return Ok(recommendations);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении рекомендаций программ");
            return StatusCode(500, new { message = "Ошибка при получении рекомендаций", error = ex.Message });
        }
    }

    /// <summary>
    /// Проверить соответствие курса программе реабилитации
    /// </summary>
    [HttpGet("{courseId}/compliance-check")]
    public async Task<IActionResult> CheckCompliance(Guid courseId)
    {
        try
        {
            var compliance = await _rehabilitationService.CheckProgramComplianceAsync(
                courseId,
                cancellationToken: default);

            return Ok(compliance);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при проверке соответствия");
            return StatusCode(500, new { message = "Ошибка при проверке соответствия", error = ex.Message });
        }
    }

    [HttpPost("{id}/complete")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> CompleteCourse(Guid id, [FromBody] CompleteCourseDto dto)
    {
        var course = await _context.RehabilitationCourses.FindAsync(id);
        if (course == null || course.IsDeleted)
            return NotFound();

        if (course.Status != CourseStatus.Active)
            return BadRequest(new { message = "Можно завершить только активный курс" });

        course.Status = CourseStatus.Completed;
        course.EndDate = dto.EndDate ?? DateTime.UtcNow;
        course.OutcomeNotes = dto.OutcomeNotes;
        course.Recommendations = dto.Recommendations;
        course.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Публикация события через CAP для асинхронной обработки
        var userId = Guid.TryParse(HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;
        await _capPublisher.PublishAsync("rehabilitation.course.completed", new RehabilitationCourseCompletedEvent
        {
            CourseId = course.Id,
            PatientId = course.PatientId,
            EndDate = course.EndDate ?? DateTime.UtcNow,
            CompletionNotes = course.OutcomeNotes,
            CompletedAt = DateTime.UtcNow,
            CompletedBy = userId
        });
        
        _logger?.LogInformation("Published rehabilitation.course.completed event for CourseId: {CourseId}", course.Id);

        return Ok(course);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var course = await _context.RehabilitationCourses.FindAsync(id);
        if (course == null || course.IsDeleted)
            return NotFound();

        course.IsDeleted = true;
        course.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Назначить/изменить бригаду для мобильного курса
    /// </summary>
    [HttpPost("{id}/assign-brigade")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> AssignBrigade(Guid id, [FromBody] AssignBrigadeDto dto)
    {
        var course = await _context.RehabilitationCourses
            .Include(c => c.Patient)
            .Include(c => c.AssignedMobileBrigade)
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        if (course == null)
            return NotFound(new { message = "Курс не найден" });

        if (course.FormType != RehabFormType.Mobile)
            return BadRequest(new { message = "Можно назначать бригаду только для мобильных курсов" });

        if (dto.MobileBrigadeId.HasValue)
        {
            var brigade = await _context.MobileBrigades
                .FirstOrDefaultAsync(b => b.Id == dto.MobileBrigadeId.Value && !b.IsDeleted && b.IsActive);

            if (brigade == null)
                return NotFound(new { message = "Мобильная бригада не найдена или неактивна" });

            course.AssignedMobileBrigadeId = dto.MobileBrigadeId.Value;
        }
        else
        {
            // Снять назначение
            course.AssignedMobileBrigadeId = null;
        }

        course.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Если бригада назначена, автоматически создаем выезды (если их еще нет)
        if (dto.MobileBrigadeId.HasValue && course.Patient != null)
        {
            var brigade = course.AssignedMobileBrigade;
            if (brigade != null)
            {
                // Проверяем, есть ли уже выезды для этого курса
                var existingVisits = await _context.MobileVisits
                    .Where(v => v.RehabilitationCourseId == course.Id && !v.IsDeleted)
                    .CountAsync();

                // Если выездов нет, создаем их автоматически
                if (existingVisits == 0)
                {
                    await CreateDefaultVisitsForCourseAsync(course, brigade);
                }
            }
        }

        // Отправляем уведомление
        var signalRService = HttpContext.RequestServices.GetService<Services.ISignalRService>();
        if (signalRService != null && course.Patient != null)
        {
            var brigade = course.AssignedMobileBrigade;
            await signalRService.NotificationSentToGroupAsync("notifications-staff", new
            {
                type = "info",
                title = dto.MobileBrigadeId.HasValue ? "Бригада назначена на курс" : "Бригада снята с курса",
                message = dto.MobileBrigadeId.HasValue
                    ? $"Пациент {course.Patient.LastName} {course.Patient.FirstName} назначен на бригаду {brigade?.Name}"
                    : $"Бригада снята с курса пациента {course.Patient.LastName} {course.Patient.FirstName}",
                courseId = course.Id.ToString(),
                patientId = course.PatientId.ToString(),
                brigadeId = dto.MobileBrigadeId?.ToString()
            });
        }

        // Получаем количество созданных выездов
        var visitsCount = await _context.MobileVisits
            .Where(v => v.RehabilitationCourseId == course.Id && !v.IsDeleted)
            .CountAsync();

        return Ok(new
        {
            course.Id,
            AssignedMobileBrigadeId = course.AssignedMobileBrigadeId,
            AssignedMobileBrigadeName = course.AssignedMobileBrigade?.Name,
            VisitsCreated = visitsCount
        });
    }

    /// <summary>
    /// Создать выезды по умолчанию для мобильного курса
    /// </summary>
    private async Task CreateDefaultVisitsForCourseAsync(RehabilitationCourse course, MobileBrigade brigade)
    {
        if (course.Patient == null)
            return;

        // Определяем частоту визитов: 2-3 раза в неделю
        var visitsPerWeek = 3;
        var courseDuration = course.PlannedEndDate.HasValue 
            ? (course.PlannedEndDate.Value - course.StartDate).Days 
            : 14; // По умолчанию 2 недели

        // Вычисляем общее количество визитов
        var totalVisits = Math.Max(1, (int)Math.Ceiling(courseDuration / 7.0 * visitsPerWeek));
        totalVisits = Math.Min(totalVisits, 10); // Максимум 10 визитов

        // Определяем интервал между визитами (дни)
        var daysBetweenVisits = courseDuration > 0 ? (double)courseDuration / totalVisits : 2.0;

        // Адрес и координаты пациента
        var patientAddress = course.Patient.Address ?? "Адрес не указан";
        var latitude = course.Patient.AddressLatitude ?? 55.7558; // Москва по умолчанию
        var longitude = course.Patient.AddressLongitude ?? 37.6173;

        // Если координаты не указаны, но есть адрес, пытаемся геокодировать
        if ((latitude == 0 || longitude == 0) && !string.IsNullOrEmpty(course.Patient.Address))
        {
            var mapsService = HttpContext.RequestServices.GetService<Services.IMapsService>();
            if (mapsService != null)
            {
                try
                {
                    var geocodeResult = await mapsService.GeocodeAsync(course.Patient.Address);
                    if (geocodeResult != null)
                    {
                        latitude = geocodeResult.Latitude;
                        longitude = geocodeResult.Longitude;
                        
                        // Сохраняем координаты в карточке пациента
                        course.Patient.AddressLatitude = latitude;
                        course.Patient.AddressLongitude = longitude;
                        await _context.SaveChangesAsync();
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Ошибка геокодирования адреса для пациента {PatientId}", course.PatientId);
                }
            }
        }

        // Создаем визиты
        var visits = new List<MobileVisit>();
        var startTime = new DateTime(course.StartDate.Year, course.StartDate.Month, course.StartDate.Day, 10, 0, 0, DateTimeKind.Utc); // 10:00 по умолчанию

        for (int i = 0; i < totalVisits; i++)
        {
            var scheduledDate = startTime.AddDays(Math.Floor(i * daysBetweenVisits));
            
            // Распределяем визиты по дням недели (предпочтительно будние дни)
            while (scheduledDate.DayOfWeek == DayOfWeek.Saturday || scheduledDate.DayOfWeek == DayOfWeek.Sunday)
            {
                scheduledDate = scheduledDate.AddDays(1);
            }

            var visit = new MobileVisit
            {
                MobileBrigadeId = brigade.Id,
                PatientId = course.PatientId,
                RehabilitationCourseId = course.Id,
                ScheduledDateTime = DateTimeHelper.ToUtc(scheduledDate),
                Address = patientAddress,
                Latitude = latitude,
                Longitude = longitude,
                Status = scheduledDate < DateTime.UtcNow ? MobileVisitStatus.Scheduled : MobileVisitStatus.Scheduled,
                EstimatedDurationMinutes = 60, // По умолчанию 1 час
                Notes = $"Плановый визит #{i + 1} в рамках курса реабилитации"
            };

            visits.Add(visit);
            _context.MobileVisits.Add(visit);
        }

        await _context.SaveChangesAsync();

        _logger?.LogInformation("Создано {Count} выездов для курса {CourseId} и бригады {BrigadeId}", 
            totalVisits, course.Id, brigade.Id);
    }

    /// <summary>
    /// Получить пациентов с мобильными курсами (для модуля мобильных бригад)
    /// </summary>
    [HttpGet("mobile-patients")]
    [Authorize]
    public async Task<IActionResult> GetMobilePatients([FromQuery] string? brigadeId, [FromQuery] string? hasBrigade)
    {
        try
        {
            var query = _context.RehabilitationCourses
                .Where(c => !c.IsDeleted && c.FormType == RehabFormType.Mobile)
                .Include(c => c.Patient)
                .Include(c => c.AssignedMobileBrigade)
                .AsQueryable();

            // Парсим brigadeId
            if (!string.IsNullOrEmpty(brigadeId) && Guid.TryParse(brigadeId, out var parsedBrigadeId))
            {
                query = query.Where(c => c.AssignedMobileBrigadeId == parsedBrigadeId);
            }

            // Парсим hasBrigade
            if (!string.IsNullOrEmpty(hasBrigade))
            {
                if (bool.TryParse(hasBrigade, out var hasBrigadeValue))
                {
                    if (hasBrigadeValue)
                    {
                        query = query.Where(c => c.AssignedMobileBrigadeId != null);
                    }
                    else
                    {
                        query = query.Where(c => c.AssignedMobileBrigadeId == null);
                    }
                }
            }

            var nowUtc = DateTime.UtcNow;

            var courses = await query
                .OrderByDescending(c => c.StartDate)
                .ToListAsync();

            // Загружаем MobileVisits отдельно для каждого курса
            var courseIds = courses.Select(c => c.Id).ToList();
            var mobileVisits = await _context.MobileVisits
                .Where(v => !v.IsDeleted && courseIds.Contains(v.RehabilitationCourseId ?? Guid.Empty))
                .ToListAsync();
            
            var visitsByCourse = mobileVisits
                .Where(v => v.RehabilitationCourseId.HasValue)
                .GroupBy(v => v.RehabilitationCourseId!.Value)
                .ToDictionary(g => g.Key, g => g.ToList());

            var result = courses.Select(c =>
            {
                var courseVisits = visitsByCourse.GetValueOrDefault(c.Id, new List<MobileVisit>());
                var completedVisitsCount = courseVisits.Count(v => v.Status == MobileVisitStatus.Completed);
                var nextVisit = courseVisits
                    .Where(v => v.Status == MobileVisitStatus.Scheduled && v.ScheduledDateTime > nowUtc)
                    .OrderBy(v => v.ScheduledDateTime)
                    .FirstOrDefault();

                return new
                {
                    CourseId = c.Id,
                    PatientId = c.PatientId,
                    PatientName = $"{c.Patient.LastName} {c.Patient.FirstName} {c.Patient.MiddleName}".Trim(),
                    PatientAddress = c.Patient.Address,
                    PatientAddressLatitude = c.Patient.AddressLatitude,
                    PatientAddressLongitude = c.Patient.AddressLongitude,
                    PatientPhone = c.Patient.Phone,
                    CourseStatus = c.Status.ToString(),
                    CourseStartDate = c.StartDate,
                    CoursePlannedEndDate = c.PlannedEndDate,
                    CourseEndDate = c.EndDate,
                    AssignedBrigadeId = c.AssignedMobileBrigadeId,
                    AssignedBrigadeName = c.AssignedMobileBrigade != null ? c.AssignedMobileBrigade.Name : null,
                    MobileVisitsCount = courseVisits.Count,
                    CompletedVisitsCount = completedVisitsCount,
                    NextVisitDate = nextVisit != null ? DateTimeHelper.ToUtc(nextVisit.ScheduledDateTime) : (DateTime?)null
                };
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            // Возвращаем пустой список вместо 500, чтобы не ломать UI
            _logger?.LogWarning(ex, "Ошибка при получении мобильных пациентов, возвращаем пустой список");
            return Ok(Array.Empty<object>());
        }
    }
}

public class AssignBrigadeDto
{
    public Guid? MobileBrigadeId { get; set; }
}

public class CreateCourseDto
{
    [System.Text.Json.Serialization.JsonPropertyName("patientId")]
    public Guid PatientId { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("rehabProgramId")]
    public Guid? RehabProgramId { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("formType")]
    [System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter))]
    public RehabFormType FormType { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("startDate")]
    public DateTime StartDate { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("plannedEndDate")]
    public DateTime? PlannedEndDate { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("diagnosis")]
    public string? Diagnosis { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("treatmentPlan")]
    public string? TreatmentPlan { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("goals")]
    public string? Goals { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("assignedMobileBrigadeId")]
    public Guid? AssignedMobileBrigadeId { get; set; } // Для мобильных курсов - назначить бригаду сразу
}

public class UpdateCourseDto
{
    public Guid? RehabProgramId { get; set; }
    public RehabFormType FormType { get; set; }
    public CourseStatus Status { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Diagnosis { get; set; }
    public string? TreatmentPlan { get; set; }
    public string? Goals { get; set; }
    public string? OutcomeNotes { get; set; }
    public string? Recommendations { get; set; }
    public Guid? AssignedMobileBrigadeId { get; set; } // Обновление назначенной бригады
}

public class CompleteCourseDto
{
    public DateTime? EndDate { get; set; }
    public string? OutcomeNotes { get; set; }
    public string? Recommendations { get; set; }
}

public class CreateCourseFromProgramDto
{
    public Guid PatientId { get; set; }
    public Guid ProgramId { get; set; }
    public DateTime StartDate { get; set; }
    public bool AutoSchedule { get; set; } = true;
}

public class CreateAppointmentsFromProgramDto
{
    public DateTime? StartDate { get; set; }
}

