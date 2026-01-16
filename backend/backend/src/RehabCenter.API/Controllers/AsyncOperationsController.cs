using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DotNetCore.CAP;
using Hangfire;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

/// <summary>
/// ✅ ЭТАП 3: Контроллер для асинхронных тяжелых операций
/// Все тяжелые операции возвращают 202 Accepted с JobId для отслеживания статуса
/// </summary>
[ApiController]
[Route("api/async-operations")]
[Authorize]
public class AsyncOperationsController : ControllerBase
{
    private readonly ICapPublisher _capPublisher;
    private readonly ILogger<AsyncOperationsController> _logger;
    private readonly RehabCenterDbContext _context;

    public AsyncOperationsController(
        ICapPublisher capPublisher,
        ILogger<AsyncOperationsController> logger,
        RehabCenterDbContext context)
    {
        _capPublisher = capPublisher;
        _logger = logger;
        _context = context;
    }

    /// <summary>
    /// Экспорт отчета в CSV (асинхронная операция)
    /// </summary>
    [HttpPost("export/csv")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ExportToCsvAsync([FromBody] ExportCsvRequest request)
    {
        var jobId = Guid.NewGuid();
        
        _logger.LogInformation("CSV export requested: JobId={JobId}, Type={ReportType}", 
            jobId, request.ReportType);

        // Публикуем событие через CAP для асинхронной обработки
        await _capPublisher.PublishAsync("report.export.csv", new
        {
            JobId = jobId,
            ReportType = request.ReportType,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            RequestedBy = User.Identity?.Name,
            RequestedAt = DateTime.UtcNow
        });

        return Accepted(new
        {
            jobId,
            statusUrl = $"/api/async-operations/jobs/{jobId}/status",
            estimatedCompletionTime = DateTime.UtcNow.AddMinutes(5),
            message = "CSV export started"
        });
    }

    /// <summary>
    /// Импорт CSV файла (асинхронная операция)
    /// </summary>
    [HttpPost("import/csv")]
    [RequestSizeLimit(50_000_000)] // 50 MB
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> ImportCsvAsync([FromForm] IFormFile file, [FromForm] string importType)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Файл не предоставлен" });

        var jobId = Guid.NewGuid();
        
        // Сохраняем файл временно для обработки в фоне
        var tempPath = Path.Combine(Path.GetTempPath(), $"import_{jobId}_{file.FileName}");
        await using (var stream = new FileStream(tempPath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        _logger.LogInformation("CSV import requested: JobId={JobId}, Type={ImportType}, File={FileName}", 
            jobId, importType, file.FileName);

        // Публикуем событие через CAP для асинхронной обработки
        await _capPublisher.PublishAsync("data.import.csv", new
        {
            JobId = jobId,
            ImportType = importType,
            FilePath = tempPath,
            OriginalFileName = file.FileName,
            RequestedBy = User.Identity?.Name,
            RequestedAt = DateTime.UtcNow
        });

        return Accepted(new
        {
            jobId,
            statusUrl = $"/api/async-operations/jobs/{jobId}/status",
            estimatedCompletionTime = DateTime.UtcNow.AddMinutes(10),
            message = "CSV import started"
        });
    }

    /// <summary>
    /// Подписание документа (асинхронная операция)
    /// </summary>
    [HttpPost("documents/{id}/sign")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> SignDocumentAsync(Guid id, [FromBody] SignDocumentRequest request)
    {
        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var jobId = Guid.NewGuid();

        _logger.LogInformation("Document signing requested: JobId={JobId}, DocumentId={DocumentId}", 
            jobId, id);

        // Публикуем событие через CAP для асинхронной обработки
        await _capPublisher.PublishAsync("document.sign", new
        {
            JobId = jobId,
            DocumentId = id,
            CertificateThumbprint = request.CertificateThumbprint,
            CertificatePassword = request.CertificatePassword,
            Reason = request.Reason,
            Location = request.Location,
            SigningMethod = request.SigningMethod,
            UserId = userId,
            RequestedAt = DateTime.UtcNow
        });

        return Accepted(new
        {
            jobId,
            statusUrl = $"/api/async-operations/jobs/{jobId}/status",
            estimatedCompletionTime = DateTime.UtcNow.AddMinutes(2),
            message = "Document signing started"
        });
    }

    /// <summary>
    /// Синхронизация с ЕГИСЗ (асинхронная операция)
    /// </summary>
    [HttpPost("sync/egisz")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> SyncToEGISZAsync([FromBody] SyncEGISZRequest request)
    {
        var jobId = Guid.NewGuid();

        _logger.LogInformation("EGISZ sync requested: JobId={JobId}, EntityType={EntityType}, EntityId={EntityId}", 
            jobId, request.EntityType, request.EntityId);

        // Используем Hangfire для асинхронной обработки
        BackgroundJob.Enqueue<EGISZSyncJob>(job => 
            job.SyncEntityAsync(request.EntityType, request.EntityId, jobId));

        return Accepted(new
        {
            jobId,
            statusUrl = $"/api/async-operations/jobs/{jobId}/status",
            estimatedCompletionTime = DateTime.UtcNow.AddMinutes(3),
            message = "EGISZ sync started"
        });
    }

    /// <summary>
    /// Получить статус асинхронной операции
    /// </summary>
    [HttpGet("jobs/{jobId}/status")]
    public async Task<IActionResult> GetJobStatus(Guid jobId)
    {
        // TODO: Реализовать проверку статуса из БД или кеша
        // Можно использовать Hangfire API или собственную таблицу JobStatus
        
        return Ok(new
        {
            jobId,
            status = "processing", // pending, processing, completed, failed
            progress = 0,
            message = "Job is being processed",
            createdAt = DateTime.UtcNow.AddMinutes(-1),
            estimatedCompletionTime = DateTime.UtcNow.AddMinutes(2)
        });
    }
}

/// <summary>
/// Запрос на экспорт в CSV
/// </summary>
public record ExportCsvRequest(
    string ReportType,
    DateTime? StartDate = null,
    DateTime? EndDate = null
);

/// <summary>
/// Запрос на подписание документа
/// </summary>
public record SignDocumentRequest(
    string CertificateThumbprint,
    string? CertificatePassword = null,
    string? Reason = null,
    string? Location = null,
    string SigningMethod = "Digital"
);

/// <summary>
/// Запрос на синхронизацию с ЕГИСЗ
/// </summary>
public record SyncEGISZRequest(
    string EntityType,
    Guid EntityId
);

/// <summary>
/// Hangfire Job для синхронизации с ЕГИСЗ
/// </summary>
public class EGISZSyncJob
{
    private readonly IEGISZService _egiszService;
    private readonly ILogger<EGISZSyncJob> _logger;

    public EGISZSyncJob(
        IEGISZService egiszService,
        ILogger<EGISZSyncJob> logger)
    {
        _egiszService = egiszService;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 5, 10, 30 })]
    public async Task SyncEntityAsync(string entityType, Guid entityId, Guid jobId)
    {
        try
        {
            _logger.LogInformation("Starting EGISZ sync: JobId={JobId}, EntityType={EntityType}, EntityId={EntityId}", 
                jobId, entityType, entityId);

            // Реализация синхронизации в зависимости от типа сущности
            // TODO: Реализовать логику синхронизации

            _logger.LogInformation("EGISZ sync completed: JobId={JobId}", jobId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EGISZ sync failed: JobId={JobId}", jobId);
            throw;
        }
    }
}

