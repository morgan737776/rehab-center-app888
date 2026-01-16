using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления согласиями пациентов (МОДУЛЬ 5)
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientConsentsController : ControllerBase
{
    private readonly IPatientConsentService _consentService;
    private readonly ILogger<PatientConsentsController> _logger;

    public PatientConsentsController(
        IPatientConsentService consentService,
        ILogger<PatientConsentsController> logger)
    {
        _consentService = consentService;
        _logger = logger;
    }

    /// <summary>
    /// Проверить наличие согласия для действия
    /// </summary>
    [HttpGet("check")]
    [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckConsent(
        [FromQuery] Guid patientId,
        [FromQuery] string consentType,
        [FromQuery] string scope,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var hasConsent = await _consentService.HasConsentAsync(
                patientId,
                consentType,
                scope,
                cancellationToken);

            return Ok(new { hasConsent, patientId, consentType, scope });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке согласия");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Получить все активные согласия пациента
    /// </summary>
    [HttpGet("patient/{patientId}")]
    [ProducesResponseType(typeof(List<PatientConsent>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPatientConsents(
        [FromRoute] Guid patientId,
        [FromQuery] string? consentType = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var consents = await _consentService.GetActiveConsentsAsync(
                patientId,
                consentType,
                cancellationToken);

            return Ok(consents);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении согласий пациента {PatientId}", patientId);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Создать согласие пациента
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(PatientConsent), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateConsent(
        [FromBody] CreateConsentRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var userAgent = HttpContext.Request.Headers["User-Agent"].ToString();

            var consent = await _consentService.CreateConsentAsync(
                request.PatientId,
                request.ConsentType,
                request.Scope,
                request.ExpiresAt,
                request.ConsentMethod,
                ipAddress,
                userAgent,
                request.DigitalSignature,
                request.ConsentDocumentVersion,
                cancellationToken);

            _logger.LogInformation(
                "Создано согласие: PatientId={PatientId}, ConsentType={ConsentType}, ConsentId={ConsentId}",
                request.PatientId, request.ConsentType, consent.Id);

            return CreatedAtAction(
                nameof(GetConsent),
                new { consentId = consent.Id },
                consent);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании согласия");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Получить согласие по ID
    /// </summary>
    [HttpGet("{consentId}")]
    [ProducesResponseType(typeof(PatientConsent), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConsent(
        [FromRoute] Guid consentId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var consent = await _consentService.GetConsentByIdAsync(consentId, cancellationToken);
            if (consent == null)
                return NotFound(new { error = "Согласие не найдено" });

            return Ok(consent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении согласия {ConsentId}", consentId);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Отозвать согласие
    /// </summary>
    [HttpPost("{consentId}/revoke")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeConsent(
        [FromRoute] Guid consentId,
        [FromBody] RevokeConsentRequest? request = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var success = await _consentService.RevokeConsentAsync(
                consentId,
                request?.Reason,
                cancellationToken);

            if (!success)
                return NotFound(new { error = "Согласие не найдено или уже отозвано" });

            _logger.LogInformation("Согласие отозвано: ConsentId={ConsentId}", consentId);

            return Ok(new { message = "Согласие успешно отозвано", consentId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отзыве согласия {ConsentId}", consentId);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }
}

/// <summary>
/// Запрос на создание согласия
/// </summary>
public class CreateConsentRequest
{
    public Guid PatientId { get; set; }
    public string ConsentType { get; set; } = string.Empty;
    public Dictionary<string, object> Scope { get; set; } = new();
    public DateTime? ExpiresAt { get; set; }
    public string? ConsentMethod { get; set; }
    public string? DigitalSignature { get; set; }
    public string? ConsentDocumentVersion { get; set; }
}

/// <summary>
/// Запрос на отзыв согласия
/// </summary>
public class RevokeConsentRequest
{
    public string? Reason { get; set; }
}





