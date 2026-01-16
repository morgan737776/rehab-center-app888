using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для создания умных тестовых данных
/// V3.0: Enterprise-level test data generation
/// </summary>
[ApiController]
[Route("api/dev/[controller]")]
[Authorize(Roles = "Admin")] // Только для администраторов
public class SmartDataSeederController : ControllerBase
{
    private readonly SmartDataSeeder _seeder;
    private readonly ILogger<SmartDataSeederController> _logger;

    public SmartDataSeederController(
        SmartDataSeeder seeder,
        ILogger<SmartDataSeederController> logger)
    {
        _seeder = seeder;
        _logger = logger;
    }

    /// <summary>
    /// Создать все тестовые сценарии
    /// </summary>
    [HttpPost("seed-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SeedAllScenarios(CancellationToken cancellationToken)
    {
        try
        {
            await _seeder.SeedAllScenariosAsync(cancellationToken);
            return Ok(new { message = "Все тестовые сценарии успешно созданы" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании тестовых данных");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Создать сценарий А: Конфликт лекарств
    /// </summary>
    [HttpPost("scenario-a-drug-conflict")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SeedDrugConflictScenario(CancellationToken cancellationToken)
    {
        try
        {
            await _seeder.SeedDrugConflictScenarioAsync(cancellationToken);
            return Ok(new { message = "Сценарий А (Конфликт лекарств) создан" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании сценария А");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Создать сценарий Б: Блокировка отмены
    /// </summary>
    [HttpPost("scenario-b-cancellation-block")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SeedCancellationBlockScenario(CancellationToken cancellationToken)
    {
        try
        {
            await _seeder.SeedCancellationBlockScenarioAsync(cancellationToken);
            return Ok(new { message = "Сценарий Б (Блокировка отмены) создан" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании сценария Б");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Создать сценарий В: Fuzzy Matching
    /// </summary>
    [HttpPost("scenario-c-fuzzy-matching")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> SeedFuzzyMatchingScenario(CancellationToken cancellationToken)
    {
        try
        {
            await _seeder.SeedFuzzyMatchingScenarioAsync(cancellationToken);
            return Ok(new { message = "Сценарий В (Fuzzy Matching) создан" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании сценария В");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}







