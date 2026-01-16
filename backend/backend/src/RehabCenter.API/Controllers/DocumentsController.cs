using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DocumentsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        RehabCenterDbContext context,
        IWebHostEnvironment environment,
        ILogger<DocumentsController> logger)
    {
        _context = context;
        _environment = environment;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? staffId,
        [FromQuery] string? category,
        [FromQuery] string? tags)
    {
        var query = _context.Documents
            .Where(d => !d.IsDeleted)
            .AsQueryable();

        if (patientId.HasValue)
            query = query.Where(d => d.PatientId == patientId.Value);

        if (staffId.HasValue)
            query = query.Where(d => d.StaffId == staffId.Value);

        if (!string.IsNullOrEmpty(category))
            query = query.Where(d => d.Category == category);

        if (!string.IsNullOrEmpty(tags))
        {
            var tagList = tags.Split(',', StringSplitOptions.RemoveEmptyEntries);
            query = query.Where(d => tagList.Any(tag => d.Tags != null && d.Tags.Contains(tag)));
        }

        var documents = await query
            .Include(d => d.Patient)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        var result = documents.Select(d => new
        {
            d.Id,
            d.FileName,
            d.OriginalFileName,
            d.MimeType,
            d.FileSizeBytes,
            d.Version,
            d.Category,
            d.Tags,
            d.Description,
            PatientId = d.PatientId,
            PatientName = d.Patient != null ? $"{d.Patient.LastName} {d.Patient.FirstName}" : null,
            d.CreatedAt,
            FileSizeKB = Math.Round(d.FileSizeBytes / 1024.0, 2)
        });

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var document = await _context.Documents
            .Include(d => d.Patient)
            .Include(d => d.PreviousVersion)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

        if (document == null)
            return NotFound();

        var result = new
        {
            document.Id,
            document.FileName,
            document.OriginalFileName,
            document.FilePath,
            document.MimeType,
            document.FileSizeBytes,
            document.Version,
            document.Category,
            document.Tags,
            document.Description,
            PatientId = document.PatientId,
            PatientName = document.Patient != null ? $"{document.Patient.LastName} {document.Patient.FirstName}" : null,
            document.CreatedAt,
            PreviousVersionId = document.PreviousVersionId,
            HasNewerVersions = await _context.Documents
                .AnyAsync(d => d.PreviousVersionId == id && !d.IsDeleted)
        };

        return Ok(result);
    }

    [HttpPost("upload")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromForm] UploadDocumentDto dto)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Файл не предоставлен" });

        if (file.Length > 50 * 1024 * 1024) // 50MB limit
            return BadRequest(new { message = "Размер файла превышает 50 МБ" });

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        try
        {
            var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads", "documents");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileExtension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            // Оптимизация: используем буферизацию для больших файлов
            const int bufferSize = 81920; // 80KB буфер для оптимизации I/O
            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true))
            {
                await file.CopyToAsync(stream, CancellationToken.None);
            }

            // Проверяем наличие предыдущей версии
            int version = 1;
            Guid? previousVersionId = null;

            if (dto.PreviousVersionId.HasValue)
            {
                var previousDoc = await _context.Documents.FindAsync(dto.PreviousVersionId.Value);
                if (previousDoc != null && !previousDoc.IsDeleted)
                {
                    version = previousDoc.Version + 1;
                    previousVersionId = previousDoc.Id;
                }
            }

            var document = new Document
            {
                FileName = fileName,
                OriginalFileName = file.FileName,
                FilePath = filePath,
                MimeType = file.ContentType,
                FileSizeBytes = file.Length,
                Version = version,
                PreviousVersionId = previousVersionId,
                Category = dto.Category ?? "Другое",
                Tags = dto.Tags,
                Description = dto.Description,
                PatientId = dto.PatientId,
                StaffId = dto.StaffId,
                ProcedureLogId = dto.ProcedureLogId,
                ProcedureConclusionId = dto.ProcedureConclusionId,
                UploadedByUserId = userId
            };

            _context.Documents.Add(document);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при загрузке файла");
            return StatusCode(500, new { message = "Ошибка при загрузке файла" });
        }
    }

    [HttpGet("{id}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var document = await _context.Documents
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

        if (document == null)
            return NotFound();

        if (!System.IO.File.Exists(document.FilePath))
            return NotFound(new { message = "Файл не найден на сервере" });

        var fileBytes = await System.IO.File.ReadAllBytesAsync(document.FilePath);
        return File(fileBytes, document.MimeType, document.OriginalFileName);
    }

    [HttpGet("{id}/versions")]
    public async Task<IActionResult> GetVersions(Guid id)
    {
        var currentDoc = await _context.Documents.FindAsync(id);
        if (currentDoc == null || currentDoc.IsDeleted)
            return NotFound();

        // Находим все версии документа (предыдущие и последующие)
        var versions = new List<Document>();
        var doc = currentDoc;

        // Идем назад по версиям
        while (doc.PreviousVersionId.HasValue)
        {
            doc = await _context.Documents.FindAsync(doc.PreviousVersionId.Value);
            if (doc == null || doc.IsDeleted) break;
            versions.Insert(0, doc);
        }

        versions.Add(currentDoc);

        // Идем вперед по версиям
        var nextVersions = await _context.Documents
            .Where(d => d.PreviousVersionId == id && !d.IsDeleted)
            .OrderBy(d => d.Version)
            .ToListAsync();

        versions.AddRange(nextVersions);

        var result = versions.Select(v => new
        {
            v.Id,
            v.Version,
            v.OriginalFileName,
            v.FileSizeBytes,
            v.CreatedAt,
            IsCurrent = v.Id == id
        });

        return Ok(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var document = await _context.Documents.FindAsync(id);
        if (document == null || document.IsDeleted)
            return NotFound();

        document.IsDeleted = true;
        document.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}

public class UploadDocumentDto
{
    public Guid? PatientId { get; set; }
    public Guid? StaffId { get; set; }
    public Guid? ProcedureLogId { get; set; }
    public Guid? ProcedureConclusionId { get; set; }
    public Guid? PreviousVersionId { get; set; }
    public string? Category { get; set; }
    public string? Tags { get; set; }
    public string? Description { get; set; }
}


