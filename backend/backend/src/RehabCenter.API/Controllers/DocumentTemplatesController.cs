using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с шаблонами документов
/// V4.0: Smart Templates (SOAP, Initial Assessment)
/// </summary>
[ApiController]
[Route("api/clinical/documents/templates")]
[Authorize]
public class DocumentTemplatesController : ControllerBase
{
    private readonly IDocumentTemplateService _templateService;
    private readonly ILogger<DocumentTemplatesController> _logger;

    public DocumentTemplatesController(
        IDocumentTemplateService templateService,
        ILogger<DocumentTemplatesController> logger)
    {
        _templateService = templateService;
        _logger = logger;
    }

    /// <summary>
    /// Сохранить SOAP-дневник
    /// </summary>
    [HttpPost("soap/{encounterId}")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveSoapNote(
        Guid encounterId,
        [FromBody] SoapNoteDto soapNote,
        [FromQuery] DateTime? examinationDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var staffId = Guid.NewGuid(); // TODO: Получить из текущего пользователя

            var documentId = await _templateService.SaveSoapNoteAsync(
                encounterId,
                soapNote,
                staffId,
                examinationDate,
                cancellationToken);

            return Ok(new { documentId });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid SOAP note structure");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving SOAP note");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить SOAP-дневник из документа
    /// </summary>
    [HttpGet("soap/{documentId}")]
    [ProducesResponseType(typeof(SoapNoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSoapNote(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var soapNote = await _templateService.GetSoapNoteAsync(
                documentId,
                cancellationToken);

            if (soapNote == null)
                return NotFound(new { error = "SOAP note not found" });

            return Ok(soapNote);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting SOAP note");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Сохранить Initial Assessment
    /// </summary>
    [HttpPost("initial-assessment/{encounterId}")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SaveInitialAssessment(
        Guid encounterId,
        [FromBody] Dictionary<string, object> assessmentData,
        [FromQuery] DateTime? examinationDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var staffId = Guid.NewGuid(); // TODO: Получить из текущего пользователя

            var documentId = await _templateService.SaveInitialAssessmentAsync(
                encounterId,
                assessmentData,
                staffId,
                examinationDate,
                cancellationToken);

            return Ok(new { documentId });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid Initial Assessment structure");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving Initial Assessment");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}







