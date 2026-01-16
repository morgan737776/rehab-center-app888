using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для загрузки файлов (для умных осмотров и других целей)
/// </summary>
[ApiController]
[Route("api/files")]
[Authorize]
public class FileUploadController : ControllerBase
{
    private readonly IFileStorageService _fileStorageService;
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<FileUploadController> _logger;

    public FileUploadController(
        IFileStorageService fileStorageService,
        RehabCenterDbContext context,
        ILogger<FileUploadController> logger)
    {
        _fileStorageService = fileStorageService;
        _context = context;
        _logger = logger;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Пользователь не авторизован");
        return userId;
    }

    /// <summary>
    /// Загрузить файл
    /// </summary>
    /// <param name="file">Файл для загрузки</param>
    /// <param name="category">Категория файла (опционально: Рентген, ЭКГ, Фото, Документ и т.д.)</param>
    /// <param name="description">Описание файла (опционально)</param>
    /// <returns>ID файла и URL для использования в DocumentAttachment</returns>
    [HttpPost("upload")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> UploadFile(
        [FromForm] IFormFile file,
        [FromForm] string? category = null,
        [FromForm] string? description = null)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Файл не предоставлен" });

        // Максимальный размер файла: 50MB
        const long maxFileSize = 50 * 1024 * 1024;
        if (file.Length > maxFileSize)
            return BadRequest(new { message = "Размер файла превышает 50 МБ" });

        try
        {
            var userId = GetCurrentUserId();
            
            // Получаем StaffId для пользователя
            var staff = await _context.Staff
                .FirstOrDefaultAsync(s => s.UserId == userId);
            
            if (staff == null)
                return BadRequest(new { message = "Пользователь не связан с персоналом" });

            // Генерируем уникальное имя файла
            var fileExtension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{fileExtension}";
            var originalFileName = file.FileName;

            // Определяем папку для хранения (clinical/attachments для умных осмотров)
            var folder = "clinical/attachments";

            // Сохраняем файл через FileStorageService
            var storagePath = await _fileStorageService.SaveFileAsync(
                file.OpenReadStream(),
                fileName,
                folder,
                CancellationToken.None);

            // Получаем URL файла
            var fileUrl = _fileStorageService.GetFileUrl(storagePath);

            // Создаем запись DocumentAttachment (пока без связи с документом)
            // Связь будет установлена при создании документа
            var attachment = new DocumentAttachment
            {
                FileName = fileName,
                OriginalFileName = originalFileName,
                FileType = file.ContentType ?? "application/octet-stream",
                FileSize = file.Length,
                StoragePath = storagePath,
                Description = description,
                Category = category,
                UploadedByStaffId = staff.Id,
                UploadedAt = DateTime.UtcNow
            };

            _context.DocumentAttachments.Add(attachment);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Файл загружен: {FileName}, ID: {AttachmentId}, Размер: {FileSize} байт", 
                originalFileName, attachment.Id, file.Length);

            return Ok(new
            {
                id = attachment.Id,
                fileName = originalFileName,
                fileSize = file.Length,
                mimeType = file.ContentType,
                fileUrl = fileUrl,
                storagePath = storagePath,
                category = category,
                description = description
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при загрузке файла {FileName}", file.FileName);
            return StatusCode(500, new { message = "Ошибка при загрузке файла", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить файл по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetFile(Guid id)
    {
        try
        {
            var attachment = await _context.DocumentAttachments
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

            if (attachment == null)
                return NotFound(new { message = "Файл не найден" });

            var fileStream = await _fileStorageService.GetFileAsync(attachment.StoragePath);

            return File(fileStream, attachment.FileType, attachment.OriginalFileName);
        }
        catch (FileNotFoundException)
        {
            return NotFound(new { message = "Файл не найден в хранилище" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении файла {FileId}", id);
            return StatusCode(500, new { message = "Ошибка при получении файла", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить файл
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> DeleteFile(Guid id)
    {
        try
        {
            var attachment = await _context.DocumentAttachments
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

            if (attachment == null)
                return NotFound(new { message = "Файл не найден" });

            // Проверяем, не используется ли файл в документе
            if (attachment.ClinicalDocumentId != Guid.Empty)
            {
                var document = await _context.ClinicalDocuments
                    .FirstOrDefaultAsync(d => d.Id == attachment.ClinicalDocumentId && !d.IsDeleted);
                
                if (document != null)
                {
                    return BadRequest(new { message = "Невозможно удалить файл, так как он прикреплен к документу" });
                }
            }

            // Удаляем файл из хранилища
            await _fileStorageService.DeleteFileAsync(attachment.StoragePath);

            // Помечаем как удаленный (мягкое удаление)
            attachment.IsDeleted = true;
            attachment.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Файл удален: {FileName}, ID: {AttachmentId}", 
                attachment.OriginalFileName, attachment.Id);

            return Ok(new { message = "Файл успешно удален" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении файла {FileId}", id);
            return StatusCode(500, new { message = "Ошибка при удалении файла", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить информацию о файле
    /// </summary>
    [HttpGet("{id}/info")]
    public async Task<IActionResult> GetFileInfo(Guid id)
    {
        try
        {
            var attachment = await _context.DocumentAttachments
                .Include(a => a.ClinicalDocument)
                .Include(a => a.Staff)
                .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

            if (attachment == null)
                return NotFound(new { message = "Файл не найден" });

            return Ok(new
            {
                id = attachment.Id,
                fileName = attachment.OriginalFileName,
                fileSize = attachment.FileSize,
                mimeType = attachment.FileType,
                category = attachment.Category,
                description = attachment.Description,
                uploadedAt = attachment.UploadedAt,
                uploadedBy = attachment.Staff != null ? new
                {
                    id = attachment.Staff.Id,
                    name = $"{attachment.Staff.LastName} {attachment.Staff.FirstName} {attachment.Staff.MiddleName ?? ""}".Trim()
                } : null,
                clinicalDocumentId = attachment.ClinicalDocumentId,
                fileUrl = _fileStorageService.GetFileUrl(attachment.StoragePath)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении информации о файле {FileId}", id);
            return StatusCode(500, new { message = "Ошибка при получении информации о файле", error = ex.Message });
        }
    }
}

