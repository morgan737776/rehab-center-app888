using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Entities;
using Hangfire; // Для BackgroundJob
using RehabCenter.API.Services; // Для EMKSyncJob

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/visit-reports")]
[Authorize]
public class VisitReportsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<VisitReportsController> _logger;

    public VisitReportsController(
        RehabCenterDbContext context,
        IWebHostEnvironment environment,
        ILogger<VisitReportsController> logger)
    {
        _context = context;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet("visit/{visitId}")]
    public async Task<IActionResult> GetReportByVisit(Guid visitId)
    {
        var report = await _context.VisitReports
            .Where(r => r.VisitId == visitId && !r.IsDeleted)
            .Include(r => r.MediaFiles)
            .FirstOrDefaultAsync();

        if (report == null)
            return NotFound();

        var result = new
        {
            report.Id,
            report.VisitId,
            report.ReportText,
            report.ReportDate,
            report.StaffSignatureDate,
            report.PatientSignatureDate,
            report.Recommendations,
            report.SyncedToEMK,
            report.SyncedToEMKDate,
            report.EMKSyncError,
            report.DataProtectionCompliant,
            report.ConsentDate,
            HasStaffSignature = !string.IsNullOrEmpty(report.StaffSignature),
            HasPatientSignature = !string.IsNullOrEmpty(report.PatientSignature),
            MediaFiles = report.MediaFiles.Select(m => new
            {
                m.Id,
                m.Type,
                m.FileName,
                FilePath = $"/api/visit-reports/media/{m.Id}/file",
                ThumbnailPath = !string.IsNullOrEmpty(m.ThumbnailPath) ? $"/api/visit-reports/media/{m.Id}/thumbnail" : null,
                m.FileSizeBytes,
                m.MimeType,
                m.CapturedAt,
                m.Latitude,
                m.Longitude,
                m.Description,
                m.ContainsPersonalData,
                m.PatientConsentGiven
            })
        };

        return Ok(result);
    }

    [HttpPost("visit/{visitId}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> CreateReport(Guid visitId, [FromBody] CreateVisitReportDto dto)
    {
        var visit = await _context.MobileVisits
            .Include(v => v.Patient)
            .FirstOrDefaultAsync(v => v.Id == visitId && !v.IsDeleted);

        if (visit == null)
            return NotFound(new { message = "Визит не найден" });

        // Проверяем, нет ли уже отчета для этого визита
        var existingReport = await _context.VisitReports
            .FirstOrDefaultAsync(r => r.VisitId == visitId && !r.IsDeleted);

        if (existingReport != null)
            return BadRequest(new { message = "Отчет для этого визита уже существует" });

        var report = new VisitReport
        {
            VisitId = visitId,
            ReportText = dto.ReportText,
            ReportDate = DateTime.UtcNow,
            Recommendations = dto.Recommendations,
            ProcedureResults = dto.ProcedureResults != null 
                ? System.Text.Json.JsonSerializer.Serialize(dto.ProcedureResults) 
                : null,
            DataProtectionCompliant = dto.DataProtectionCompliant ?? true,
            ConsentDate = dto.ConsentDate ?? DateTime.UtcNow
        };

        _context.VisitReports.Add(report);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetReportByVisit), new { visitId }, new
        {
            report.Id,
            report.VisitId,
            report.ReportDate
        });
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> UpdateReport(Guid id, [FromBody] UpdateVisitReportDto dto)
    {
        var report = await _context.VisitReports
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        if (report == null)
            return NotFound();

        if (!string.IsNullOrEmpty(dto.ReportText))
            report.ReportText = dto.ReportText;

        if (dto.Recommendations != null)
            report.Recommendations = dto.Recommendations;

        if (dto.ProcedureResults != null)
            report.ProcedureResults = System.Text.Json.JsonSerializer.Serialize(dto.ProcedureResults);

        await _context.SaveChangesAsync();

        return Ok(new { message = "Отчет обновлен", ReportId = id });
    }

    [HttpPost("{id}/signature/staff")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> AddStaffSignature(Guid id, [FromBody] AddSignatureDto dto)
    {
        var report = await _context.VisitReports
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        if (report == null)
            return NotFound();

        report.StaffSignature = dto.Signature; // Base64 изображение
        report.StaffSignatureDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Подпись сотрудника добавлена" });
    }

    [HttpPost("{id}/signature/patient")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> AddPatientSignature(Guid id, [FromBody] AddSignatureDto dto)
    {
        var report = await _context.VisitReports
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        if (report == null)
            return NotFound();

        report.PatientSignature = dto.Signature; // Base64 изображение
        report.PatientSignatureDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Подпись пациента добавлена" });
    }

    [HttpPost("{id}/sync-emk")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> SyncToEMK(Guid id)
    {
        var report = await _context.VisitReports
            .Include(r => r.Visit)
                .ThenInclude(v => v!.Patient)
            .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        if (report == null)
            return NotFound();

        // ✅ ЭТАП 3: Асинхронная синхронизация через Hangfire
        var jobId = Guid.NewGuid();
        
        try
        {
            // Помечаем как в процессе синхронизации
            report.SyncedToEMK = false;
            report.EMKSyncError = null;
            await _context.SaveChangesAsync();

            // Ставим задачу в Hangfire для асинхронной обработки
            BackgroundJob.Enqueue<RehabCenter.API.Services.EMKSyncJob>(job => 
                job.SyncVisitReportAsync(id, jobId));

            _logger.LogInformation("Visit report sync to EMK queued: ReportId={ReportId}, JobId={JobId}", 
                id, jobId);

            return Accepted(new 
            { 
                jobId,
                statusUrl = $"/api/async-operations/jobs/{jobId}/status",
                message = "Синхронизация с ЭМК запущена",
                estimatedCompletionTime = DateTime.UtcNow.AddMinutes(2)
            });
        }
        catch (Exception ex)
        {
            report.EMKSyncError = ex.Message;
            await _context.SaveChangesAsync();

            _logger.LogError(ex, "Ошибка при запуске синхронизации отчета с ЭМК");
            return StatusCode(500, new { message = "Ошибка при запуске синхронизации с ЭМК", error = ex.Message });
        }
    }

    [HttpPost("visit/{visitId}/media")]
    [Authorize(Policy = "RegistrarOrAbove")]
    [RequestSizeLimit(100_000_000)] // 100 MB
    public async Task<IActionResult> UploadMedia(Guid visitId, IFormFile file, [FromForm] string? description)
    {
        var visit = await _context.MobileVisits
            .FirstOrDefaultAsync(v => v.Id == visitId && !v.IsDeleted);

        if (visit == null)
            return NotFound(new { message = "Визит не найден" });

        // Получаем или создаем отчет
        var report = await _context.VisitReports
            .FirstOrDefaultAsync(r => r.VisitId == visitId && !r.IsDeleted);

        if (report == null)
        {
            report = new VisitReport
            {
                VisitId = visitId,
                ReportText = string.Empty,
                ReportDate = DateTime.UtcNow
            };
            _context.VisitReports.Add(report);
            await _context.SaveChangesAsync();
        }

        // Сохраняем файл
        var uploadsPath = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, "uploads", "visit-reports");
        Directory.CreateDirectory(uploadsPath);

        var fileName = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}";
        var filePath = Path.Combine(uploadsPath, fileName);

        // Оптимизация: используем буферизацию для больших файлов
        const int bufferSize = 81920; // 80KB буфер для оптимизации I/O
        using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true))
        {
            await file.CopyToAsync(stream, CancellationToken.None);
        }

        // Определяем тип медиа
        var mediaType = MediaType.Document;
        var mimeType = file.ContentType;
        if (mimeType.StartsWith("image/"))
            mediaType = MediaType.Photo;
        else if (mimeType.StartsWith("video/"))
            mediaType = MediaType.Video;
        else if (mimeType.StartsWith("audio/"))
            mediaType = MediaType.Audio;

        var reportMedia = new ReportMedia
        {
            ReportId = report.Id,
            Type = mediaType,
            FileName = file.FileName,
            FilePath = filePath,
            FileSizeBytes = file.Length,
            MimeType = mimeType,
            CapturedAt = DateTime.UtcNow,
            Description = description,
            ContainsPersonalData = true, // По умолчанию считаем, что может содержать ПД
            PatientConsentGiven = true // TODO: Проверить согласие пациента
        };

        _context.ReportMedia.Add(reportMedia);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetReportByVisit), new { visitId }, new
        {
            reportMedia.Id,
            reportMedia.FileName,
            FilePath = $"/api/visit-reports/media/{reportMedia.Id}/file"
        });
    }
}

public class CreateVisitReportDto
{
    public string ReportText { get; set; } = string.Empty;
    public string? Recommendations { get; set; }
    public object? ProcedureResults { get; set; }
    public bool? DataProtectionCompliant { get; set; }
    public DateTime? ConsentDate { get; set; }
}

public class UpdateVisitReportDto
{
    public string? ReportText { get; set; }
    public string? Recommendations { get; set; }
    public object? ProcedureResults { get; set; }
}

public class AddSignatureDto
{
    public string Signature { get; set; } = string.Empty; // Base64 изображение
}

