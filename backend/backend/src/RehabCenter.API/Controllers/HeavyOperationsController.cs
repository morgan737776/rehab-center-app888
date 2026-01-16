using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DotNetCore.CAP;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для тяжелых асинхронных операций
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class HeavyOperationsController : ControllerBase
{
    private readonly ICapPublisher _capPublisher;
    private readonly ILogger<HeavyOperationsController> _logger;

    public HeavyOperationsController(
        ICapPublisher capPublisher,
        ILogger<HeavyOperationsController> logger)
    {
        _capPublisher = capPublisher;
        _logger = logger;
    }

    /// <summary>
    /// Генерация отчета (асинхронная операция)
    /// </summary>
    /// <param name="request">Параметры отчета</param>
    /// <returns>Job ID для отслеживания статуса</returns>
    [HttpPost("reports/generate")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateReport([FromBody] ReportRequest request)
    {
        try
        {
            // Немедленный ответ с JobId
            var jobId = Guid.NewGuid();

            _logger.LogInformation(
                "Report generation requested: JobId={JobId}, Type={ReportType}, RequestedBy={User}",
                jobId,
                request.Type,
                User.Identity?.Name);

            // Запуск в фоне через CAP (Distributed Events)
            await _capPublisher.PublishAsync("report.generate", new
            {
                JobId = jobId,
                Request = request,
                RequestedBy = User.Identity?.Name,
                RequestedAt = DateTime.UtcNow
            });

            return Accepted(new
            {
                jobId,
                statusUrl = $"/api/jobs/{jobId}/status",
                estimatedCompletionTime = DateTime.UtcNow.AddMinutes(2),
                message = "Report generation started"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start report generation");
            return BadRequest(new { error = "Failed to start report generation", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить статус задачи
    /// </summary>
    /// <param name="jobId">ID задачи</param>
    /// <returns>Статус задачи</returns>
    [HttpGet("jobs/{jobId}/status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetJobStatus(Guid jobId)
    {
        // TODO: Реализовать проверку статуса задачи из БД или кеша
        // Пока возвращаем заглушку
        return Ok(new
        {
            jobId,
            status = "processing",
            progress = 0,
            message = "Job is being processed"
        });
    }
}

/// <summary>
/// Запрос на генерацию отчета
/// </summary>
public record ReportRequest(
    string Type,
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    Dictionary<string, object>? Parameters = null
);

