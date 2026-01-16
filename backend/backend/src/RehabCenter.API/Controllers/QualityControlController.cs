using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/quality-control")]
[Authorize(Roles = "Admin,HeadOfDepartment,ChiefPhysician,Manager")]
public class QualityControlController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<QualityControlController> _logger;
    private readonly IQualityAnalyticsService _analyticsService;

    public QualityControlController(
        RehabCenterDbContext context,
        ILogger<QualityControlController> logger,
        IQualityAnalyticsService analyticsService)
    {
        _context = context;
        _logger = logger;
        _analyticsService = analyticsService;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Пользователь не авторизован");
        return userId;
    }

    private async Task<Staff?> GetCurrentStaffAsync()
    {
        var userId = GetCurrentUserId();
        return await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted);
    }

    #region Checklists and Audits

    [HttpGet("checklists")]
    public async Task<IActionResult> GetChecklists([FromQuery] string? category)
    {
        var query = _context.Checklists
            .AsNoTracking() // Оптимизация: read-only запрос
            .Include(c => c.Items.OrderBy(i => i.Order))
            .Where(c => !c.IsDeleted && c.IsActive)
            .AsQueryable();

        if (!string.IsNullOrEmpty(category))
            query = query.Where(c => c.Category == category);

        var checklists = await query.ToListAsync();

        var result = checklists.Select(c => new
        {
            c.Id,
            c.Name,
            c.Category,
            c.Description,
            c.Version,
            ItemsCount = c.Items.Count,
            Items = c.Items.Select(i => new
            {
                i.Id,
                i.Order,
                i.Question,
                i.ItemType,
                i.IsRequired
            })
        });

        return Ok(result);
    }

    [HttpPost("checklists/{id}/complete")]
    public async Task<IActionResult> CompleteChecklist(Guid id, [FromBody] CompleteChecklistDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId);
        if (staff == null)
            return BadRequest(new { message = "Сотрудник не найден" });

        var checklist = await _context.Checklists
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        if (checklist == null)
            return NotFound();

        var completion = new ChecklistCompletion
        {
            ChecklistId = id,
            PatientId = dto.PatientId,
            AppointmentId = dto.AppointmentId,
            CourseId = dto.CourseId,
            CompletedAt = DateTime.UtcNow,
            CompletedByStaffId = staff.Id,
            Notes = dto.Notes
        };

        int totalScore = 0;
        int maxScore = checklist.Items.Count;

        foreach (var itemDto in dto.Items)
        {
            var checklistItem = checklist.Items.FirstOrDefault(i => i.Id == itemDto.ItemId || i.Id == itemDto.ChecklistItemId);
            if (checklistItem == null) continue;

            var itemCompletion = new ChecklistItemCompletion
            {
                ChecklistItemId = checklistItem.Id,
                Answer = itemDto.Answer ?? "",
                Score = itemDto.Score,
                Notes = itemDto.Notes
            };

            completion.ItemCompletions.Add(itemCompletion);
            totalScore += itemDto.Score;
        }

        completion.Score = totalScore;
        completion.MaxScore = maxScore;

        _context.ChecklistCompletions.Add(completion);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCompletion), new { id = completion.Id }, completion);
    }

    [HttpGet("completions")]
    public async Task<IActionResult> GetCompletions(
        [FromQuery] Guid? checklistId,
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? appointmentId,
        [FromQuery] Guid? courseId)
    {
        var query = _context.ChecklistCompletions
            .Include(cc => cc.Checklist)
            .Include(cc => cc.CompletedByStaff)
            .Where(cc => !cc.IsDeleted)
            .AsQueryable();

        if (checklistId.HasValue)
            query = query.Where(cc => cc.ChecklistId == checklistId.Value);

        if (patientId.HasValue)
            query = query.Where(cc => cc.PatientId == patientId.Value);

        if (appointmentId.HasValue)
            query = query.Where(cc => cc.AppointmentId == appointmentId.Value);

        if (courseId.HasValue)
            query = query.Where(cc => cc.CourseId == courseId.Value);

        var completions = await query
            .OrderByDescending(cc => cc.CompletedAt)
            .ToListAsync();

        var result = completions.Select(cc => new
        {
            cc.Id,
            ChecklistId = cc.ChecklistId,
            ChecklistName = cc.Checklist.Name,
            Category = cc.Checklist.Category,
            PatientId = cc.PatientId,
            AppointmentId = cc.AppointmentId,
            CourseId = cc.CourseId,
            CompletedByStaffId = cc.CompletedByStaffId,
            CompletedByName = $"{cc.CompletedByStaff.LastName} {cc.CompletedByStaff.FirstName}".Trim(),
            cc.CompletedAt,
            cc.Score,
            cc.MaxScore,
            CompletedItemsCount = cc.ItemCompletions.Count,
            TotalItemsCount = cc.Checklist.Items.Count
        });

        return Ok(result);
    }

    [HttpGet("completions/{id}")]
    public async Task<IActionResult> GetCompletion(Guid id)
    {
        var completion = await _context.ChecklistCompletions
            .Include(cc => cc.Checklist)
            .Include(cc => cc.CompletedByStaff)
            .Include(cc => cc.ItemCompletions)
                .ThenInclude(ic => ic.ChecklistItem)
            .FirstOrDefaultAsync(cc => cc.Id == id && !cc.IsDeleted);

        if (completion == null)
            return NotFound();

        return Ok(completion);
    }

    [HttpPost("audits")]
    public async Task<IActionResult> CreateAudit([FromBody] CreateAuditDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId);
        if (staff == null)
            return BadRequest(new { message = "Сотрудник не найден" });

        var audit = new AuditLogEntry
        {
            AuditType = dto.AuditType,
            EntityType = dto.EntityType,
            EntityId = dto.EntityId,
            AuditedByStaffId = staff.Id,
            AuditDate = DateTime.UtcNow,
            Result = dto.Result,
            Findings = dto.Findings,
            Recommendations = dto.Recommendations,
            ChecklistCompletionId = dto.ChecklistCompletionId
        };

        _context.AuditLogEntries.Add(audit);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAudit), new { id = audit.Id }, audit);
    }

    [HttpGet("audits")]
    public async Task<IActionResult> GetAudits(
        [FromQuery] string? auditType,
        [FromQuery] string? entityType,
        [FromQuery] Guid? entityId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate)
    {
        var query = _context.AuditLogEntries
            .Include(ale => ale.AuditedByStaff)
            .Where(ale => !ale.IsDeleted)
            .AsQueryable();

        if (!string.IsNullOrEmpty(auditType))
            query = query.Where(ale => ale.AuditType == auditType);

        if (!string.IsNullOrEmpty(entityType))
            query = query.Where(ale => ale.EntityType == entityType);

        if (entityId.HasValue)
            query = query.Where(ale => ale.EntityId == entityId.Value);

        if (startDate.HasValue)
            query = query.Where(ale => ale.AuditDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(ale => ale.AuditDate <= endDate.Value);

        var audits = await query
            .OrderByDescending(ale => ale.AuditDate)
            .ToListAsync();

        var result = audits.Select(ale => new
        {
            ale.Id,
            ale.AuditType,
            ale.EntityType,
            ale.EntityId,
            AuditedBy = $"{ale.AuditedByStaff.LastName} {ale.AuditedByStaff.FirstName}",
            ale.AuditDate,
            ale.Result,
            ale.Findings,
            ale.Recommendations
        });

        return Ok(result);
    }

    [HttpGet("audits/{id}")]
    public async Task<IActionResult> GetAudit(Guid id)
    {
        var audit = await _context.AuditLogEntries
            .Include(ale => ale.AuditedByStaff)
            .Include(ale => ale.ChecklistCompletion)
            .FirstOrDefaultAsync(ale => ale.Id == id && !ale.IsDeleted);

        if (audit == null)
            return NotFound();

        return Ok(audit);
    }

    #endregion

    #region Quality Indicators

    /// <summary>
    /// Получить все показатели качества
    /// </summary>
    [HttpGet("indicators")]
    public async Task<IActionResult> GetIndicators([FromQuery] string? category, [FromQuery] bool? isActive)
    {
        try
        {
            var query = _context.QualityIndicators
                .Include(qi => qi.ResponsibleStaff)
                .Include(qi => qi.QualityStandard)
                .Where(qi => !qi.IsDeleted)
                .AsQueryable();

            if (!string.IsNullOrEmpty(category))
                query = query.Where(qi => qi.Category == category);

            if (isActive.HasValue)
                query = query.Where(qi => qi.IsActive == isActive.Value);

            var indicators = await query.ToListAsync();

            var result = indicators.Select(qi => new
            {
                qi.Id,
                qi.Code,
                qi.Name,
                qi.Description,
                qi.Category,
                qi.MeasurementUnit,
                qi.DataSource,
                qi.TargetValue,
                qi.IsActive,
                ResponsibleStaff = qi.ResponsibleStaff != null ? new
                {
                    qi.ResponsibleStaff.Id,
                    Name = $"{qi.ResponsibleStaff.LastName} {qi.ResponsibleStaff.FirstName}"
                } : null
            });

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting indicators");
            return StatusCode(500, new { message = "Ошибка при получении показателей", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать новый показатель качества
    /// </summary>
    [HttpPost("indicators")]
    [Authorize(Policy = "AdminOrManager")]
    public async Task<IActionResult> CreateIndicator([FromBody] CreateIndicatorDto dto)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null) return Unauthorized();

        var existing = await _context.QualityIndicators
            .FirstOrDefaultAsync(qi => qi.Code == dto.Code && !qi.IsDeleted);
        
        if (existing != null)
            return BadRequest(new { message = "Показатель с таким кодом уже существует" });

        var indicator = new QualityIndicator
        {
            Code = dto.Code,
            Name = dto.Name,
            Description = dto.Description,
            Category = dto.Category,
            MeasurementUnit = dto.MeasurementUnit,
            DataSource = dto.DataSource,
            TargetValue = dto.TargetValue,
            MinimumAcceptable = dto.MinimumAcceptable,
            MaximumAcceptable = dto.MaximumAcceptable,
            HigherIsBetter = dto.HigherIsBetter,
            IsActive = dto.IsActive ?? true,
            IsAutoCalculated = dto.IsAutoCalculated ?? false,
            EvaluationPeriodDays = dto.EvaluationPeriodDays ?? 30,
            RegulatoryReference = dto.RegulatoryReference,
            QualityStandardId = dto.QualityStandardId,
            ResponsibleStaffId = dto.ResponsibleStaffId
        };

        _context.QualityIndicators.Add(indicator);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetIndicator), new { id = indicator.Id }, indicator);
    }

    /// <summary>
    /// Получить показатель качества
    /// </summary>
    [HttpGet("indicators/{id}")]
    public async Task<IActionResult> GetIndicator(Guid id)
    {
        var indicator = await _context.QualityIndicators
            .Include(qi => qi.ResponsibleStaff)
            .Include(qi => qi.QualityStandard)
            .FirstOrDefaultAsync(qi => qi.Id == id && !qi.IsDeleted);

        if (indicator == null)
            return NotFound();

        var latestValue = await _context.QualityMetricValues
            .Where(qmv => qmv.QualityIndicatorId == id)
            .OrderByDescending(qmv => qmv.MeasurementDate)
            .FirstOrDefaultAsync();

        return Ok(new
        {
            indicator.Id,
            indicator.Code,
            indicator.Name,
            indicator.Description,
            indicator.Category,
            indicator.TargetValue,
            indicator.IsActive,
            LatestValue = latestValue != null ? new
            {
                latestValue.Value,
                latestValue.MeasurementDate,
                latestValue.Status
            } : null
        });
    }

    /// <summary>
    /// Рассчитать значение показателя
    /// </summary>
    [HttpPost("indicators/{id}/calculate")]
    public async Task<IActionResult> CalculateIndicator(Guid id, [FromBody] CalculateIndicatorDto dto)
    {
        try
        {
            var periodStart = dto.PeriodStart ?? DateTime.UtcNow.AddDays(-30);
            var periodEnd = dto.PeriodEnd ?? DateTime.UtcNow;

            var metricValue = await _analyticsService.CalculateIndicatorValueAsync(id, periodStart, periodEnd);
            return Ok(metricValue);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating indicator {IndicatorId}", id);
            return StatusCode(500, new { message = "Ошибка при расчете показателя", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить тренд показателя
    /// </summary>
    [HttpGet("indicators/{id}/trend")]
    public async Task<IActionResult> GetIndicatorTrend(Guid id, [FromQuery] int months = 6)
    {
        try
        {
            var trend = await _analyticsService.GetIndicatorTrendAsync(id, months);
            return Ok(trend);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting trend for indicator {IndicatorId}", id);
            return StatusCode(500, new { message = "Ошибка при получении тренда", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить показатель качества
    /// </summary>
    [HttpPut("indicators/{id}")]
    [Authorize(Policy = "AdminOrManager")]
    public async Task<IActionResult> UpdateIndicator(Guid id, [FromBody] UpdateIndicatorDto dto)
    {
        var indicator = await _context.QualityIndicators
            .FirstOrDefaultAsync(qi => qi.Id == id && !qi.IsDeleted);

        if (indicator == null)
            return NotFound();

        if (dto.Name != null) indicator.Name = dto.Name;
        if (dto.Description != null) indicator.Description = dto.Description;
        if (dto.Category != null) indicator.Category = dto.Category;
        if (dto.TargetValue.HasValue) indicator.TargetValue = dto.TargetValue;
        if (dto.MinimumAcceptable.HasValue) indicator.MinimumAcceptable = dto.MinimumAcceptable;
        if (dto.MaximumAcceptable.HasValue) indicator.MaximumAcceptable = dto.MaximumAcceptable;
        if (dto.IsActive.HasValue) indicator.IsActive = dto.IsActive.Value;
        if (dto.ResponsibleStaffId.HasValue) indicator.ResponsibleStaffId = dto.ResponsibleStaffId;

        indicator.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(indicator);
    }

    /// <summary>
    /// Удалить показатель качества
    /// </summary>
    [HttpDelete("indicators/{id}")]
    [Authorize(Policy = "AdminOrManager")]
    public async Task<IActionResult> DeleteIndicator(Guid id)
    {
        var indicator = await _context.QualityIndicators
            .FirstOrDefaultAsync(qi => qi.Id == id && !qi.IsDeleted);

        if (indicator == null)
            return NotFound();

        indicator.IsDeleted = true;
        indicator.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Получить значения показателя за период
    /// </summary>
    [HttpGet("indicators/{id}/values")]
    public async Task<IActionResult> GetIndicatorValues(Guid id, [FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var query = _context.QualityMetricValues
            .Where(qmv => qmv.QualityIndicatorId == id)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(qmv => qmv.MeasurementDate >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(qmv => qmv.MeasurementDate <= endDate.Value);

        var values = await query
            .OrderByDescending(qmv => qmv.MeasurementDate)
            .Select(qmv => new
            {
                qmv.Id,
                qmv.Value,
                qmv.MeasurementDate,
                qmv.Status,
                qmv.Assessment,
                CalculatedBy = qmv.CalculatedByStaff != null 
                    ? $"{qmv.CalculatedByStaff.LastName} {qmv.CalculatedByStaff.FirstName}" 
                    : null
            })
            .ToListAsync();

        return Ok(values);
    }

    /// <summary>
    /// Получить сводку показателей
    /// </summary>
    [HttpGet("indicators/summary")]
    public async Task<IActionResult> GetIndicatorsSummary([FromQuery] string? category)
    {
        var query = _context.QualityIndicators
            .Where(qi => !qi.IsDeleted && qi.IsActive)
            .AsQueryable();

        if (!string.IsNullOrEmpty(category))
            query = query.Where(qi => qi.Category == category);

        var indicators = await query.ToListAsync();
        var indicatorIds = indicators.Select(i => i.Id).ToList();

        var allValues = await _context.QualityMetricValues
            .Where(qmv => indicatorIds.Contains(qmv.QualityIndicatorId))
            .OrderByDescending(qmv => qmv.MeasurementDate)
            .ToListAsync();

        var latestValues = allValues
            .GroupBy(qmv => qmv.QualityIndicatorId)
            .ToDictionary(g => g.Key, g => g.First());

        var result = indicators.Select(qi => new
        {
            qi.Id,
            qi.Code,
            qi.Name,
            qi.Category,
            qi.TargetValue,
            CurrentValue = latestValues.ContainsKey(qi.Id) ? latestValues[qi.Id].Value : (decimal?)null,
            Status = latestValues.ContainsKey(qi.Id) ? latestValues[qi.Id].Status : "NoData",
            LastCalculated = latestValues.ContainsKey(qi.Id) ? latestValues[qi.Id].MeasurementDate : (DateTime?)null
        });

        return Ok(result);
    }

    #endregion

    #region Dashboard & Analytics

    /// <summary>
    /// Получить данные дашборда
    /// </summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        try
        {
            var dashboard = await _analyticsService.GetDashboardDataAsync(startDate, endDate);
            return Ok(dashboard);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting dashboard data");
            return StatusCode(500, new { message = "Ошибка при получении данных дашборда", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить аналитику по инцидентам
    /// </summary>
    [HttpGet("incidents/analytics")]
    public async Task<IActionResult> GetIncidentAnalytics([FromQuery] DateTime? startDate, [FromQuery] DateTime? endDate)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        try
        {
            var analytics = await _analyticsService.GetIncidentAnalyticsAsync(start, end);
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting incident analytics");
            return StatusCode(500, new { message = "Ошибка при получении аналитики", error = ex.Message });
        }
    }

    #endregion

    #region Quality Incidents

    /// <summary>
    /// Получить все инциденты
    /// </summary>
    [HttpGet("incidents")]
    public async Task<IActionResult> GetIncidents(
        [FromQuery] string? type,
        [FromQuery] string? severity,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var query = _context.QualityIncidents
                .Include(qi => qi.Patient)
                .Include(qi => qi.RegisteredByStaff)
                .Where(qi => !qi.IsDeleted)
                .AsQueryable();

            if (!string.IsNullOrEmpty(type))
                query = query.Where(qi => qi.Type == type);
            if (!string.IsNullOrEmpty(severity))
                query = query.Where(qi => qi.Severity == severity);
            if (!string.IsNullOrEmpty(status))
                query = query.Where(qi => qi.Status == status);

            var total = await query.CountAsync();

            var incidents = await query
                .OrderByDescending(qi => qi.IncidentDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(qi => new
                {
                    qi.Id,
                    qi.IncidentNumber,
                    qi.Title,
                    qi.Type,
                    qi.Severity,
                    qi.Status,
                    qi.IncidentDate,
                    Patient = qi.Patient != null ? new
                    {
                        qi.Patient.Id,
                        Name = $"{qi.Patient.LastName} {qi.Patient.FirstName}"
                    } : null,
                    RegisteredBy = $"{qi.RegisteredByStaff.LastName} {qi.RegisteredByStaff.FirstName}"
                })
                .ToListAsync();

            return Ok(new { data = incidents, total, page, pageSize });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting incidents");
            return StatusCode(500, new { message = "Ошибка при получении инцидентов", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать новый инцидент
    /// </summary>
    [HttpPost("incidents")]
    public async Task<IActionResult> CreateIncident([FromBody] CreateIncidentDto dto)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null) return Unauthorized();

        var incidentNumber = $"INC-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";

        var incident = new QualityIncident
        {
            IncidentNumber = incidentNumber,
            Type = dto.Type,
            Title = dto.Title,
            Description = dto.Description,
            Severity = dto.Severity,
            PatientId = dto.PatientId,
            AppointmentId = dto.AppointmentId,
            CourseId = dto.CourseId,
            IncidentDate = dto.IncidentDate ?? DateTime.UtcNow,
            RegisteredByStaffId = staff.Id,
            Status = "New",
            Category = dto.Category
        };

        _context.QualityIncidents.Add(incident);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetIncident), new { id = incident.Id }, incident);
    }

    /// <summary>
    /// Получить инцидент
    /// </summary>
    [HttpGet("incidents/{id}")]
    public async Task<IActionResult> GetIncident(Guid id)
    {
        var incident = await _context.QualityIncidents
            .AsNoTracking() // Оптимизация: read-only запрос
            .Include(qi => qi.Patient)
            .Include(qi => qi.RegisteredByStaff)
            .Include(qi => qi.Comments)
                .ThenInclude(c => c.AuthorStaff)
            .Include(qi => qi.History)
                .ThenInclude(h => h.ChangedByStaff)
            .AsSplitQuery() // Оптимизация: разделение запросов
            .FirstOrDefaultAsync(qi => qi.Id == id && !qi.IsDeleted);

        if (incident == null)
            return NotFound();

        return Ok(new
        {
            incident.Id,
            incident.IncidentNumber,
            incident.Type,
            incident.Title,
            incident.Description,
            incident.Severity,
            incident.Status,
            incident.IncidentDate,
            incident.ResolvedAt,
            incident.Resolution,
            incident.RootCause,
            incident.CorrectiveAction,
            incident.PreventiveAction,
            incident.Category,
            Patient = incident.Patient != null ? new
            {
                incident.Patient.Id,
                Name = $"{incident.Patient.LastName} {incident.Patient.FirstName}"
            } : null,
            RegisteredBy = new
            {
                incident.RegisteredByStaff.Id,
                Name = $"{incident.RegisteredByStaff.LastName} {incident.RegisteredByStaff.FirstName}"
            },
            Comments = incident.Comments.Select(c => new
            {
                c.Id,
                Comment = c.Comment,
                c.IsInternal,
                AuthorStaff = new
                {
                    c.AuthorStaff.Id,
                    Name = $"{c.AuthorStaff.LastName} {c.AuthorStaff.FirstName}"
                },
                c.CreatedAt
            }),
            History = incident.History.OrderByDescending(h => h.ChangedAt).Select(h => new
            {
                h.Id,
                h.Action,
                h.OldValue,
                h.NewValue,
                ChangedByStaff = new
                {
                    h.ChangedByStaff.Id,
                    Name = $"{h.ChangedByStaff.LastName} {h.ChangedByStaff.FirstName}"
                },
                h.ChangedAt
            })
        });
    }

    /// <summary>
    /// Обновить статус инцидента
    /// </summary>
    [HttpPatch("incidents/{id}/status")]
    public async Task<IActionResult> UpdateIncidentStatus(Guid id, [FromBody] UpdateIncidentStatusDto dto)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null) return Unauthorized();

        var incident = await _context.QualityIncidents
            .FirstOrDefaultAsync(qi => qi.Id == id && !qi.IsDeleted);

        if (incident == null)
            return NotFound();

        var oldStatus = incident.Status;
        incident.Status = dto.Status;

        if (dto.Status == "Resolved" || dto.Status == "Closed")
        {
            incident.ResolvedAt = DateTime.UtcNow;
            incident.ResolvedByStaffId = staff.Id;
            incident.Resolution = dto.Resolution;
        }

        _context.QualityIncidents.Update(incident);
        
        var history = new QualityIncidentHistory
        {
            QualityIncidentId = incident.Id,
            Action = "StatusChanged",
            OldValue = oldStatus,
            NewValue = dto.Status,
            ChangedByStaffId = staff.Id
        };
        _context.QualityIncidentHistories.Add(history);

        // Добавить комментарий, если указан
        if (!string.IsNullOrEmpty(dto.Comment))
        {
            var comment = new QualityIncidentComment
            {
                QualityIncidentId = incident.Id,
                AuthorStaffId = staff.Id,
                Comment = dto.Comment,
                IsInternal = true
            };
            _context.QualityIncidentComments.Add(comment);
        }

        // Обновить дополнительные поля, если указаны
        if (dto.RootCause != null)
            incident.RootCause = dto.RootCause;
        if (dto.CorrectiveAction != null)
            incident.CorrectiveAction = dto.CorrectiveAction;
        if (dto.PreventiveAction != null)
            incident.PreventiveAction = dto.PreventiveAction;

        await _context.SaveChangesAsync();

        return Ok(incident);
    }

    /// <summary>
    /// Добавить комментарий к инциденту
    /// </summary>
    [HttpPost("incidents/{id}/comments")]
    public async Task<IActionResult> AddIncidentComment(Guid id, [FromBody] AddIncidentCommentDto dto)
    {
        var staff = await GetCurrentStaffAsync();
        if (staff == null) return Unauthorized();

        var incident = await _context.QualityIncidents
            .FirstOrDefaultAsync(qi => qi.Id == id && !qi.IsDeleted);

        if (incident == null)
            return NotFound();

        var comment = new QualityIncidentComment
        {
            QualityIncidentId = incident.Id,
            AuthorStaffId = staff.Id,
            Comment = dto.Comment,
            IsInternal = dto.IsInternal ?? true
        };

        _context.QualityIncidentComments.Add(comment);
        await _context.SaveChangesAsync();

        var result = await _context.QualityIncidentComments
            .Include(c => c.AuthorStaff)
            .FirstOrDefaultAsync(c => c.Id == comment.Id);

        if (result == null)
            return StatusCode(500, new { message = "Ошибка при создании комментария" });

        return Ok(new
        {
            result.Id,
            Comment = result.Comment,
            result.IsInternal,
            AuthorStaff = new
            {
                result.AuthorStaff.Id,
                Name = $"{result.AuthorStaff.LastName} {result.AuthorStaff.FirstName}"
            },
            result.CreatedAt
        });
    }

    #endregion
}

public class CompleteChecklistDto
{
    public Guid? PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? CourseId { get; set; }
    public string? Notes { get; set; }
    public List<ChecklistItemAnswerDto> Items { get; set; } = new();
}

public class ChecklistItemAnswerDto
{
    public Guid ItemId { get; set; }
    public Guid? ChecklistItemId { get; set; } // Альтернативное поле для совместимости
    public string? Answer { get; set; }
    public int Score { get; set; }
    public string? Notes { get; set; }
}

public class CreateAuditDto
{
    public string AuditType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string Result { get; set; } = string.Empty;
    public string? Findings { get; set; }
    public string? Recommendations { get; set; }
    public Guid? ChecklistCompletionId { get; set; }
}

public class CreateIndicatorDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string MeasurementUnit { get; set; } = string.Empty;
    public string? CalculationFormula { get; set; }
    public string DataSource { get; set; } = string.Empty;
    public decimal? TargetValue { get; set; }
    public decimal? MinimumAcceptable { get; set; }
    public decimal? MaximumAcceptable { get; set; }
    public bool HigherIsBetter { get; set; } = true;
    public bool? IsActive { get; set; }
    public bool? IsAutoCalculated { get; set; }
    public int? EvaluationPeriodDays { get; set; }
    public string? RegulatoryReference { get; set; }
    public Guid? QualityStandardId { get; set; }
    public Guid? ResponsibleStaffId { get; set; }
    public string? CalculationSchedule { get; set; }
}

public class UpdateIndicatorDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Category { get; set; }
    public decimal? TargetValue { get; set; }
    public decimal? MinimumAcceptable { get; set; }
    public decimal? MaximumAcceptable { get; set; }
    public bool? IsActive { get; set; }
    public Guid? ResponsibleStaffId { get; set; }
}

public class CalculateIndicatorDto
{
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }
}

public class CreateIncidentDto
{
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = "Medium";
    public Guid? PatientId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? CourseId { get; set; }
    public Guid? StaffId { get; set; }
    public DateTime? IncidentDate { get; set; }
    public DateTime? DetectedAt { get; set; }
    public string? Category { get; set; }
}

public class UpdateIncidentStatusDto
{
    public string Status { get; set; } = string.Empty;
    public string? Resolution { get; set; }
    public string? RootCause { get; set; }
    public string? CorrectiveAction { get; set; }
    public string? PreventiveAction { get; set; }
    public string? Comment { get; set; }
}

public class AddIncidentCommentDto
{
    public string Comment { get; set; } = string.Empty;
    public bool? IsInternal { get; set; }
}

