using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.Services;
using System;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для импорта данных из CSV файлов
/// </summary>
[ApiController]
[Route("api/admin/import")]
[Authorize(Policy = "AdminOnly")]
public class ImportController : ControllerBase
{
    private readonly CsvImportService _csvImportService;
    private readonly ILogger<ImportController> _logger;

    public ImportController(
        CsvImportService csvImportService,
        ILogger<ImportController> logger)
    {
        _csvImportService = csvImportService;
        _logger = logger;
    }

    /// <summary>
    /// Проверка доступности endpoint импорта
    /// </summary>
    [HttpGet("non-stationary-children/status")]
    [AllowAnonymous]
    public IActionResult GetImportStatus()
    {
        return Ok(new { 
            message = "Import endpoint is available", 
            method = "POST", 
            path = "/api/admin/import/non-stationary-children",
            singlePath = "/api/admin/import/non-stationary-children/single",
            controller = "ImportController",
            timestamp = DateTime.UtcNow
        });
    }

    /// <summary>
    /// Импортировать одну запись нестационарной реабилитации детей (для ручного ввода по одной)
    /// </summary>
    [HttpPost("non-stationary-children/single")]
    public async Task<IActionResult> ImportSingleNonStationaryChild([FromBody] NonStationaryChildrenCsvRecord record, CancellationToken cancellationToken = default)
    {
        try
        {
            if (record == null)
            {
                return BadRequest(new { message = "Данные записи не предоставлены" });
            }

            if (string.IsNullOrWhiteSpace(record.FullName))
            {
                return BadRequest(new { message = "ФИО обязательно для заполнения" });
            }

            _logger.LogInformation("Импорт одной записи: {FullName}, {ContractNumber}", 
                record.FullName, record.ContractNumber);

            var result = await _csvImportService.ImportSingleRecordAsync(record, cancellationToken);

            if (result.Success)
            {
                return Ok(new
                {
                    message = result.Message,
                    patientId = result.PatientId,
                    patientCreated = result.PatientCreated,
                    contractCreated = result.ContractCreated
                });
            }
            else
            {
                return BadRequest(new
                {
                    message = "Ошибка при импорте записи",
                    error = result.ErrorMessage
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при импорте одной записи");
            return StatusCode(500, new { message = "Ошибка при импорте записи", error = ex.Message });
        }
    }

    /// <summary>
    /// Импортировать данные нестационарной реабилитации детей из CSV файла
    /// </summary>
    [HttpPost("non-stationary-children")]
    [RequestSizeLimit(50_000_000)] // 50 MB
    public async Task<IActionResult> ImportNonStationaryChildren([FromForm] IFormFile file, CancellationToken cancellationToken = default)
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "Файл не предоставлен или пуст" });
            }

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "Файл должен быть в формате CSV" });
            }

            _logger.LogInformation("Начало импорта файла: {FileName}, размер: {Size} байт", 
                file.FileName, file.Length);

            using var stream = file.OpenReadStream();
            var result = await _csvImportService.ImportNonStationaryChildrenDataAsync(stream, cancellationToken);

            _logger.LogInformation(
                "Импорт завершен. Обработано: {Processed}, Пациентов: {PatientsCreated}, " +
                "Договоров: {ContractsCreated}, Ошибок: {Errors}, Пропущено: {Skipped}",
                result.Processed, result.PatientsCreated, result.ContractsCreated, 
                result.Errors, result.Skipped);

            return Ok(new
            {
                message = "Импорт завершен",
                result.Processed,
                result.PatientsCreated,
                result.ContractsCreated,
                result.Errors,
                result.Skipped,
                result.ErrorDetails
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при импорте CSV файла");
            return StatusCode(500, new { message = "Ошибка при импорте файла", error = ex.Message });
        }
    }
}


