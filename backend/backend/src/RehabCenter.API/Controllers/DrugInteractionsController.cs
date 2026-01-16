using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Application.DTOs.Clinical;
using DrugInteractionCheckResult = RehabCenter.Application.DTOs.Clinical.DrugInteractionCheckResultDto;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с проверкой лекарственных взаимодействий (DDI)
/// </summary>
[ApiController]
[Route("api/clinical/drug-interactions")]
[Authorize]
public class DrugInteractionsController : ControllerBase
{
    private readonly IDrugInteractionService _drugInteractionService;
    private readonly ILogger<DrugInteractionsController> _logger;

    public DrugInteractionsController(
        IDrugInteractionService drugInteractionService,
        ILogger<DrugInteractionsController> logger)
    {
        _drugInteractionService = drugInteractionService;
        _logger = logger;
    }

    /// <summary>
    /// Проверить взаимодействия между списком лекарств
    /// </summary>
    [HttpPost("check")]
    [ProducesResponseType(typeof(List<DrugInteractionCheckResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CheckInteractions(
        [FromBody] CheckInteractionsRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (request.MedicationIds == null || request.MedicationIds.Count < 2)
            {
                return BadRequest(new { error = "Необходимо указать минимум 2 лекарства для проверки взаимодействий" });
            }

            var results = await _drugInteractionService.CheckMultipleDrugsInteractionsAsync(
                request.MedicationIds,
                cancellationToken);

            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке взаимодействий лекарств");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Проверить взаимодействия при создании нового назначения
    /// Включает проверку с активными назначениями пациента
    /// </summary>
    [HttpPost("check-for-new-order")]
    [ProducesResponseType(typeof(List<DrugInteractionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CheckInteractionsForNewOrder(
        [FromBody] CheckInteractionsForNewOrderRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!request.DrugId.HasValue)
            {
                return BadRequest(new { error = "Необходимо указать лекарство для проверки" });
            }

            if (string.IsNullOrEmpty(request.EncounterId))
            {
                return BadRequest(new { error = "Необходимо указать случай обслуживания (encounterId)" });
            }

            var results = await _drugInteractionService.CheckInteractionsForNewOrderAsync(
                request.DrugId.Value,
                Guid.Parse(request.EncounterId),
                !string.IsNullOrEmpty(request.PatientId) ? Guid.Parse(request.PatientId) : Guid.Empty,
                cancellationToken);

            return Ok(results);
        }
        catch (FormatException ex)
        {
            _logger.LogWarning(ex, "Неверный формат GUID");
            return BadRequest(new { error = "Неверный формат идентификатора" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке взаимодействий для нового назначения");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить все взаимодействия для лекарства
    /// </summary>
    [HttpGet("drug/{drugId}")]
    [ProducesResponseType(typeof(List<DrugInteractionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetDrugInteractions(
        [FromRoute] string drugId,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!Guid.TryParse(drugId, out var drugGuid))
            {
                return BadRequest(new { error = "Неверный формат идентификатора лекарства" });
            }

            var results = await _drugInteractionService.GetDrugInteractionsAsync(drugGuid, cancellationToken);

            return Ok(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении взаимодействий для лекарства {DrugId}", drugId);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}

/// <summary>
/// Запрос на проверку взаимодействий лекарств
/// </summary>
public class CheckInteractionsRequest
{
    public List<Guid> MedicationIds { get; set; } = new();
    public Guid? PatientId { get; set; }
}

/// <summary>
/// Запрос на проверку взаимодействий для нового назначения
/// </summary>
public class CheckInteractionsForNewOrderRequest
{
    public Guid? DrugId { get; set; }
    public string EncounterId { get; set; } = string.Empty;
    public string? PatientId { get; set; }
}

