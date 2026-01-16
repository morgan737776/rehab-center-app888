using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Helpers;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для социального мониторинга (реестр звонков, чёрный список)
/// </summary>
[ApiController]
[Route("api/social-monitoring")]
[Authorize(Policy = "StaffOnly")]
public class SocialMonitoringController : ControllerBase
{
    private readonly ICallRecordService _callRecordService;
    private readonly IBlacklistService _blacklistService;
    private readonly IWaitingListService _waitingListService;
    private readonly RehabCenterDbContext _context;
    private readonly IReportExportService _exportService;
    private readonly RehabCenter.API.Services.ISignalRService? _signalRService;
    private readonly ILogger<SocialMonitoringController>? _logger;

    public SocialMonitoringController(
        ICallRecordService callRecordService,
        IBlacklistService blacklistService,
        IWaitingListService waitingListService,
        RehabCenterDbContext context,
        IReportExportService exportService,
        RehabCenter.API.Services.ISignalRService? signalRService = null,
        ILogger<SocialMonitoringController>? logger = null)
    {
        _callRecordService = callRecordService;
        _blacklistService = blacklistService;
        _waitingListService = waitingListService;
        _context = context;
        _exportService = exportService;
        _signalRService = signalRService;
        _logger = logger;
    }

    #region Call Records (Реестр звонков)

    /// <summary>
    /// Получить список звонков с пагинацией и фильтрацией
    /// </summary>
    [HttpGet("calls")]
    public async Task<IActionResult> GetCallRecords(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] CallRecordStatus? status = null,
        [FromQuery] Guid? operatorId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : (DateTime?)null;
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : (DateTime?)null;

            var callRecords = await _callRecordService.GetCallRecordsAsync(
                page, pageSize, search, status, operatorId, start, end);

            var totalCount = await _callRecordService.GetTotalCountAsync(
                search, status, operatorId, start, end);

            return Ok(new
            {
                Data = callRecords,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            });
        }
        catch (Exception ex)
        {
            // Возвращаем пустую страницу вместо 500, чтобы UI работал
            _logger?.LogWarning(ex, "GetCallRecords failed, returning empty result");
            return Ok(new
            {
                Data = Array.Empty<object>(),
                TotalCount = 0,
                Page = page,
                PageSize = pageSize,
                TotalPages = 0
            });
        }
    }

    /// <summary>
    /// Создать новую запись звонка
    /// </summary>
    [HttpPost("calls")]
    public async Task<IActionResult> CreateCallRecord([FromBody] CreateCallRecordDto dto)
    {
        try
        {
            // Логирование входящих данных
            _logger?.LogInformation("CreateCallRecord called. FirstName: {FirstName}, LastName: {LastName}, DTO: {@Dto}", 
                dto?.FirstName, dto?.LastName, dto);

            if (dto == null)
            {
                _logger?.LogWarning("CreateCallRecord: DTO is null");
                return BadRequest(new { message = "Данные запроса отсутствуют" });
            }

            // Дополнительная проверка обязательных полей (Required не проверяет пустые строки)
            if (string.IsNullOrWhiteSpace(dto.FirstName))
            {
                ModelState.AddModelError("FirstName", "Имя обязательно для заполнения");
            }
            if (string.IsNullOrWhiteSpace(dto.LastName))
            {
                ModelState.AddModelError("LastName", "Фамилия обязательна для заполнения");
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value?.Errors.Count > 0)
                    .SelectMany(x => x.Value!.Errors.Select(e => new { Field = x.Key, Error = e.ErrorMessage }))
                    .ToList();
                return BadRequest(new {
                    message = "Ошибка валидации данных",
                    errors = errors
                });
            }

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
            {
                _logger?.LogWarning("CreateCallRecord: userId is null");
                return Unauthorized();
            }

            _logger?.LogInformation("CreateCallRecord: Looking for staff with UserId: {UserId}", userId);

            Staff? staff = null;

            if (Guid.TryParse(userId, out var userIdGuid))
            {
                // Сначала пробуем найти активного сотрудника
                staff = await _context.Staff
                    .FirstOrDefaultAsync(s => s.UserId == userIdGuid && s.IsActive && !s.IsDeleted);

                // Если не найден, автоматически создаем запись Staff в БД
                if (staff == null)
                {
                    var isAdmin = User.IsInRole("Admin") || User.IsInRole("Administrator");

                    _logger?.LogWarning("CreateCallRecord: Staff not found for user {UserId}. Creating new staff record in database.", userId);

                    // Получаем данные пользователя из Claims
                    var firstName = User.FindFirst(ClaimTypes.GivenName)?.Value ?? 
                                   User.FindFirst(ClaimTypes.Name)?.Value?.Split(' ').FirstOrDefault() ?? 
                                   "Оператор";
                    var lastName = User.FindFirst(ClaimTypes.Surname)?.Value ?? 
                                  User.FindFirst(ClaimTypes.Name)?.Value?.Split(' ').Skip(1).FirstOrDefault() ?? 
                                  "Системы";
                    var email = User.FindFirst(ClaimTypes.Email)?.Value;

                    // Определяем должность в зависимости от роли
                    var position = isAdmin ? "Администратор" : "Оператор социального мониторинга";

                    // Создаем новую запись Staff
                    staff = new Staff
                    {
                        Id = Guid.NewGuid(),
                        UserId = userIdGuid,
                        FirstName = firstName,
                        LastName = lastName,
                        MiddleName = null,
                        DateOfBirth = DateTime.UtcNow.AddYears(-30), // Значение по умолчанию: возраст 30 лет
                        Gender = Gender.Male, // Значение по умолчанию, можно будет изменить позже
                        Email = email,
                        Phone = string.Empty, // Обязательное поле, но может быть пустым
                        Address = null,
                        Position = position,
                        Specialization = isAdmin ? "Администрация" : "Социальный мониторинг",
                        Qualifications = null,
                        MedicalLicense = null,
                        LicenseExpiryDate = null,
                        CertificatesJson = null,
                        WorkScheduleJson = null,
                        IsActive = true,
                        IsDeleted = false,
                        HireDate = DateTime.UtcNow,
                        TerminationDate = null,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    // Сохраняем в базу данных
                    try
                    {
                        _context.Staff.Add(staff);
                        await _context.SaveChangesAsync();
                        
                        // Перезагружаем Staff из базы, чтобы убедиться, что он сохранен
                        staff = await _context.Staff
                            .FirstOrDefaultAsync(s => s.Id == staff.Id);
                        
                        if (staff == null)
                        {
                            _logger?.LogError("CreateCallRecord: Staff was not saved to database. StaffId: {StaffId}", staff?.Id ?? Guid.Empty);
                            return StatusCode(500, new {
                                message = "Ошибка при сохранении записи сотрудника в базу данных",
                                error = "Staff is null after SaveChangesAsync"
                            });
                        }
                        
                        _logger?.LogInformation("CreateCallRecord: New staff record created successfully. StaffId: {StaffId}, Name: {FirstName} {LastName}", 
                            staff.Id, staff.FirstName, staff.LastName);
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "CreateCallRecord: Failed to create staff record for user {UserId}", userId);
                        return StatusCode(500, new {
                            message = "Ошибка при создании записи сотрудника. Попробуйте позже или обратитесь к администратору.",
                            error = ex.Message,
                            stackTrace = ex.StackTrace
                        });
                    }
                }
            }
            else
            {
                _logger?.LogWarning("CreateCallRecord: Invalid userId format: {UserId}", userId);
                return BadRequest(new { message = "Некорректный формат идентификатора пользователя" });
            }

            if (staff == null)
            {
                _logger?.LogError("CreateCallRecord: Staff is still null after creation attempt. UserId: {UserId}", userId);
                return StatusCode(500, new { 
                    message = "Критическая ошибка: не удалось создать или найти запись сотрудника",
                    error = "Staff is null after creation attempt"
                });
            }

            _logger?.LogInformation("CreateCallRecord: Staff found. Id: {StaffId}, Name: {FirstName} {LastName}, IsActive: {IsActive}, IsDeleted: {IsDeleted}", 
                staff.Id, staff.FirstName, staff.LastName, staff.IsActive, staff.IsDeleted);

            // Проверка чёрного списка
            var isBlacklisted = await _blacklistService.IsBlacklistedAsync(
                dto.FirstName, dto.LastName, dto.MiddleName, dto.Phone);

            if (isBlacklisted)
            {
                return BadRequest(new {
                    message = "Данное лицо находится в чёрном списке",
                    blacklisted = true
                });
            }

            var callRecord = new CallRecord
            {
                Id = Guid.NewGuid(),
                CallNumber = string.Empty, // Будет сгенерирован в сервисе
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                MiddleName = dto.MiddleName,
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                Phone = dto.Phone,
                Email = dto.Email,
                Address = dto.Address,
                AddressLatitude = dto.AddressLatitude,
                AddressLongitude = dto.AddressLongitude,
                DisabilityInfo = dto.DisabilityInfo,
                DiseaseInfo = dto.DiseaseInfo,
                ICD10Code = dto.ICD10Code,
                OperatorId = staff.Id,
                Notes = dto.Notes,
                Status = CallRecordStatus.New,
                CallDateTime = dto.CallDateTime ?? DateTime.UtcNow,
                PatientId = dto.PatientId, // Устанавливаем PatientId из DTO
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            var created = await _callRecordService.CreateCallRecordAsync(callRecord);

            if (created == null)
                return BadRequest(new { message = "Не удалось создать запись звонка" });

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.CallRecordCreatedAsync(created.Id.ToString(), created.CallNumber);
            }

            return Ok(created);
        }
        catch (Exception ex)
        {
            var errorDetails = ex.Message;
            if (ex.InnerException != null)
                errorDetails += $" | Inner: {ex.InnerException.Message}";
            if (ex.StackTrace != null)
                errorDetails += $" | Stack: {ex.StackTrace.Substring(0, Math.Min(200, ex.StackTrace.Length))}";
            return StatusCode(500, new { message = "Ошибка при создании записи звонка", error = errorDetails });
        }
    }

    /// <summary>
    /// Получить запись звонка по ID
    /// </summary>
    [HttpGet("calls/{id}")]
    public async Task<IActionResult> GetCallRecord(Guid id)
    {
        try
        {
            var callRecord = await _callRecordService.GetByIdAsync(id);
            
            if (callRecord == null)
                return NotFound(new { message = "Запись звонка не найдена" });

            return Ok(callRecord);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении записи звонка", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить запись звонка
    /// </summary>
    [HttpPut("calls/{id}")]
    public async Task<IActionResult> UpdateCallRecord(Guid id, [FromBody] UpdateCallRecordDto dto)
    {
        try
        {
            var existing = await _callRecordService.GetByIdAsync(id);
            
            if (existing == null)
                return NotFound(new { message = "Запись звонка не найдена" });

            existing.FirstName = dto.FirstName;
            existing.LastName = dto.LastName;
            existing.MiddleName = dto.MiddleName;
            existing.DateOfBirth = dto.DateOfBirth;
            existing.Gender = dto.Gender;
            existing.Phone = dto.Phone;
            existing.Email = dto.Email;
            existing.Address = dto.Address;
            existing.AddressLatitude = dto.AddressLatitude;
            existing.AddressLongitude = dto.AddressLongitude;
            existing.DisabilityInfo = dto.DisabilityInfo;
            existing.DiseaseInfo = dto.DiseaseInfo;
            existing.ICD10Code = dto.ICD10Code;
            existing.Status = dto.Status;
            existing.Notes = dto.Notes;
            existing.PatientId = dto.PatientId;

            var updated = await _callRecordService.UpdateCallRecordAsync(id, existing);

            if (updated == null)
                return BadRequest(new { message = "Не удалось обновить запись звонка" });

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.CallRecordUpdatedAsync(id.ToString());
                await _signalRService.CallRecordStatusChangedAsync(id.ToString(), updated.Status.ToString());
            }

            return Ok(updated);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при обновлении записи звонка", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить запись звонка
    /// </summary>
    [HttpDelete("calls/{id}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> DeleteCallRecord(Guid id)
    {
        try
        {
            var deleted = await _callRecordService.DeleteCallRecordAsync(id);
            
            if (!deleted)
                return NotFound(new { message = "Запись звонка не найдена" });

            return Ok(new { message = "Запись звонка удалена" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при удалении записи звонка", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить историю звонков пациента
    /// </summary>
    [HttpGet("calls/patient/{patientId}")]
    public async Task<IActionResult> GetCallRecordsByPatientId(Guid patientId)
    {
        try
        {
            var callRecords = await _callRecordService.GetCallRecordsByPatientIdAsync(patientId);
            return Ok(callRecords);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении истории звонков пациента", error = ex.Message });
        }
    }

    /// <summary>
    /// Экспорт реестра звонков в CSV/PDF
    /// </summary>
    [HttpGet("calls/export")]
    public async Task<IActionResult> ExportCallRecords(
        [FromQuery] string format = "excel",
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] CallRecordStatus? status = null)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : DateTime.UtcNow.AddMonths(-1);
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : DateTime.UtcNow;

            var callRecords = await _callRecordService.GetCallRecordsAsync(
                1, int.MaxValue, null, status, null, start, end);

            // TODO: Реализовать экспорт через IReportExportService

            return Ok(new { message = "Экспорт будет реализован", count = callRecords.Count });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при экспорте", error = ex.Message });
        }
    }

    #endregion

    #region Blacklist (Чёрный список)

    /// <summary>
    /// Получить все записи чёрного списка
    /// </summary>
    [HttpGet("blacklist")]
    public async Task<IActionResult> GetBlacklist()
    {
        try
        {
            var blacklist = await _blacklistService.GetAllActiveAsync();
            return Ok(blacklist);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "GetBlacklist failed, returning empty list");
            return Ok(Array.Empty<object>());
        }
    }

    /// <summary>
    /// Добавить в чёрный список из звонка
    /// </summary>
    [HttpPost("blacklist/from-call/{callRecordId}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> AddToBlacklistFromCall(Guid callRecordId, [FromBody] AddToBlacklistDto dto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();

            var staff = await _context.Staff
                .FirstOrDefaultAsync(s => s.UserId == Guid.Parse(userId) && s.IsActive && !s.IsDeleted);

            if (staff == null)
                return BadRequest(new { message = "Персонал не найден" });

            var added = await _blacklistService.AddToBlacklistAsync(
                callRecordId, staff.Id, dto.Reason, dto.Notes);

            if (!added)
                return BadRequest(new { message = "Не удалось добавить в чёрный список" });

            // Отправляем уведомление через SignalR
            var blacklistEntry = await _blacklistService.GetByIdAsync(
                (await _context.Blacklists
                    .OrderByDescending(b => b.AddedDate)
                    .FirstOrDefaultAsync(b => b.CallRecordId == callRecordId))?.Id ?? Guid.Empty);

            if (blacklistEntry != null && _signalRService != null)
            {
                await _signalRService.BlacklistEntryAddedAsync(blacklistEntry.Id.ToString(), dto.Reason);
            }

            return Ok(new { message = "Добавлено в чёрный список" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при добавлении в чёрный список", error = ex.Message });
        }
    }

    /// <summary>
    /// Добавить в чёрный список вручную
    /// </summary>
    [HttpPost("blacklist")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> AddToBlacklist([FromBody] AddToBlacklistManuallyDto dto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();

            var staff = await _context.Staff
                .FirstOrDefaultAsync(s => s.UserId == Guid.Parse(userId) && s.IsActive && !s.IsDeleted);

            if (staff == null)
                return BadRequest(new { message = "Персонал не найден" });

            var added = await _blacklistService.AddToBlacklistAsync(
                dto.FirstName, dto.LastName, dto.MiddleName, staff.Id, 
                dto.Reason, dto.Phone, dto.SNILS, dto.Notes);

            if (!added)
                return BadRequest(new { message = "Не удалось добавить в чёрный список (возможно, уже существует)" });

            // Отправляем уведомление через SignalR
            var blacklistEntry = await _blacklistService.GetByIdAsync(
                (await _context.Blacklists
                    .OrderByDescending(b => b.AddedDate)
                    .FirstOrDefaultAsync(b => b.FirstName == dto.FirstName && 
                                            b.LastName == dto.LastName))?.Id ?? Guid.Empty);

            if (blacklistEntry != null && _signalRService != null)
            {
                await _signalRService.BlacklistEntryAddedAsync(blacklistEntry.Id.ToString(), dto.Reason);
            }

            return Ok(new { message = "Добавлено в чёрный список" });
        }
        catch (Exception ex)
        {
            var errorDetails = ex.Message;
            if (ex.InnerException != null)
                errorDetails += $" | Inner: {ex.InnerException.Message}";
            if (ex.StackTrace != null)
                errorDetails += $" | Stack: {ex.StackTrace.Substring(0, Math.Min(200, ex.StackTrace.Length))}";
            return StatusCode(500, new { message = "Ошибка при добавлении в чёрный список", error = errorDetails });
        }
    }

    /// <summary>
    /// Удалить из чёрного списка (деактивировать)
    /// </summary>
    [HttpDelete("blacklist/{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> RemoveFromBlacklist(Guid id)
    {
        try
        {
            var removed = await _blacklistService.RemoveFromBlacklistAsync(id);
            
            if (!removed)
                return NotFound(new { message = "Запись чёрного списка не найдена" });

            return Ok(new { message = "Удалено из чёрного списка" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при удалении из чёрного списка", error = ex.Message });
        }
    }

    #endregion

    #region Waiting List (Лист ожидания)

    /// <summary>
    /// Получить лист ожидания
    /// </summary>
    [HttpGet("waiting-list")]
    public async Task<IActionResult> GetWaitingList(
        [FromQuery] CommitteeType? committeeType = null,
        [FromQuery] CommitteeFloor? floor = null,
        [FromQuery] bool onlyActive = true)
    {
        try
        {
            var waitingList = await _waitingListService.GetWaitingListAsync(committeeType, floor, onlyActive);
            return Ok(waitingList);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "GetWaitingList failed, returning empty list");
            return Ok(Array.Empty<object>());
        }
    }

    /// <summary>
    /// Удалить из листа ожидания
    /// </summary>
    [HttpDelete("waiting-list/{id}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> RemoveFromWaitingList(Guid id)
    {
        try
        {
            var removed = await _waitingListService.RemoveFromWaitingListAsync(id);
            
            if (!removed)
                return NotFound(new { message = "Запись листа ожидания не найдена" });

            return Ok(new { message = "Удалено из листа ожидания" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при удалении из листа ожидания", error = ex.Message });
        }
    }

    #endregion

    #region EMR Linking (Создание ЭМК из звонка)

    /// <summary>
    /// Создать ЭМК (пациента) из данных звонка и привязать к звонку
    /// </summary>
    [HttpPost("calls/{id}/create-patient")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> CreatePatientFromCall(Guid id)
    {
        try
        {
            var callRecord = await _callRecordService.GetByIdAsync(id);
            if (callRecord == null)
                return NotFound(new { message = "Запись звонка не найдена" });

            // Если уже привязан пациент — возвращаем существующего
            if (callRecord.PatientId.HasValue)
            {
                var existingPatient = await _context.Patients.FirstOrDefaultAsync(p => p.Id == callRecord.PatientId.Value && !p.IsDeleted);
                if (existingPatient != null)
                    return Ok(existingPatient);
            }

            // Создаём пациента из данных звонка (с безопасными значениями по умолчанию)
            var newPatient = new Patient
            {
                FirstName = string.IsNullOrWhiteSpace(callRecord.FirstName) ? "Имя" : callRecord.FirstName,
                LastName = string.IsNullOrWhiteSpace(callRecord.LastName) ? "Фамилия" : callRecord.LastName,
                MiddleName = callRecord.MiddleName,
                DateOfBirth = callRecord.DateOfBirth ?? DateTime.UtcNow.AddYears(-40),
                Gender = callRecord.Gender ?? Gender.Male,
                Phone = callRecord.Phone,
                Email = callRecord.Email,
                Address = callRecord.Address,
                AddressLatitude = callRecord.AddressLatitude,
                AddressLongitude = callRecord.AddressLongitude,
                DisabilityGroup = null,
                LegalCapacityStatus = LegalCapacityStatus.Capable,
                CreatedAt = DateTime.UtcNow
            };

            _context.Patients.Add(newPatient);
            await _context.SaveChangesAsync();

            // Привязываем к звонку
            callRecord.PatientId = newPatient.Id;
            await _context.SaveChangesAsync();

            // Уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.PatientStatusChangedAsync(newPatient.Id.ToString(), "Created");
                await _signalRService.CallRecordUpdatedAsync(callRecord.Id.ToString());
            }

            return Ok(newPatient);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при создании ЭМК из звонка", error = ex.Message });
        }
    }

    #endregion
}

#region DTOs

public class CreateCallRecordDto
{
    [Required(ErrorMessage = "Имя обязательно для заполнения")]
    [StringLength(100, ErrorMessage = "Имя не должно превышать 100 символов")]
    public string FirstName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Фамилия обязательна для заполнения")]
    [StringLength(100, ErrorMessage = "Фамилия не должна превышать 100 символов")]
    public string LastName { get; set; } = string.Empty;
    
    [StringLength(100, ErrorMessage = "Отчество не должно превышать 100 символов")]
    public string? MiddleName { get; set; }
    
    public DateTime? DateOfBirth { get; set; }
    
    public Gender? Gender { get; set; }
    
    [StringLength(20, ErrorMessage = "Телефон не должен превышать 20 символов")]
    public string? Phone { get; set; }
    
    [EmailAddress(ErrorMessage = "Некорректный формат email")]
    [StringLength(255, ErrorMessage = "Email не должен превышать 255 символов")]
    public string? Email { get; set; }
    
    [StringLength(500, ErrorMessage = "Адрес не должен превышать 500 символов")]
    public string? Address { get; set; }
    
    public double? AddressLatitude { get; set; }
    
    public double? AddressLongitude { get; set; }
    
    [StringLength(1000, ErrorMessage = "Информация об инвалидности не должна превышать 1000 символов")]
    public string? DisabilityInfo { get; set; }
    
    [StringLength(1000, ErrorMessage = "Информация о заболевании не должна превышать 1000 символов")]
    public string? DiseaseInfo { get; set; }
    
    [StringLength(20, ErrorMessage = "Код МКБ-10 не должен превышать 20 символов")]
    public string? ICD10Code { get; set; }
    
    [StringLength(2000, ErrorMessage = "Примечания не должны превышать 2000 символов")]
    public string? Notes { get; set; }
    
    public DateTime? CallDateTime { get; set; }
    
    /// <summary>
    /// ID пациента, если звонок связан с существующим пациентом
    /// </summary>
    public Guid? PatientId { get; set; }
}

public class UpdateCallRecordDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public Gender? Gender { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public double? AddressLatitude { get; set; }
    public double? AddressLongitude { get; set; }
    public string? DisabilityInfo { get; set; }
    public string? DiseaseInfo { get; set; }
    public string? ICD10Code { get; set; }
    public CallRecordStatus Status { get; set; }
    public string? Notes { get; set; }
    public Guid? PatientId { get; set; }
}

public class AddToBlacklistDto
{
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class AddToBlacklistManuallyDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string? Phone { get; set; }
    public string? SNILS { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

#endregion
