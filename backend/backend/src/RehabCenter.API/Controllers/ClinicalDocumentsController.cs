using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;
using System.Text;
using System.Net;
using System.Text.Json;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с клиническими документами
/// </summary>
[ApiController]
[Route("api/clinical/clinicaldocuments")]
[Authorize]
public class ClinicalDocumentsController : ControllerBase
{
    private readonly IClinicalDocumentService _documentService;
    private readonly IDocumentExportService _documentExportService;
    private readonly ICdaGenerationService? _cdaGenerationService;
    private readonly ICryptoProValidationService? _cryptoProValidationService;
    private readonly IAuditService _auditService;
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ClinicalDocumentsController> _logger;

    public ClinicalDocumentsController(
        IClinicalDocumentService documentService,
        IDocumentExportService documentExportService,
        ICdaGenerationService? cdaGenerationService,
        ICryptoProValidationService? cryptoProValidationService,
        IAuditService auditService,
        RehabCenterDbContext context,
        ILogger<ClinicalDocumentsController> logger)
    {
        _documentService = documentService;
        _documentExportService = documentExportService;
        _cdaGenerationService = cdaGenerationService;
        _cryptoProValidationService = cryptoProValidationService;
        _auditService = auditService;
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Создать новый клинический документ
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateClinicalDocumentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var document = await _documentService.CreateAsync(dto, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to create clinical document");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating clinical document");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить все документы с фильтрами (для группировки по пациентам)
    /// </summary>
    [HttpGet("all")]
    [ProducesResponseType(typeof(IEnumerable<ClinicalDocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? patientId = null,
        [FromQuery] Guid? staffId = null,
        [FromQuery] ClinicalDocumentType? documentType = null,
        [FromQuery] DateTime? dateFrom = null,
        [FromQuery] DateTime? dateTo = null,
        [FromQuery] bool? isSigned = null,
        [FromQuery] string? searchText = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documents = await _documentService.GetAllAsync(
                patientId,
                staffId,
                documentType,
                dateFrom,
                dateTo,
                isSigned,
                searchText,
                cancellationToken);
            return Ok(documents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all clinical documents. PatientId: {PatientId}, StaffId: {StaffId}", patientId, staffId);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить клинический документ по ID (текущая версия)
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var document = await _documentService.GetByIdAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        // Логируем доступ к документу (FZ-152 compliance)
        var userIdGuid = GetCurrentUserId();
        var userId = userIdGuid.ToString();
        var patientId = document.PatientId;
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        
        if (patientId.HasValue)
        {
            await _auditService.LogPersonalDataAccessAsync(
                userId,
                patientId.Value,
                "View_Document",
                $"Просмотр клинического документа: {document.DocumentType}",
                ipAddress,
                cancellationToken);
        }
        else
        {
            // Логируем доступ к документу, даже если PatientId не указан
            await _auditService.LogActionAsync(
                userId,
                "View_Document",
                "ClinicalDocument",
                id.ToString(),
                $"Просмотр клинического документа: {document.DocumentType}",
                ipAddress,
                HttpContext.Request.Headers["User-Agent"].ToString(),
                null,
                null,
                cancellationToken);
        }

        return Ok(document);
    }

    /// <summary>
    /// Получить текущую версию документа
    /// </summary>
    [HttpGet("{id}/current")]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentVersion(Guid id, CancellationToken cancellationToken)
    {
        var document = await _documentService.GetCurrentVersionAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        return Ok(document);
    }

    /// <summary>
    /// Получить все версии документа
    /// </summary>
    [HttpGet("{id}/versions")]
    [ProducesResponseType(typeof(IEnumerable<ClinicalDocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetVersions(Guid id, CancellationToken cancellationToken)
    {
        var versions = await _documentService.GetVersionsAsync(id, cancellationToken);
        return Ok(versions);
    }

    /// <summary>
    /// Получить все документы для случая обслуживания
    /// </summary>
    [HttpGet("encounter/{encounterId}")]
    [ProducesResponseType(typeof(IEnumerable<ClinicalDocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByEncounterId(Guid encounterId, CancellationToken cancellationToken)
    {
        var documents = await _documentService.GetByEncounterIdAsync(encounterId, cancellationToken);
        return Ok(documents);
    }

    /// <summary>
    /// Получить последние значения из предыдущего осмотра пациента (для копирования)
    /// </summary>
    [HttpGet("patient/{patientId}/last-values")]
    [ProducesResponseType(typeof(RehabCenter.Application.DTOs.Clinical.LastDocumentValuesDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetLastValues(Guid patientId, [FromQuery] Guid? excludeDocumentId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var lastValues = await _documentService.GetLastValuesAsync(patientId, excludeDocumentId, cancellationToken);
            
            if (lastValues == null)
                return NotFound(new { message = "Предыдущий осмотр не найден" });

            return Ok(lastValues);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting last document values for patient {PatientId}", patientId);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Обновить клинический документ (создает новую версию)
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClinicalDocumentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var staffId = await GetCurrentStaffIdAsync();
            if (!staffId.HasValue)
                return Unauthorized(new { error = "Staff ID not found for current user" });
            
            var document = await _documentService.UpdateAsync(id, dto, staffId.Value, cancellationToken);
            return Ok(document);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to update clinical document {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating clinical document {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Подписать клинический документ
    /// </summary>
    [HttpPost("{id}/sign")]
    [ProducesResponseType(typeof(ClinicalDocumentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Sign(Guid id, [FromBody] SignClinicalDocumentDto? dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var signDto = dto ?? new SignClinicalDocumentDto
            {
                DocumentId = id,
                SignedByStaffId = userId
            };

            if (signDto.DocumentId != id)
                signDto.DocumentId = id;

            if (signDto.SignedByStaffId == Guid.Empty)
                signDto.SignedByStaffId = userId;

            var document = await _documentService.SignAsync(signDto, cancellationToken);
            return Ok(document);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to sign clinical document {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error signing clinical document {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Поиск документов по тексту (full-text search)
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IEnumerable<ClinicalDocumentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search([FromQuery] string searchText, [FromQuery] Guid? patientId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(searchText))
            return BadRequest(new { error = "Search text is required" });

        try
        {
            var documents = await _documentService.SearchAsync(searchText, patientId, cancellationToken);
            return Ok(documents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching clinical documents");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить предпросмотр документа для печати (HTML)
    /// </summary>
    [HttpGet("{id}/preview")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetPreview(Guid id, CancellationToken cancellationToken)
    {
        var document = await _documentService.GetByIdAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        try
        {
            var html = GeneratePreviewHtml(document);
            return Content(html, "text/html", Encoding.UTF8);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating preview for document {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить HTML предпросмотр CDA R2 документа (XSLT трансформация)
    /// </summary>
    [HttpGet("{id}/preview-html")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> GetCdaR2HtmlPreview(Guid id, CancellationToken cancellationToken)
    {
        if (_cdaGenerationService == null)
        {
            _logger.LogWarning("CDA R2 Generation Service is not available");
            return StatusCode(503, new { error = "CDA R2 generation service is not configured" });
        }

        var document = await _documentService.GetByIdAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        try
        {
            var html = await _cdaGenerationService.GenerateCdaR2HtmlAsync(id, cancellationToken);
            return Content(html, "text/html", Encoding.UTF8);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to generate CDA R2 HTML for document {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating CDA R2 HTML for document {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Экспорт документа в PDF
    /// </summary>
    [HttpGet("{id}/export/pdf")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ExportToPdf(Guid id, CancellationToken cancellationToken)
    {
        var document = await _documentService.GetByIdAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        try
        {
            var html = GeneratePreviewHtml(document);
            var pdfBytes = await _documentExportService.ConvertHtmlToPdfAsync(html, cancellationToken);
            
            return File(
                pdfBytes,
                "application/pdf",
                $"{document.Title?.Replace(" ", "_") ?? "document"}_{id}.pdf"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting document {Id} to PDF", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Экспорт документа в DOCX
    /// </summary>
    [HttpGet("{id}/export/docx")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ExportToDocx(Guid id, CancellationToken cancellationToken)
    {
        var document = await _documentService.GetByIdAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        try
        {
            var html = GeneratePreviewHtml(document);
            var docxBytes = await _documentExportService.ConvertHtmlToDocxAsync(html, cancellationToken);
            
            return File(
                docxBytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"{document.Title?.Replace(" ", "_") ?? "document"}_{id}.docx"
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting document {Id} to DOCX", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Экспорт документа в CDA R2 XML (для интеграции с ЕГИСЗ и РЭМД)
    /// </summary>
    [HttpGet("{id}/export/cda-r2")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ExportToCdaR2(Guid id, CancellationToken cancellationToken)
    {
        if (_cdaGenerationService == null)
        {
            _logger.LogWarning("CDA R2 Generation Service is not available");
            return StatusCode(503, new { error = "CDA R2 generation service is not configured" });
        }

        var document = await _documentService.GetByIdAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        try
        {
            var cdaXml = await _cdaGenerationService.GenerateCdaR2Async(id, cancellationToken);
            
            return File(
                Encoding.UTF8.GetBytes(cdaXml),
                "application/xml",
                $"{document.Title?.Replace(" ", "_") ?? "document"}_{id}_CDA-R2.xml"
            );
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to generate CDA R2 for document {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating CDA R2 for document {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Валидация CDA R2 XML документа
    /// </summary>
    [HttpPost("{id}/validate/cda-r2")]
    [ProducesResponseType(typeof(CdaValidationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> ValidateCdaR2(Guid id, CancellationToken cancellationToken)
    {
        if (_cdaGenerationService == null)
        {
            _logger.LogWarning("CDA R2 Generation Service is not available");
            return StatusCode(503, new { error = "CDA R2 generation service is not configured" });
        }

        var document = await _documentService.GetByIdAsync(id, cancellationToken);
        if (document == null)
            return NotFound(new { error = $"ClinicalDocument with ID {id} not found" });

        try
        {
            var cdaXml = await _cdaGenerationService.GenerateCdaR2Async(id, cancellationToken);
            var validationResult = await _cdaGenerationService.ValidateCdaR2Async(cdaXml, cancellationToken);
            
            return Ok(validationResult);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to validate CDA R2 for document {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating CDA R2 for document {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    private string GeneratePreviewHtml(ClinicalDocumentDto document)
    {
        var html = new StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html lang='ru'>");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset='UTF-8'>");
        html.AppendLine("<meta name='viewport' content='width=device-width, initial-scale=1.0'>");
        html.AppendLine("<title>" + WebUtility.HtmlEncode(document.Title ?? "Клинический документ") + "</title>");
        html.AppendLine("<style>");
        html.AppendLine("@media print { body { margin: 0; } .no-print { display: none; } @page { margin: 2cm; } }");
        html.AppendLine("body { font-family: 'Times New Roman', serif; padding: 20px; line-height: 1.6; max-width: 210mm; margin: 0 auto; }");
        html.AppendLine("h1 { color: #000; border-bottom: 2px solid #000; padding-bottom: 10px; text-align: center; margin-bottom: 30px; }");
        html.AppendLine("h2 { color: #000; margin-top: 25px; margin-bottom: 15px; border-bottom: 1px solid #ccc; padding-bottom: 5px; }");
        html.AppendLine("table { width: 100%; border-collapse: collapse; margin: 15px 0; page-break-inside: avoid; }");
        html.AppendLine("th, td { border: 1px solid #000; padding: 8px; text-align: left; }");
        html.AppendLine("th { background-color: #f0f0f0; font-weight: bold; }");
        html.AppendLine(".section { margin: 20px 0; page-break-inside: avoid; }");
        html.AppendLine(".soap-section { margin: 15px 0; }");
        html.AppendLine(".soap-label { font-weight: bold; color: #333; margin-top: 10px; }");
        html.AppendLine(".soap-content { margin-left: 20px; margin-bottom: 10px; white-space: pre-wrap; }");
        html.AppendLine("</style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        
        html.AppendLine($"<h1>{WebUtility.HtmlEncode(document.Title ?? "Клинический документ")}</h1>");
        
        // Основная информация
        html.AppendLine("<div class='section'>");
        html.AppendLine("<h2>Основная информация</h2>");
        html.AppendLine("<table>");
        html.AppendLine($"<tr><th style='width: 200px;'>Врач:</th><td>{WebUtility.HtmlEncode(document.StaffName ?? "-")}</td></tr>");
        html.AppendLine($"<tr><th>Дата осмотра:</th><td>{document.ExaminationDate:dd.MM.yyyy HH:mm}</td></tr>");
        if (!string.IsNullOrEmpty(document.PrimaryDiagnosisICD10))
        {
            html.AppendLine($"<tr><th>Диагноз (МКБ-10):</th><td><strong>{WebUtility.HtmlEncode(document.PrimaryDiagnosisICD10)}</strong> - {WebUtility.HtmlEncode(document.PrimaryDiagnosisDescription ?? "")}</td></tr>");
        }
        html.AppendLine($"<tr><th>Статус:</th><td>{(document.IsSigned ? "Подписан" : "Черновик")}</td></tr>");
        html.AppendLine("</table>");
        html.AppendLine("</div>");

        // Витальные показатели
        if (document.BloodPressureSystolic.HasValue || document.HeartRate.HasValue || document.Temperature.HasValue || 
            document.RespiratoryRate.HasValue || document.SpO2.HasValue)
        {
            html.AppendLine("<div class='section'>");
            html.AppendLine("<h2>Витальные показатели</h2>");
            html.AppendLine("<table>");
            if (document.BloodPressureSystolic.HasValue && document.BloodPressureDiastolic.HasValue)
            {
                html.AppendLine($"<tr><th>Артериальное давление:</th><td><strong>{document.BloodPressureSystolic}/{document.BloodPressureDiastolic}</strong> мм рт.ст.</td></tr>");
            }
            if (document.HeartRate.HasValue)
            {
                html.AppendLine($"<tr><th>Пульс:</th><td><strong>{document.HeartRate}</strong> уд/мин</td></tr>");
            }
            if (document.Temperature.HasValue)
            {
                html.AppendLine($"<tr><th>Температура тела:</th><td><strong>{document.Temperature:F1}</strong> °C</td></tr>");
            }
            if (document.RespiratoryRate.HasValue)
            {
                html.AppendLine($"<tr><th>Частота дыхания:</th><td><strong>{document.RespiratoryRate}</strong> в мин</td></tr>");
            }
            if (document.SpO2.HasValue)
            {
                html.AppendLine($"<tr><th>SpO2 (насыщение кислородом):</th><td><strong>{document.SpO2}</strong>%</td></tr>");
            }
            html.AppendLine("</table>");
            html.AppendLine("</div>");
        }

        // Парсинг и отображение StructuredData (SOAP данные)
        if (!string.IsNullOrEmpty(document.StructuredData) && document.StructuredData != "{}")
        {
            try
            {
                var structuredData = JsonSerializer.Deserialize<JsonElement>(document.StructuredData);
                JsonElement soapData = default;
                
                // Проверяем наличие SOAP данных
                if (structuredData.TryGetProperty("soap", out var soapElement))
                {
                    soapData = soapElement;
                }
                else if (structuredData.TryGetProperty("subjective", out var subj) || 
                         structuredData.TryGetProperty("objective", out var obj) ||
                         structuredData.TryGetProperty("assessment", out var ass) ||
                         structuredData.TryGetProperty("plan", out var pl))
                {
                    // Если SOAP данные на верхнем уровне
                    soapData = structuredData;
                }
                
                if (soapData.ValueKind != JsonValueKind.Undefined)
                {
                    html.AppendLine("<div class='section'>");
                    html.AppendLine("<h2>SOAP-протокол (Согласно Приказу Минздрава РФ №1030н)</h2>");
                    
                    // Subjective (S)
                    if (soapData.TryGetProperty("subjective", out var subjective))
                    {
                        html.AppendLine("<div class='soap-section'>");
                        html.AppendLine("<h3>S - Subjective (Субъективные данные)</h3>");
                        if (subjective.TryGetProperty("chiefComplaint", out var complaints) && !string.IsNullOrWhiteSpace(complaints.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>Жалобы:</div>");
                            html.AppendLine($"<div class='soap-content'>{WebUtility.HtmlEncode(complaints.GetString() ?? "")}</div>");
                        }
                        
                        if (subjective.TryGetProperty("historyOfPresentIllness", out var history) && !string.IsNullOrWhiteSpace(history.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>Анамнез настоящего заболевания:</div>");
                            html.AppendLine($"<div class='soap-content'>{WebUtility.HtmlEncode(history.GetString() ?? "")}</div>");
                        }
                        
                        if (subjective.TryGetProperty("pastMedicalHistory", out var pastHistory) && !string.IsNullOrWhiteSpace(pastHistory.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>История болезни:</div>");
                            html.AppendLine($"<div class='soap-content'>{WebUtility.HtmlEncode(pastHistory.GetString() ?? "")}</div>");
                        }
                        html.AppendLine("</div>");
                    }
                    
                    // Objective (O)
                    if (soapData.TryGetProperty("objective", out var objective))
                    {
                        html.AppendLine("<div class='soap-section'>");
                        html.AppendLine("<h3>O - Objective (Объективные данные)</h3>");
                        
                        if (objective.TryGetProperty("physicalExamination", out var physicalExam) && !string.IsNullOrWhiteSpace(physicalExam.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>Физикальное обследование:</div>");
                            html.AppendLine($"<div class='soap-content'>{WebUtility.HtmlEncode(physicalExam.GetString() ?? "")}</div>");
                        }
                        
                        if (objective.TryGetProperty("laboratoryResults", out var labResults) && !string.IsNullOrWhiteSpace(labResults.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>Результаты лабораторных исследований:</div>");
                            html.AppendLine($"<div class='soap-content'>{WebUtility.HtmlEncode(labResults.GetString() ?? "")}</div>");
                        }
                        html.AppendLine("</div>");
                    }
                    
                    // Assessment (A)
                    if (soapData.TryGetProperty("assessment", out var assessment))
                    {
                        html.AppendLine("<div class='soap-section'>");
                        html.AppendLine("<h3>A - Assessment (Оценка/Диагноз)</h3>");
                        
                        if (assessment.TryGetProperty("primaryDiagnosis", out var primaryDiagnosis) && !string.IsNullOrWhiteSpace(primaryDiagnosis.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>Основной диагноз:</div>");
                            html.AppendLine($"<div class='soap-content'><strong>{WebUtility.HtmlEncode(primaryDiagnosis.GetString() ?? "")}</strong></div>");
                        }
                        html.AppendLine("</div>");
                    }
                    
                    // Plan (P)
                    if (soapData.TryGetProperty("plan", out var plan))
                    {
                        html.AppendLine("<div class='soap-section'>");
                        html.AppendLine("<h3>P - Plan (План)</h3>");
                        
                        if (plan.TryGetProperty("treatmentPlan", out var treatmentPlan) && !string.IsNullOrWhiteSpace(treatmentPlan.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>План лечения:</div>");
                            html.AppendLine($"<div class='soap-content'>{WebUtility.HtmlEncode(treatmentPlan.GetString() ?? "")}</div>");
                        }
                        
                        if (plan.TryGetProperty("medications", out var medications) && !string.IsNullOrWhiteSpace(medications.GetString()))
                        {
                            html.AppendLine($"<div class='soap-label'>Назначенные лекарства:</div>");
                            html.AppendLine($"<div class='soap-content'>{WebUtility.HtmlEncode(medications.GetString() ?? "")}</div>");
                        }
                        html.AppendLine("</div>");
                    }
                    
                    html.AppendLine("</div>");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error parsing StructuredData for document {DocumentId}", document.Id);
            }
        }

        // Текстовое содержание (может быть HTML из WYSIWYG редактора)
        if (!string.IsNullOrEmpty(document.TextContent))
        {
            html.AppendLine("<div class='section'>");
            html.AppendLine("<h2>Содержание документа</h2>");
            // TextContent может содержать HTML (из WYSIWYG редактора), поэтому не кодируем его
            // Если это обычный текст, он все равно отобразится корректно
            html.AppendLine($"<div style='white-space: pre-wrap;'>{document.TextContent}</div>");
            html.AppendLine("</div>");
        }

        html.AppendLine("</body>");
        html.AppendLine("</html>");
        
        return html.ToString();
    }
    

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? User.FindFirst("sub")?.Value;
        
        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        throw new UnauthorizedAccessException("User ID not found in token");
    }

    private async Task<Guid?> GetCurrentStaffIdAsync()
    {
        var userId = GetCurrentUserId();
        var staff = await _context.Staff
            .Where(s => s.UserId == userId && !s.IsDeleted && s.IsActive)
            .FirstOrDefaultAsync();
        return staff?.Id;
    }
}

/// <summary>
/// Запрос на проверку цифровой подписи
/// </summary>
public class ValidateSignatureRequest
{
    /// <summary>
    /// Использовать хэш документа вместо полных данных
    /// </summary>
    public bool UseHash { get; set; }

    /// <summary>
    /// Хэш документа в Base64 (если UseHash = true)
    /// </summary>
    public string? DocumentHash { get; set; }

    /// <summary>
    /// Использовать CDA R2 XML для проверки подписи (если UseHash = false)
    /// </summary>
    public bool UseCdaR2 { get; set; } = false;
}

