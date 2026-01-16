using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для валидации нагрузки реабилитации
/// ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
/// </summary>
[ApiController]
[Route("api/rehab/load-validation")]
[Authorize]
public class RehabLoadValidationController : ControllerBase
{
    private readonly IRehabLoadValidationService _validationService;
    private readonly ILogger<RehabLoadValidationController> _logger;

    public RehabLoadValidationController(
        IRehabLoadValidationService validationService,
        ILogger<RehabLoadValidationController> logger)
    {
        _validationService = validationService;
        _logger = logger;
    }

    /// <summary>
    /// Валидировать дневную нагрузку для пациента
    /// </summary>
    [HttpPost("validate-daily")]
    [ProducesResponseType(typeof(LoadValidationResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ValidateDailyLoad(
        [FromBody] ValidateDailyLoadRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Guid.TryParse(request.PatientId, out var patientId))
                return BadRequest(new { error = "Invalid PatientId format" });

            if (!DateTime.TryParse(request.Date, out var date))
                return BadRequest(new { error = "Invalid Date format" });

            var proposedSessions = request.ProposedSessions.Select(ps => new ProposedRehabSession
            {
                ServiceId = !string.IsNullOrEmpty(ps.ServiceId) ? Guid.Parse(ps.ServiceId) : null,
                ServiceName = ps.ServiceName,
                Type = (RehabSessionType)ps.Type,
                StartTime = DateTime.Parse(ps.StartTime),
                EndTime = DateTime.Parse(ps.EndTime),
            }).ToList();

            var result = await _validationService.ValidateDailyLoadAsync(
                patientId,
                date,
                proposedSessions,
                cancellationToken);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating daily load for patient {PatientId}", request.PatientId);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }
}

/// <summary>
/// Request DTO для валидации дневной нагрузки
/// </summary>
public class ValidateDailyLoadRequest
{
    public string PatientId { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public List<ProposedRehabSessionDto> ProposedSessions { get; set; } = new();
}

/// <summary>
/// DTO для предлагаемой сессии реабилитации
/// </summary>
public class ProposedRehabSessionDto
{
    public string? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public int Type { get; set; }
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
}

