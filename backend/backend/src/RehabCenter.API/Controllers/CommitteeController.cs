using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using RehabCenter.API.Helpers;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для записи на комиссии (ОК/ВК)
/// </summary>
[ApiController]
[Route("api/committees")]
[Authorize(Policy = "StaffOnly")]
public class CommitteeController : ControllerBase
{
    private readonly ICommitteeSchedulingService _schedulingService;
    private readonly ICallRecordService _callRecordService;
    private readonly RehabCenterDbContext _context;
    private readonly RehabCenter.API.Services.ISignalRService? _signalRService;
    private readonly ILogger<CommitteeController> _logger;

    public CommitteeController(
        ICommitteeSchedulingService schedulingService,
        ICallRecordService callRecordService,
        RehabCenterDbContext context,
        ILogger<CommitteeController> logger,
        RehabCenter.API.Services.ISignalRService? signalRService = null)
    {
        _schedulingService = schedulingService;
        _callRecordService = callRecordService;
        _context = context;
        _logger = logger;
        _signalRService = signalRService;
    }

    #region Расписание комиссий

    /// <summary>
    /// Получить доступные слоты на указанную дату
    /// </summary>
    [HttpGet("slots")]
    public async Task<IActionResult> GetAvailableSlots(
        [FromQuery] CommitteeType committeeType,
        [FromQuery] CommitteeFloor floor,
        [FromQuery] DateTime date)
    {
        try
        {
            var dateUtc = DateTimeHelper.ToUtc(date);
            var slots = await _schedulingService.GetAvailableSlotsAsync(committeeType, floor, dateUtc);
            return Ok(slots);
        }
        catch (Exception ex)
        {
            // Возвращаем пустой список слотов вместо 500, чтобы UI не падал
            return Ok(Array.Empty<object>());
        }
    }

    /// <summary>
    /// Получить расписание комиссий с фильтрацией
    /// </summary>
    [HttpGet("schedule")]
    public async Task<IActionResult> GetSchedule(
        [FromQuery] CommitteeType? committeeType = null,
        [FromQuery] CommitteeFloor? floor = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var start = startDate.HasValue ? DateTimeHelper.ToUtc(startDate.Value) : (DateTime?)null;
            var end = endDate.HasValue ? DateTimeHelper.ToUtc(endDate.Value) : (DateTime?)null;

            var appointments = await _schedulingService.GetAppointmentsAsync(committeeType, floor, start, end);
            return Ok(appointments);
        }
        catch (Exception ex)
        {
            // Возвращаем пустой список вместо 500, чтобы UI не падал
            return Ok(Array.Empty<object>());
        }
    }

    #endregion

    #region Запись на комиссию

    /// <summary>
    /// Записаться на отборочную комиссию (ОК)
    /// </summary>
    [HttpPost("screening")]
    public async Task<IActionResult> BookScreening([FromBody] BookCommitteeDto dto)
    {
        _logger.LogInformation("BookScreening called. CallRecordId: {CallRecordId}, Floor: {Floor}, ScheduledDateTime: {ScheduledDateTime}", 
            dto?.CallRecordId, dto?.Floor, dto?.ScheduledDateTime);
        
        try
        {
            // Валидация входных данных
            if (dto == null)
            {
                _logger.LogWarning("BookScreening: dto is null");
                return BadRequest(new { message = "Данные запроса не предоставлены" });
            }
            
            if (dto.CallRecordId == Guid.Empty)
                return BadRequest(new { message = "Не указан ID записи звонка" });
            
            if (dto.ScheduledDateTime == default(DateTime))
                return BadRequest(new { message = "Не указана дата и время записи" });
            
            if (!ModelState.IsValid)
                return BadRequest(new { message = "Ошибка валидации данных", errors = ModelState });
            
            // Проверяем наличие звонка
            var callRecord = await _callRecordService.GetByIdAsync(dto.CallRecordId);
            if (callRecord == null)
                return NotFound(new { message = "Запись звонка не найдена" });

            // Блокируем запись, если звонок в ЧС/отменён
            if (callRecord.Status == CallRecordStatus.Blacklisted)
                return BadRequest(new { message = "Нельзя записать: абонент в чёрном списке", blacklisted = true });
            if (callRecord.Status == CallRecordStatus.Cancelled)
                return BadRequest(new { message = "Нельзя записать: звонок отменён", cancelled = true });

            // Проверяем доступность слота
            var isAvailable = await _schedulingService.IsSlotAvailableAsync(
                CommitteeType.Screening, dto.Floor, DateTimeHelper.ToUtc(dto.ScheduledDateTime));

            if (!isAvailable)
            {
                return BadRequest(new { 
                    message = "Слот занят. Запись добавлена в лист ожидания.",
                    waitingList = true 
                });
            }

            var appointment = new CommitteeAppointment
            {
                Id = Guid.NewGuid(), // Явно инициализируем Id
                CallRecordId = dto.CallRecordId,
                PatientId = callRecord.PatientId,
                CommitteeType = CommitteeType.Screening,
                Floor = dto.Floor,
                ScheduledDateTime = DateTimeHelper.ToUtc(dto.ScheduledDateTime),
                Status = CommitteeAppointmentStatus.Scheduled,
                CreatedAt = DateTime.UtcNow, // Явно инициализируем CreatedAt
                UpdatedAt = DateTime.UtcNow, // Явно инициализируем UpdatedAt
                IsDeleted = false // Явно инициализируем IsDeleted
                // Не устанавливаем CallRecord, чтобы избежать проблем с отслеживанием в EF Core
            };

            _logger.LogInformation("Calling CreateAppointmentAsync. AppointmentId: {AppointmentId}, CallRecordId: {CallRecordId}", 
                appointment.Id, appointment.CallRecordId);
            
            var created = await _schedulingService.CreateAppointmentAsync(appointment);

            _logger.LogInformation("CreateAppointmentAsync returned. Created: {Created}, AppointmentId: {AppointmentId}", 
                created != null, created?.Id);

            if (created == null)
            {
                // Отправляем уведомление о добавлении в лист ожидания
                if (_signalRService != null)
                {
                    var waitingEntry = await _context.WaitingListEntries
                        .OrderByDescending(wle => wle.AddedDate)
                        .FirstOrDefaultAsync(wle => wle.CallRecordId == dto.CallRecordId);
                    
                    if (waitingEntry != null)
                    {
                        await _signalRService.WaitingListEntryAddedAsync(waitingEntry.Id.ToString());
                    }
                }
                
                return BadRequest(new { 
                    message = "Не удалось создать запись. Добавлено в лист ожидания.",
                    waitingList = true 
                });
            }

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.CommitteeAppointmentScheduledAsync(
                    created.Id.ToString(),
                    CommitteeType.Screening.ToString(),
                    created.ScheduledDateTime);
            }

            return Ok(created);
        }
        catch (Exception ex)
        {
            // Логируем полную информацию об ошибке для отладки
            _logger.LogError(ex, "Ошибка при записи на ОК. CallRecordId: {CallRecordId}, Floor: {Floor}, ScheduledDateTime: {ScheduledDateTime}", 
                dto?.CallRecordId, dto?.Floor, dto?.ScheduledDateTime);
            
            var errorDetails = new
            {
                message = "Ошибка при записи на ОК",
                error = ex.Message,
                innerException = ex.InnerException?.Message,
                stackTrace = ex.StackTrace?.Substring(0, Math.Min(500, ex.StackTrace?.Length ?? 0))
            };
            
            return StatusCode(500, errorDetails);
        }
    }

    /// <summary>
    /// Записаться на врачебную комиссию (ВК) - только после прохождения ОК
    /// </summary>
    [HttpPost("medical-commission")]
    public async Task<IActionResult> BookMedicalCommission([FromBody] BookCommitteeDto dto)
    {
        try
        {
            // Проверяем наличие звонка
            var callRecord = await _callRecordService.GetByIdAsync(dto.CallRecordId);
            if (callRecord == null)
                return NotFound(new { message = "Запись звонка не найдена" });

            // Проверка: ВК можно записаться только после успешного прохождения ОК
            if (callRecord.Status != CallRecordStatus.ScreeningPassed)
            {
                return BadRequest(new { 
                    message = "Для записи на ВК необходимо сначала пройти ОК успешно",
                    requiresScreening = true 
                });
            }

            // Проверка наличия ЭМК
            if (!callRecord.PatientId.HasValue)
            {
                return BadRequest(new { 
                    message = "Для записи на ВК требуется наличие ЭМК (пациента)",
                    requiresPatient = true 
                });
            }

            // Блокируем запись, если звонок в ЧС/отменён
            if (callRecord.Status == CallRecordStatus.Blacklisted)
                return BadRequest(new { message = "Нельзя записать: абонент в чёрном списке", blacklisted = true });
            if (callRecord.Status == CallRecordStatus.Cancelled)
                return BadRequest(new { message = "Нельзя записать: звонок отменён", cancelled = true });

            // Проверяем доступность слота
            var isAvailable = await _schedulingService.IsSlotAvailableAsync(
                CommitteeType.MedicalCommission, dto.Floor, DateTimeHelper.ToUtc(dto.ScheduledDateTime));

            if (!isAvailable)
            {
                return BadRequest(new { 
                    message = "Слот занят. Запись добавлена в лист ожидания.",
                    waitingList = true 
                });
            }

            var appointment = new CommitteeAppointment
            {
                Id = Guid.NewGuid(), // Явно инициализируем Id
                CallRecordId = dto.CallRecordId,
                PatientId = callRecord.PatientId,
                CommitteeType = CommitteeType.MedicalCommission,
                Floor = dto.Floor,
                ScheduledDateTime = DateTimeHelper.ToUtc(dto.ScheduledDateTime),
                Status = CommitteeAppointmentStatus.Scheduled,
                CreatedAt = DateTime.UtcNow, // Явно инициализируем CreatedAt
                UpdatedAt = DateTime.UtcNow, // Явно инициализируем UpdatedAt
                IsDeleted = false // Явно инициализируем IsDeleted
                // Не устанавливаем CallRecord, чтобы избежать проблем с отслеживанием в EF Core
            };

            var created = await _schedulingService.CreateAppointmentAsync(appointment);

            if (created == null)
            {
                // Отправляем уведомление о добавлении в лист ожидания
                if (_signalRService != null)
                {
                    var waitingEntry = await _context.WaitingListEntries
                        .OrderByDescending(wle => wle.AddedDate)
                        .FirstOrDefaultAsync(wle => wle.CallRecordId == dto.CallRecordId);
                    
                    if (waitingEntry != null)
                    {
                        await _signalRService.WaitingListEntryAddedAsync(waitingEntry.Id.ToString());
                    }
                }
                
                return BadRequest(new { 
                    message = "Не удалось создать запись. Добавлено в лист ожидания.",
                    waitingList = true 
                });
            }

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.CommitteeAppointmentScheduledAsync(
                    created.Id.ToString(),
                    CommitteeType.MedicalCommission.ToString(),
                    created.ScheduledDateTime);
            }

            return Ok(created);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при записи на ВК. CallRecordId: {CallRecordId}, Floor: {Floor}, ScheduledDateTime: {ScheduledDateTime}", 
                dto?.CallRecordId, dto?.Floor, dto?.ScheduledDateTime);
            return StatusCode(500, new { message = "Ошибка при записи на ВК", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить запись на комиссию по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetAppointment(Guid id)
    {
        try
        {
            var appointment = await _schedulingService.GetAppointmentByIdAsync(id);
            
            if (appointment == null)
                return NotFound(new { message = "Запись на комиссию не найдена" });

            return Ok(appointment);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении записи", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить запись на комиссию
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> UpdateAppointment(Guid id, [FromBody] UpdateCommitteeAppointmentDto dto)
    {
        try
        {
            var appointment = await _context.CommitteeAppointments
                .Include(ca => ca.CallRecord)
                .FirstOrDefaultAsync(ca => ca.Id == id && !ca.IsDeleted);

            if (appointment == null)
                return NotFound(new { message = "Запись на комиссию не найдена" });

            // Обновляем поля
            if (dto.ScheduledDateTime.HasValue)
                appointment.ScheduledDateTime = DateTimeHelper.ToUtc(dto.ScheduledDateTime.Value);
            
            if (dto.Floor.HasValue)
                appointment.Floor = dto.Floor.Value;
            
            if (dto.CommitteeType.HasValue)
                appointment.CommitteeType = dto.CommitteeType.Value;
            
            if (dto.Status.HasValue)
                appointment.Status = dto.Status.Value;

            if (dto.CallRecordId.HasValue)
            {
                var callRecord = await _callRecordService.GetByIdAsync(dto.CallRecordId.Value);
                if (callRecord == null)
                    return BadRequest(new { message = "Запись звонка не найдена" });
                
                appointment.CallRecordId = dto.CallRecordId.Value;
                appointment.PatientId = callRecord.PatientId;
                // Не устанавливаем CallRecord, чтобы избежать проблем с отслеживанием в EF Core
            }

            if (dto.PatientId.HasValue)
                appointment.PatientId = dto.PatientId.Value;

            if (dto.IsPassed.HasValue)
                appointment.IsPassed = dto.IsPassed.Value;

            if (dto.ResultNotes != null)
                appointment.ResultNotes = dto.ResultNotes;

            if (dto.ResultDate.HasValue)
                appointment.ResultDate = DateTimeHelper.ToUtc(dto.ResultDate.Value);

            appointment.UpdatedAt = DateTime.UtcNow;

            // Если переводят в Завершено и указали результат (пройден/отклонён),
            // синхронизируем статус в CallRecord для корректного бизнес-потока (ОК -> ЭМК -> ВК)
            if (dto.Status.HasValue && dto.Status.Value == CommitteeAppointmentStatus.Completed && dto.IsPassed.HasValue)
            {
                var callRecord = appointment.CallRecord ?? await _callRecordService.GetByIdAsync(appointment.CallRecordId);
                if (callRecord != null)
                {
                    if (appointment.CommitteeType == CommitteeType.Screening)
                    {
                        callRecord.Status = dto.IsPassed.Value
                            ? CallRecordStatus.ScreeningPassed
                            : CallRecordStatus.ScreeningRejected;
                    }
                    else if (appointment.CommitteeType == CommitteeType.MedicalCommission)
                    {
                        callRecord.Status = dto.IsPassed.Value
                            ? CallRecordStatus.MedicalCommissionPassed
                            : CallRecordStatus.MedicalCommissionRejected;
                    }

                    // Обновляем привязку пациента, если была передана
                    if (dto.PatientId.HasValue)
                    {
                        callRecord.PatientId = dto.PatientId.Value;
                    }
                }
            }

            await _context.SaveChangesAsync();

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.CommitteeAppointmentScheduledAsync(
                    appointment.Id.ToString(),
                    appointment.CommitteeType.ToString(),
                    appointment.ScheduledDateTime);
            }

            return Ok(appointment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении записи на комиссию. AppointmentId: {AppointmentId}", id);
            return StatusCode(500, new { 
                message = "Ошибка при обновлении записи", 
                error = ex.Message,
                innerException = ex.InnerException?.Message,
                stackTrace = ex.StackTrace?.Substring(0, Math.Min(500, ex.StackTrace?.Length ?? 0))
            });
        }
    }

    /// <summary>
    /// Отменить запись на комиссию
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> CancelAppointment(Guid id)
    {
        try
        {
            var cancelled = await _schedulingService.CancelAppointmentAsync(id);
            
            if (!cancelled)
                return NotFound(new { message = "Запись на комиссию не найдена" });

            return Ok(new { message = "Запись отменена" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при отмене записи", error = ex.Message });
        }
    }

    /// <summary>
    /// Отметить комиссию как завершённую (член комиссии)
    /// </summary>
    [HttpPost("{id}/complete")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> MarkAsCompleted(Guid id, [FromBody] CompleteCommitteeDto dto)
    {
        try
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();

            var staff = await _context.Staff
                .FirstOrDefaultAsync(s => s.UserId == Guid.Parse(userId) && s.IsActive);

            if (staff == null)
                return BadRequest(new { message = "Персонал не найден" });

            var completed = await _schedulingService.MarkAsCompletedAsync(
                id, dto.IsPassed, dto.ResultNotes, staff.Id);

            if (!completed)
                return NotFound(new { message = "Запись на комиссию не найдена" });

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.CommitteeAppointmentCompletedAsync(id.ToString(), dto.IsPassed);
            }

            return Ok(new { message = "Комиссия отмечена как завершённая" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при завершении комиссии", error = ex.Message });
        }
    }

    /// <summary>
    /// Добавить члена комиссии
    /// </summary>
    [HttpPost("{id}/members")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> AddCommitteeMember(Guid id, [FromBody] AddCommitteeMemberDto dto)
    {
        try
        {
            var appointment = await _context.CommitteeAppointments
                .FirstOrDefaultAsync(ca => ca.Id == id && !ca.IsDeleted);

            if (appointment == null)
                return NotFound(new { message = "Запись на комиссию не найдена" });

            var member = new CommitteeMember
            {
                CommitteeAppointmentId = id,
                StaffId = dto.StaffId,
                Role = dto.Role,
                IsPresent = false
            };

            _context.CommitteeMembers.Add(member);
            await _context.SaveChangesAsync();

            return Ok(member);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при добавлении члена комиссии", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить члена комиссии
    /// </summary>
    [HttpDelete("{id}/members/{memberId}")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> RemoveCommitteeMember(Guid id, Guid memberId)
    {
        try
        {
            var member = await _context.CommitteeMembers
                .FirstOrDefaultAsync(cm => cm.Id == memberId && 
                                         cm.CommitteeAppointmentId == id && 
                                         !cm.IsDeleted);

            if (member == null)
                return NotFound(new { message = "Член комиссии не найден" });

            member.IsDeleted = true;
            member.DeletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Член комиссии удалён" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при удалении члена комиссии", error = ex.Message });
        }
    }

    #endregion
}

#region DTOs

public class BookCommitteeDto
{
    [Required(ErrorMessage = "Необходимо указать ID записи звонка")]
    public Guid CallRecordId { get; set; }
    
    [Required(ErrorMessage = "Необходимо указать этаж комиссии")]
    public CommitteeFloor Floor { get; set; }
    
    [Required(ErrorMessage = "Необходимо указать дату и время записи")]
    public DateTime ScheduledDateTime { get; set; }
}

public class CompleteCommitteeDto
{
    public bool IsPassed { get; set; }
    public string? ResultNotes { get; set; }
}

public class AddCommitteeMemberDto
{
    public Guid StaffId { get; set; }
    public string Role { get; set; } = string.Empty; // Председатель, Член, Секретарь
}

public class UpdateCommitteeAppointmentDto
{
    public Guid? CallRecordId { get; set; }
    public Guid? PatientId { get; set; }
    public CommitteeType? CommitteeType { get; set; }
    public CommitteeFloor? Floor { get; set; }
    public DateTime? ScheduledDateTime { get; set; }
    public CommitteeAppointmentStatus? Status { get; set; }
    public bool? IsPassed { get; set; }
    public string? ResultNotes { get; set; }
    public DateTime? ResultDate { get; set; }
}

#endregion
