using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для Master Data Management (MDM) - дедупликация пациентов
/// МОДУЛЬ 3
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MDMController : ControllerBase
{
    private readonly IPatientDeduplicationService _deduplicationService;
    private readonly ILogger<MDMController> _logger;

    public MDMController(
        IPatientDeduplicationService deduplicationService,
        ILogger<MDMController> logger)
    {
        _deduplicationService = deduplicationService;
        _logger = logger;
    }

    /// <summary>
    /// Найти потенциальные дубликаты пациента
    /// </summary>
    /// <param name="lastName">Фамилия</param>
    /// <param name="firstName">Имя</param>
    /// <param name="middleName">Отчество (опционально)</param>
    /// <param name="dateOfBirth">Дата рождения (опционально)</param>
    /// <param name="snils">СНИЛС (опционально)</param>
    /// <param name="passportSeries">Серия паспорта (опционально)</param>
    /// <param name="passportNumber">Номер паспорта (опционально)</param>
    /// <param name="similarityThreshold">Порог схожести (0.0-1.0, по умолчанию 0.85)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список потенциальных дубликатов</returns>
    [HttpGet("duplicates/search")]
    [ProducesResponseType(typeof(List<PatientMatch>), StatusCodes.Status200OK)]
    public async Task<IActionResult> FindPotentialDuplicates(
        [FromQuery] string lastName,
        [FromQuery] string firstName,
        [FromQuery] string? middleName = null,
        [FromQuery] DateTime? dateOfBirth = null,
        [FromQuery] string? snils = null,
        [FromQuery] string? passportSeries = null,
        [FromQuery] string? passportNumber = null,
        [FromQuery] double similarityThreshold = 0.85,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(firstName))
            {
                return BadRequest(new { error = "Фамилия и имя обязательны для поиска" });
            }

            if (similarityThreshold < 0 || similarityThreshold > 1)
            {
                return BadRequest(new { error = "Порог схожести должен быть в диапазоне от 0.0 до 1.0" });
            }

            var matches = await _deduplicationService.FindPotentialDuplicatesAsync(
                lastName,
                firstName,
                middleName,
                dateOfBirth,
                snils,
                passportSeries,
                passportNumber,
                similarityThreshold,
                cancellationToken);

            _logger.LogInformation(
                "Найдено {Count} потенциальных дубликатов для {LastName} {FirstName}",
                matches.Count, lastName, firstName);

            return Ok(matches);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при поиске дубликатов");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера при поиске дубликатов" });
        }
    }

    /// <summary>
    /// Получить все тикеты конфликтов для пациента
    /// </summary>
    /// <param name="patientId">ID пациента</param>
    /// <param name="status">Статус тикета (Pending, Resolved, Merged) - опционально</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список тикетов конфликтов</returns>
    [HttpGet("conflict-tickets/{patientId}")]
    [ProducesResponseType(typeof(List<DataConflictTicket>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConflictTickets(
        [FromRoute] Guid patientId,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tickets = await _deduplicationService.GetConflictTicketsAsync(
                patientId,
                status,
                cancellationToken);

            return Ok(tickets);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении тикетов конфликтов для пациента {PatientId}", patientId);
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Получить все открытые тикеты конфликтов
    /// </summary>
    /// <param name="status">Статус тикета (по умолчанию Pending)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Список тикетов конфликтов</returns>
    [HttpGet("conflict-tickets")]
    [ProducesResponseType(typeof(List<DataConflictTicket>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllConflictTickets(
        [FromQuery] string status = "Pending",
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Для получения всех тикетов используем специальный метод или получаем через БД напрямую
            // Пока возвращаем пустой список, можно расширить интерфейс сервиса
            return Ok(new List<DataConflictTicket>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении всех тикетов конфликтов");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }

    /// <summary>
    /// Объединить двух пациентов
    /// </summary>
    /// <param name="request">Запрос на объединение</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Результат объединения</returns>
    [HttpPost("merge")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> MergePatients(
        [FromBody] MergePatientsRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.SourcePatientId == request.TargetPatientId)
            {
                return BadRequest(new { error = "Нельзя объединить пациента с самим собой" });
            }

            // Получаем ID текущего пользователя из токена
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized(new { error = "Не удалось определить пользователя" });
            }

            var success = await _deduplicationService.MergePatientsAsync(
                request.SourcePatientId,
                request.TargetPatientId,
                request.Strategy,
                userId,
                request.Reason,
                cancellationToken);

            if (!success)
            {
                return BadRequest(new { error = "Не удалось объединить пациентов. Возможно, требуется ручной разбор." });
            }

            _logger.LogInformation(
                "Пациенты успешно объединены: {SourcePatientId} -> {TargetPatientId}, стратегия: {Strategy}",
                request.SourcePatientId, request.TargetPatientId, request.Strategy);

            return Ok(new
            {
                message = "Пациенты успешно объединены",
                sourcePatientId = request.SourcePatientId,
                targetPatientId = request.TargetPatientId,
                strategy = request.Strategy.ToString()
            });
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Пациент не найден при попытке объединения");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при объединении пациентов");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера при объединении пациентов" });
        }
    }

    /// <summary>
    /// Создать тикет конфликта вручную
    /// </summary>
    /// <param name="request">Запрос на создание тикета</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Созданный тикет</returns>
    [HttpPost("conflict-tickets")]
    [ProducesResponseType(typeof(DataConflictTicket), StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateConflictTicket(
        [FromBody] CreateConflictTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.PatientId == request.ConflictingPatientId)
            {
                return BadRequest(new { error = "Пациент не может конфликтовать с самим собой" });
            }

            var ticket = await _deduplicationService.CreateConflictTicketAsync(
                request.PatientId,
                request.ConflictingPatientId,
                request.ConflictType ?? "Duplicate",
                request.ConflictingFields ?? new Dictionary<string, object>(),
                cancellationToken);

            _logger.LogInformation(
                "Тикет конфликта создан: {TicketId} для пациентов {PatientId} и {ConflictingPatientId}",
                ticket.Id, request.PatientId, request.ConflictingPatientId);

            return CreatedAtAction(
                nameof(GetConflictTickets),
                new { patientId = request.PatientId },
                ticket);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Пациент не найден при создании тикета конфликта");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании тикета конфликта");
            return StatusCode(500, new { error = "Внутренняя ошибка сервера" });
        }
    }
}

/// <summary>
/// Запрос на объединение пациентов
/// </summary>
public class MergePatientsRequest
{
    /// <summary>
    /// ID исходного пациента (будет объединен в target)
    /// </summary>
    public Guid SourcePatientId { get; set; }

    /// <summary>
    /// ID целевого пациента (в него будет объединен source)
    /// </summary>
    public Guid TargetPatientId { get; set; }

    /// <summary>
    /// Стратегия объединения
    /// </summary>
    public MergeStrategy Strategy { get; set; }

    /// <summary>
    /// Причина объединения (опционально)
    /// </summary>
    public string? Reason { get; set; }
}

/// <summary>
/// Запрос на создание тикета конфликта
/// </summary>
public class CreateConflictTicketRequest
{
    /// <summary>
    /// ID основного пациента
    /// </summary>
    public Guid PatientId { get; set; }

    /// <summary>
    /// ID конфликтующего пациента
    /// </summary>
    public Guid ConflictingPatientId { get; set; }

    /// <summary>
    /// Тип конфликта (по умолчанию "Duplicate")
    /// </summary>
    public string? ConflictType { get; set; }

    /// <summary>
    /// Конфликтующие поля
    /// </summary>
    public Dictionary<string, object>? ConflictingFields { get; set; }
}

