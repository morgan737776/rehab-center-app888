using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления резервным копированием базы данных
/// </summary>
[ApiController]
[Route("api/admin/backups")]
[Authorize(Policy = "AdminOnly")]
public class BackupController : ControllerBase
{
    private readonly IBackupService _backupService;
    private readonly ILogger<BackupController> _logger;

    public BackupController(IBackupService backupService, ILogger<BackupController> logger)
    {
        _backupService = backupService;
        _logger = logger;
    }

    /// <summary>
    /// Получить список всех резервных копий
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetBackups(CancellationToken cancellationToken = default)
    {
        try
        {
            var backups = await _backupService.GetBackupsAsync(cancellationToken);
            return Ok(backups);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting backups");
            return StatusCode(500, new { message = "Ошибка при получении списка резервных копий", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить информацию о конкретной резервной копии
    /// </summary>
    [HttpGet("{fileName}")]
    public async Task<IActionResult> GetBackupInfo(string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            var backup = await _backupService.GetBackupInfoAsync(fileName, cancellationToken);
            if (backup == null)
                return NotFound(new { message = "Резервная копия не найдена" });

            return Ok(backup);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting backup info");
            return StatusCode(500, new { message = "Ошибка при получении информации о резервной копии", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать новую резервную копию
    /// </summary>
    /// <remarks>
    /// Время выполнения: до 30 минут для больших баз данных
    /// </remarks>
    [HttpPost]
    public async Task<IActionResult> CreateBackup([FromBody] CreateBackupDto? dto = null, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Creating backup requested (Description: {Description})", dto?.Description);
            var backup = await _backupService.CreateBackupAsync(dto?.Description, cancellationToken);
            _logger.LogInformation("Backup created successfully: {FileName}", backup.FileName);
            return Ok(backup);
        }
        catch (TimeoutException ex)
        {
            _logger.LogError(ex, "Backup creation timed out");
            return StatusCode(504, new { message = "Создание резервной копии заняло слишком много времени (>30 минут). База данных может быть слишком большой или соединение медленное.", error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating backup");
            return StatusCode(500, new { message = "Ошибка при создании резервной копии", error = ex.Message });
        }
    }

    /// <summary>
    /// Восстановить базу данных из резервной копии
    /// </summary>
    [HttpPost("{fileName}/restore")]
    public async Task<IActionResult> RestoreBackup(string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _backupService.RestoreBackupAsync(fileName, cancellationToken);
            if (!result)
                return BadRequest(new { message = "Не удалось восстановить базу данных" });

            return Ok(new { message = "База данных успешно восстановлена" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error restoring backup");
            return StatusCode(500, new { message = "Ошибка при восстановлении базы данных", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить резервную копию
    /// </summary>
    [HttpDelete("{fileName}")]
    public async Task<IActionResult> DeleteBackup(string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await _backupService.DeleteBackupAsync(fileName, cancellationToken);
            if (!result)
                return NotFound(new { message = "Резервная копия не найдена" });

            return Ok(new { message = "Резервная копия успешно удалена" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting backup");
            return StatusCode(500, new { message = "Ошибка при удалении резервной копии", error = ex.Message });
        }
    }

    /// <summary>
    /// Скачать резервную копию
    /// </summary>
    [HttpGet("{fileName}/download")]
    public async Task<IActionResult> DownloadBackup(string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            var stream = await _backupService.DownloadBackupAsync(fileName, cancellationToken);
            if (stream == null)
                return NotFound(new { message = "Резервная копия не найдена" });

            var contentType = fileName.EndsWith(".gz") 
                ? "application/gzip" 
                : "application/sql";

            return File(stream, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading backup");
            return StatusCode(500, new { message = "Ошибка при скачивании резервной копии", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить настройки автоматического резервного копирования
    /// </summary>
    [HttpGet("settings")]
    public async Task<IActionResult> GetBackupSettings(CancellationToken cancellationToken = default)
    {
        try
        {
            var settings = await _backupService.GetBackupSettingsAsync(cancellationToken);
            return Ok(settings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting backup settings");
            return StatusCode(500, new { message = "Ошибка при получении настроек", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить настройки автоматического резервного копирования
    /// </summary>
    [HttpPut("settings")]
    public async Task<IActionResult> UpdateBackupSettings([FromBody] BackupSettings settings, CancellationToken cancellationToken = default)
    {
        try
        {
            await _backupService.UpdateBackupSettingsAsync(settings, cancellationToken);
            return Ok(new { message = "Настройки успешно обновлены" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating backup settings");
            return StatusCode(500, new { message = "Ошибка при обновлении настроек", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить статистику резервного копирования
    /// </summary>
    [HttpGet("statistics")]
    public async Task<IActionResult> GetBackupStatistics(CancellationToken cancellationToken = default)
    {
        try
        {
            var statistics = await _backupService.GetBackupStatisticsAsync(cancellationToken);
            return Ok(statistics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting backup statistics");
            return StatusCode(500, new { message = "Ошибка при получении статистики", error = ex.Message });
        }
    }
}

public class CreateBackupDto
{
    public string? Description { get; set; }
}

