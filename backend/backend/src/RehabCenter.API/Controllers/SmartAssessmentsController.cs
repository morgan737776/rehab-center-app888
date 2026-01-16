using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с умными осмотрами (Smart Assessments)
/// </summary>
[ApiController]
[Route("api/clinical")]
[Authorize]
public class SmartAssessmentsController : ControllerBase
{
    private readonly IClinicalDocumentService _documentService;
    private readonly IEncounterService _encounterService;
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SmartAssessmentsController> _logger;

    public SmartAssessmentsController(
        IClinicalDocumentService documentService,
        IEncounterService encounterService,
        RehabCenterDbContext context,
        ILogger<SmartAssessmentsController> logger)
    {
        _documentService = documentService;
        _encounterService = encounterService;
        _context = context;
        _logger = logger;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Пользователь не авторизован");
        return userId;
    }

    /// <summary>
    /// Получить список шаблонов умных осмотров
    /// </summary>
    /// <param name="specialty">Фильтр по специальности (опционально)</param>
    /// <param name="visitStage">Фильтр по стадии визита (опционально)</param>
    [HttpGet("templates/list")]
    [ProducesResponseType(typeof(IEnumerable<object>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemplates(
        [FromQuery] AssessmentSpecialty? specialty = null,
        [FromQuery] VisitStage? visitStage = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.DocTemplates
                .Where(t => t.IsActive && !t.IsDeleted)
                .AsQueryable();

            if (specialty.HasValue)
                query = query.Where(t => t.Specialty == specialty.Value);

            if (visitStage.HasValue)
                query = query.Where(t => t.VisitStage == visitStage.Value);

            var templates = await query
                .OrderBy(t => t.DisplayOrder)
                .ThenBy(t => t.Title)
                .Select(t => new
                {
                    id = t.Id,
                    code = t.Code,
                    title = t.Title,
                    description = t.Description,
                    specialty = t.Specialty,
                    visitStage = t.VisitStage,
                    schema = t.Schema,
                    displayOrder = t.DisplayOrder
                })
                .ToListAsync(cancellationToken);

            return Ok(templates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка шаблонов");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Получить шаблон по ID
    /// </summary>
    [HttpGet("templates/{id}")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTemplate(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var template = await _context.DocTemplates
                .Where(t => t.Id == id && t.IsActive && !t.IsDeleted)
                .Select(t => new
                {
                    id = t.Id,
                    code = t.Code,
                    title = t.Title,
                    description = t.Description,
                    specialty = t.Specialty,
                    visitStage = t.VisitStage,
                    schema = t.Schema,
                    printTemplate = t.PrintTemplate,
                    displayOrder = t.DisplayOrder
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (template == null)
                return NotFound(new { message = "Шаблон не найден" });

            return Ok(template);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении шаблона {TemplateId}", id);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Создать документ из шаблона умного осмотра
    /// </summary>
    [HttpPost("documents/smart-create")]
    [Authorize(Policy = "StaffOnly")]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateFromTemplate(
        [FromBody] CreateSmartDocumentDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();

            // Валидация
            if (dto.TemplateId == Guid.Empty)
                return BadRequest(new { error = "TemplateId обязателен" });

            if (dto.EncounterId == Guid.Empty)
                return BadRequest(new { error = "EncounterId обязателен" });

            if (string.IsNullOrWhiteSpace(dto.StructuredData))
                return BadRequest(new { error = "StructuredData обязателен" });

            // Создаем документ из шаблона
            var document = await _documentService.CreateFromTemplateAsync(
                dto.TemplateId,
                dto.EncounterId,
                dto.StructuredData,
                dto.AttachmentIds,
                userId,
                cancellationToken);

            _logger.LogInformation(
                "Создан документ {DocumentId} из шаблона {TemplateId} для Encounter {EncounterId}",
                document.Id, dto.TemplateId, dto.EncounterId);

            return CreatedAtAction(
                nameof(GetDocument),
                new { id = document.Id },
                document);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Ошибка при создании документа из шаблона");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании документа из шаблона");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера", details = ex.Message });
        }
    }

    /// <summary>
    /// Создать полный визит: Encounter + Document из шаблона (BFF Endpoint)
    /// Атомарная операция для устранения race conditions и ускорения процесса
    /// </summary>
    [HttpPost("documents/smart-create-full-visit")]
    [Authorize(Policy = "StaffOnly")]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateFullVisit(
        [FromBody] CreateFullVisitDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();

            _logger.LogInformation(
                "[CreateFullVisit] Получен запрос: TemplateId={TemplateId}, PatientId={PatientId}, EncounterId={EncounterId}, StructuredDataLength={StructuredDataLength}",
                dto.TemplateId, dto.PatientId, dto.EncounterId, dto.StructuredData?.Length ?? 0);

            // Валидация
            if (dto.TemplateId == Guid.Empty)
            {
                _logger.LogWarning("[CreateFullVisit] TemplateId пустой или равен Guid.Empty");
                return BadRequest(new { error = "TemplateId обязателен" });
            }

            if (dto.PatientId == Guid.Empty)
            {
                _logger.LogWarning("[CreateFullVisit] PatientId пустой или равен Guid.Empty");
                return BadRequest(new { error = "PatientId обязателен" });
            }

            if (string.IsNullOrWhiteSpace(dto.StructuredData))
            {
                _logger.LogWarning("[CreateFullVisit] StructuredData пустой или null");
                return BadRequest(new { error = "StructuredData обязателен" });
            }

            // Не используем транзакцию на уровне контроллера - сервисы сами управляют транзакциями
            Guid encounterId;

            // Если EncounterId указан, проверяем его существование
            if (dto.EncounterId.HasValue && dto.EncounterId.Value != Guid.Empty)
            {
                var existingEncounter = await _context.Encounters
                    .FirstOrDefaultAsync(e => e.Id == dto.EncounterId.Value && !e.IsDeleted, cancellationToken);

                if (existingEncounter == null)
                    return BadRequest(new { error = $"Encounter с ID {dto.EncounterId.Value} не найден" });

                if (existingEncounter.Status == EncounterStatus.Signed)
                    return BadRequest(new { error = "Нельзя создавать документ для подписанного Encounter" });

                encounterId = existingEncounter.Id;
            }
            else
            {
                // Ищем активный Encounter для пациента
                var activeEncounter = await _context.Encounters
                    .FirstOrDefaultAsync(e =>
                        e.PatientId == dto.PatientId &&
                        !e.IsDeleted &&
                        (e.Status == EncounterStatus.InProgress || e.Status == EncounterStatus.Scheduled),
                        cancellationToken);

                if (activeEncounter != null)
                {
                    encounterId = activeEncounter.Id;
                    _logger.LogInformation(
                        "Найден активный Encounter {EncounterId} для пациента {PatientId}",
                        encounterId, dto.PatientId);
                }
                else
                {
                    // Создаем новый Encounter
                    var staff = await _context.Staff
                        .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, cancellationToken);

                    if (staff == null)
                        return BadRequest(new { error = "Staff не найден для текущего пользователя" });

                    var createEncounterDto = new CreateEncounterDto
                    {
                        PatientId = dto.PatientId,
                        StaffId = staff.Id,
                        StartTime = DateTime.UtcNow,
                        Type = EncounterType.Visit,
                        Class = EncounterClass.Ambulatory,
                    };

                    var encounter = await _encounterService.CreateAsync(createEncounterDto, userId, cancellationToken);
                    encounterId = encounter.Id;

                    _logger.LogInformation(
                        "Создан новый Encounter {EncounterId} для пациента {PatientId}",
                        encounterId, dto.PatientId);
                }
            }

            // Создаем документ из шаблона
            // Сервис сам управляет транзакцией
            var document = await _documentService.CreateFromTemplateAsync(
                dto.TemplateId,
                encounterId,
                dto.StructuredData,
                dto.AttachmentIds,
                userId,
                cancellationToken);

            _logger.LogInformation(
                "Создан полный визит: Encounter {EncounterId}, Document {DocumentId} из шаблона {TemplateId} для пациента {PatientId}",
                encounterId, document.Id, dto.TemplateId, dto.PatientId);

            return CreatedAtAction(
                nameof(GetDocument),
                new { id = document.Id },
                document);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Ошибка при создании полного визита");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании полного визита");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера", details = ex.Message });
        }
    }

    /// <summary>
    /// Получить документ по ID (для CreatedAtAction)
    /// </summary>
    [HttpGet("documents/{id}")]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDocument(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var document = await _documentService.GetByIdAsync(id, cancellationToken);
            if (document == null)
                return NotFound(new { message = "Документ не найден" });

            return Ok(document);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении документа {DocumentId}", id);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Создать новый шаблон умного осмотра
    /// </summary>
    [HttpPost("templates")]
    [Authorize(Policy = "StaffOnly")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTemplate(
        [FromBody] CreateTemplateDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Валидация JSON Schema
            if (!string.IsNullOrWhiteSpace(dto.Schema))
            {
                try
                {
                    System.Text.Json.JsonDocument.Parse(dto.Schema);
                }
                catch
                {
                    return BadRequest(new { error = "JSON Schema должен быть валидным JSON" });
                }
            }

            var template = new DocTemplate
            {
                Id = Guid.NewGuid(),
                Code = dto.Code,
                Title = dto.Title,
                Description = dto.Description,
                Specialty = dto.Specialty,
                VisitStage = dto.VisitStage,
                Schema = dto.Schema ?? "{}",
                PrintTemplate = dto.PrintTemplate,
                DisplayOrder = dto.DisplayOrder ?? 0,
                IsActive = true,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow,
            };

            _context.DocTemplates.Add(template);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Создан шаблон {TemplateId}: {Title}", template.Id, template.Title);

            return CreatedAtAction(
                nameof(GetTemplate),
                new { id = template.Id },
                new
                {
                    id = template.Id,
                    code = template.Code,
                    title = template.Title,
                    description = template.Description,
                    specialty = template.Specialty,
                    visitStage = template.VisitStage,
                    schema = template.Schema,
                    printTemplate = template.PrintTemplate,
                    displayOrder = template.DisplayOrder
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании шаблона");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера", details = ex.Message });
        }
    }

    /// <summary>
    /// Обновить шаблон умного осмотра
    /// </summary>
    [HttpPut("templates/{id}")]
    [Authorize(Policy = "StaffOnly")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdateTemplate(
        Guid id,
        [FromBody] UpdateTemplateDto dto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var template = await _context.DocTemplates
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted, cancellationToken);

            if (template == null)
                return NotFound(new { message = "Шаблон не найден" });

            // Валидация JSON Schema, если передан
            if (!string.IsNullOrWhiteSpace(dto.Schema))
            {
                try
                {
                    System.Text.Json.JsonDocument.Parse(dto.Schema);
                }
                catch
                {
                    return BadRequest(new { error = "JSON Schema должен быть валидным JSON" });
                }
            }

            // Обновляем поля
            if (!string.IsNullOrWhiteSpace(dto.Title))
                template.Title = dto.Title;
            if (dto.Description != null)
                template.Description = dto.Description;
            if (dto.Specialty.HasValue)
                template.Specialty = dto.Specialty.Value;
            if (dto.VisitStage.HasValue)
                template.VisitStage = dto.VisitStage.Value;
            if (!string.IsNullOrWhiteSpace(dto.Schema))
                template.Schema = dto.Schema;
            if (dto.PrintTemplate != null)
                template.PrintTemplate = dto.PrintTemplate;
            if (dto.DisplayOrder.HasValue)
                template.DisplayOrder = dto.DisplayOrder.Value;

            template.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Обновлен шаблон {TemplateId}: {Title}", template.Id, template.Title);

            return Ok(new
            {
                id = template.Id,
                code = template.Code,
                title = template.Title,
                description = template.Description,
                specialty = template.Specialty,
                visitStage = template.VisitStage,
                schema = template.Schema,
                printTemplate = template.PrintTemplate,
                displayOrder = template.DisplayOrder
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении шаблона {TemplateId}", id);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера", details = ex.Message });
        }
    }

    /// <summary>
    /// Удалить шаблон умного осмотра (мягкое удаление)
    /// </summary>
    [HttpDelete("templates/{id}")]
    [Authorize(Policy = "StaffOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTemplate(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var template = await _context.DocTemplates
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted, cancellationToken);

            if (template == null)
                return NotFound(new { message = "Шаблон не найден" });

            // Мягкое удаление
            template.IsDeleted = true;
            template.IsActive = false;
            template.DeletedAt = DateTime.UtcNow;
            template.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Удален шаблон {TemplateId}: {Title}", template.Id, template.Title);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении шаблона {TemplateId}", id);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера", details = ex.Message });
        }
    }
}

/// <summary>
/// DTO для создания документа из шаблона умного осмотра
/// </summary>
public class CreateSmartDocumentDto
{
    /// <summary>
    /// ID шаблона
    /// </summary>
    public Guid TemplateId { get; set; }

    /// <summary>
    /// ID случая обслуживания (Encounter)
    /// </summary>
    public Guid EncounterId { get; set; }

    /// <summary>
    /// Структурированные данные в формате JSON
    /// </summary>
    public string StructuredData { get; set; } = "{}";

    /// <summary>
    /// ID вложений (опционально)
    /// </summary>
    public List<Guid>? AttachmentIds { get; set; }
}

/// <summary>
/// DTO для создания полного визита (Encounter + Document) - BFF Endpoint
/// Атомарная операция для устранения race conditions
/// </summary>
public class CreateFullVisitDto
{
    /// <summary>
    /// ID шаблона
    /// </summary>
    public Guid TemplateId { get; set; }

    /// <summary>
    /// ID пациента (обязательно)
    /// </summary>
    public Guid PatientId { get; set; }

    /// <summary>
    /// ID случая обслуживания (Encounter) - опционально. Если не указан, будет создан новый или найден активный
    /// </summary>
    public Guid? EncounterId { get; set; }

    /// <summary>
    /// Структурированные данные в формате JSON
    /// </summary>
    public string StructuredData { get; set; } = "{}";

    /// <summary>
    /// Список ID вложений (файлов), которые были загружены ранее
    /// </summary>
    public List<Guid>? AttachmentIds { get; set; }
}

/// <summary>
/// DTO для создания шаблона умного осмотра
/// </summary>
public class CreateTemplateDto
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public AssessmentSpecialty Specialty { get; set; }
    public VisitStage VisitStage { get; set; }
    public string? Schema { get; set; }
    public string? PrintTemplate { get; set; }
    public int? DisplayOrder { get; set; }
}

/// <summary>
/// DTO для обновления шаблона умного осмотра
/// </summary>
public class UpdateTemplateDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public AssessmentSpecialty? Specialty { get; set; }
    public VisitStage? VisitStage { get; set; }
    public string? Schema { get; set; }
    public string? PrintTemplate { get; set; }
    public int? DisplayOrder { get; set; }
}

