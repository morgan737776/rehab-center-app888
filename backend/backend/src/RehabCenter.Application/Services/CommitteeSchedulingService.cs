using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для управления расписанием комиссий (ОК/ВК)
/// </summary>
public interface ICommitteeSchedulingService
{
    Task<List<TimeSlot>> GetAvailableSlotsAsync(CommitteeType committeeType, CommitteeFloor floor, DateTime date);
    Task<bool> IsSlotAvailableAsync(CommitteeType committeeType, CommitteeFloor floor, DateTime scheduledDateTime);
    Task<CommitteeAppointment?> CreateAppointmentAsync(CommitteeAppointment appointment);
    Task<CommitteeAppointment?> GetAppointmentByIdAsync(Guid id);
    Task<List<CommitteeAppointment>> GetAppointmentsAsync(CommitteeType? committeeType, CommitteeFloor? floor, DateTime? startDate, DateTime? endDate);
    Task<bool> CancelAppointmentAsync(Guid appointmentId);
    Task<bool> MarkAsCompletedAsync(Guid appointmentId, bool isPassed, string? resultNotes, Guid? completedByStaffId);
}

/// <summary>
/// Временной слот для расписания
/// </summary>
public class TimeSlot
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public bool IsAvailable { get; set; }
    public CommitteeAppointment? ExistingAppointment { get; set; }
}

public class CommitteeSchedulingService : ICommitteeSchedulingService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CommitteeSchedulingService>? _logger;

    public CommitteeSchedulingService(RehabCenterDbContext context, ILogger<CommitteeSchedulingService>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить доступные слоты на указанную дату
    /// </summary>
    public async Task<List<TimeSlot>> GetAvailableSlotsAsync(CommitteeType committeeType, CommitteeFloor floor, DateTime date)
    {
        var slots = new List<TimeSlot>();
        
        // Рабочие часы: 9:00 - 18:00, слоты по 60 минут
        var startHour = 9;
        var endHour = 18;
        
        for (int hour = startHour; hour < endHour; hour++)
        {
            var slotStart = new DateTime(date.Year, date.Month, date.Day, hour, 0, 0, DateTimeKind.Utc);
            var slotEnd = slotStart.AddHours(1);

            var existingAppointment = await _context.CommitteeAppointments
                .Where(ca => !ca.IsDeleted &&
                            ca.CommitteeType == committeeType &&
                            ca.Floor == floor &&
                            ca.Status != CommitteeAppointmentStatus.Cancelled &&
                            ca.ScheduledDateTime >= slotStart && 
                            ca.ScheduledDateTime < slotEnd)
                .Include(ca => ca.CallRecord)
                .Include(ca => ca.Patient)
                .FirstOrDefaultAsync();

            slots.Add(new TimeSlot
            {
                StartTime = slotStart,
                EndTime = slotEnd,
                IsAvailable = existingAppointment == null,
                ExistingAppointment = existingAppointment
            });
        }

        return slots;
    }

    /// <summary>
    /// Проверить доступность слота
    /// </summary>
    public async Task<bool> IsSlotAvailableAsync(CommitteeType committeeType, CommitteeFloor floor, DateTime scheduledDateTime)
    {
        var slotEnd = scheduledDateTime.AddHours(1);
        
        var existing = await _context.CommitteeAppointments
            .AnyAsync(ca => !ca.IsDeleted &&
                          ca.CommitteeType == committeeType &&
                          ca.Floor == floor &&
                          ca.Status != CommitteeAppointmentStatus.Cancelled &&
                          ca.ScheduledDateTime >= scheduledDateTime &&
                          ca.ScheduledDateTime < slotEnd);

        return !existing;
    }

    /// <summary>
    /// Создать запись на комиссию
    /// </summary>
    public async Task<CommitteeAppointment?> CreateAppointmentAsync(CommitteeAppointment appointment)
    {
        _logger?.LogInformation("CreateAppointmentAsync started. CallRecordId: {CallRecordId}, CommitteeType: {CommitteeType}, Floor: {Floor}, ScheduledDateTime: {ScheduledDateTime}", 
            appointment.CallRecordId, appointment.CommitteeType, appointment.Floor, appointment.ScheduledDateTime);

        // Проверка доступности слота (повторная проверка для надежности)
        var isAvailable = await IsSlotAvailableAsync(
            appointment.CommitteeType, 
            appointment.Floor, 
            appointment.ScheduledDateTime);

        if (!isAvailable)
        {
            _logger?.LogWarning("Slot is not available. Adding to waiting list. CallRecordId: {CallRecordId}", appointment.CallRecordId);
            
            // Добавляем в лист ожидания напрямую
            var waitingEntry = new WaitingListEntry
            {
                Id = Guid.NewGuid(),
                CallRecordId = appointment.CallRecordId,
                PatientId = appointment.PatientId,
                CommitteeType = appointment.CommitteeType,
                Floor = appointment.Floor,
                Priority = WaitingListPriority.Normal,
                AddedDate = DateTime.UtcNow,
                PreferredDate = appointment.ScheduledDateTime,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };
            
            _context.WaitingListEntries.Add(waitingEntry);
            await _context.SaveChangesAsync();
            
            _logger?.LogInformation("Added to waiting list. WaitingListEntryId: {WaitingListEntryId}", waitingEntry.Id);
            return null; // Слот занят, добавлено в лист ожидания
        }

        // Устанавливаем поля только если они не были установлены ранее
        if (appointment.Id == Guid.Empty)
            appointment.Id = Guid.NewGuid();
        if (appointment.CreatedAt == default(DateTime))
            appointment.CreatedAt = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;
        appointment.IsDeleted = false;
        appointment.Status = CommitteeAppointmentStatus.Scheduled;

        // Используем execution strategy для поддержки повторных попыток при транзакциях
        var strategy = _context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Обновляем статус звонка
                // Важно: не используем AsNoTracking, так как нужно отслеживать изменения
                var callRecord = await _context.CallRecords
                    .FirstOrDefaultAsync(cr => cr.Id == appointment.CallRecordId && !cr.IsDeleted);
                
                if (callRecord == null)
                {
                    await transaction.RollbackAsync();
                    _logger?.LogError("CallRecord with ID {CallRecordId} not found in database", appointment.CallRecordId);
                    throw new InvalidOperationException($"CallRecord with ID {appointment.CallRecordId} not found");
                }
                
                _logger?.LogInformation("Found CallRecord {CallRecordId}. Current status: {Status}", callRecord.Id, callRecord.Status);
                
                // Обновляем статус звонка
                if (appointment.CommitteeType == CommitteeType.Screening)
                {
                    callRecord.Status = CallRecordStatus.ScreeningAssigned;
                }
                else if (appointment.CommitteeType == CommitteeType.MedicalCommission)
                {
                    callRecord.Status = CallRecordStatus.MedicalCommissionAssigned;
                }
                
                _logger?.LogInformation("Updated CallRecord {CallRecordId} status to {Status}", callRecord.Id, callRecord.Status);

                // Добавляем запись на комиссию
                _context.CommitteeAppointments.Add(appointment);
                _logger?.LogInformation("Added CommitteeAppointment to context. Id: {Id}", appointment.Id);

                // Если есть запись из листа ожидания, отмечаем её как назначенную
                if (appointment.WaitingListEntryId.HasValue)
                {
                    var waitingEntry = await _context.WaitingListEntries
                        .FirstOrDefaultAsync(wle => wle.Id == appointment.WaitingListEntryId.Value && !wle.IsDeleted);
                    
                    if (waitingEntry != null)
                    {
                        waitingEntry.IsActive = false;
                        waitingEntry.AssignedDate = DateTime.UtcNow;
                        waitingEntry.UpdatedAt = DateTime.UtcNow;
                        _logger?.LogInformation("Updated WaitingListEntry {WaitingListEntryId} as assigned", waitingEntry.Id);
                    }
                }

                // Сохраняем изменения
                await _context.SaveChangesAsync();
                _logger?.LogInformation("Changes saved successfully");
                
                await transaction.CommitAsync();
                _logger?.LogInformation("Transaction committed. AppointmentId: {AppointmentId}", appointment.Id);
                
                return appointment;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                // Логируем ошибку для отладки
                _logger?.LogError(ex, "Ошибка при создании записи на комиссию. CallRecordId: {CallRecordId}, CommitteeType: {CommitteeType}, Floor: {Floor}, ScheduledDateTime: {ScheduledDateTime}. InnerException: {InnerException}", 
                    appointment.CallRecordId, appointment.CommitteeType, appointment.Floor, appointment.ScheduledDateTime, ex.InnerException?.Message);
                throw;
            }
        });
    }

    /// <summary>
    /// Получить запись по ID
    /// </summary>
    public async Task<CommitteeAppointment?> GetAppointmentByIdAsync(Guid id)
    {
        return await _context.CommitteeAppointments
            .Include(ca => ca.CallRecord)
                .ThenInclude(cr => cr.Operator)
            .Include(ca => ca.Patient)
            .Include(ca => ca.CommitteeMembers)
                .ThenInclude(cm => cm.Staff)
            .Include(ca => ca.WaitingListEntry)
            .FirstOrDefaultAsync(ca => ca.Id == id && !ca.IsDeleted);
    }

    /// <summary>
    /// Получить список записей с фильтрацией
    /// </summary>
    public async Task<List<CommitteeAppointment>> GetAppointmentsAsync(
        CommitteeType? committeeType, 
        CommitteeFloor? floor, 
        DateTime? startDate, 
        DateTime? endDate)
    {
        var query = _context.CommitteeAppointments
            .Where(ca => !ca.IsDeleted)
            .Include(ca => ca.CallRecord)
            .Include(ca => ca.Patient)
            .Include(ca => ca.CommitteeMembers)
            .AsQueryable();

        if (committeeType.HasValue)
        {
            query = query.Where(ca => ca.CommitteeType == committeeType.Value);
        }

        if (floor.HasValue)
        {
            query = query.Where(ca => ca.Floor == floor.Value);
        }

        if (startDate.HasValue)
        {
            query = query.Where(ca => ca.ScheduledDateTime >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(ca => ca.ScheduledDateTime <= endDate.Value);
        }

        return await query
            .OrderBy(ca => ca.ScheduledDateTime)
            .ToListAsync();
    }

    /// <summary>
    /// Отменить запись
    /// </summary>
    public async Task<bool> CancelAppointmentAsync(Guid appointmentId)
    {
        var appointment = await _context.CommitteeAppointments
            .Include(ca => ca.WaitingListEntry)
            .FirstOrDefaultAsync(ca => ca.Id == appointmentId && !ca.IsDeleted);

        if (appointment == null)
            return false;

        // Используем транзакцию для атомарности операций (appointment + waitingListEntry + возможный новый appointment)
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            appointment.Status = CommitteeAppointmentStatus.Cancelled;
            appointment.UpdatedAt = DateTime.UtcNow;

            // Если была запись из листа ожидания, делаем её снова активной
            if (appointment.WaitingListEntryId.HasValue)
            {
                var waitingEntry = await _context.WaitingListEntries
                    .FirstOrDefaultAsync(wle => wle.Id == appointment.WaitingListEntryId.Value);
                
                if (waitingEntry != null)
                {
                    waitingEntry.IsActive = true;
                    waitingEntry.AssignedDate = null;
                }
            }

            await _context.SaveChangesAsync();

            // Проверяем лист ожидания для автозаписи (используем прямой доступ к БД)
            var nextWaitingEntry = await _context.WaitingListEntries
                .Where(wle => wle.IsActive &&
                             !wle.IsDeleted &&
                             wle.CommitteeType == appointment.CommitteeType &&
                             wle.Floor == appointment.Floor)
                .Include(wle => wle.CallRecord)
                .OrderByDescending(wle => wle.Priority)
                .ThenBy(wle => wle.AddedDate)
                .FirstOrDefaultAsync();

            if (nextWaitingEntry != null)
            {
                var newAppointment = new CommitteeAppointment
                {
                    CallRecordId = nextWaitingEntry.CallRecordId,
                    PatientId = nextWaitingEntry.PatientId,
                    CommitteeType = appointment.CommitteeType,
                    Floor = appointment.Floor,
                    ScheduledDateTime = appointment.ScheduledDateTime,
                    Status = CommitteeAppointmentStatus.Scheduled,
                    WaitingListEntryId = nextWaitingEntry.Id
                };

                // Обновляем статус звонка
                var callRecord = await _context.CallRecords
                    .FirstOrDefaultAsync(cr => cr.Id == nextWaitingEntry.CallRecordId);
                
                if (callRecord != null)
                {
                    if (appointment.CommitteeType == CommitteeType.Screening)
                    {
                        callRecord.Status = CallRecordStatus.ScreeningAssigned;
                    }
                    else if (appointment.CommitteeType == CommitteeType.MedicalCommission)
                    {
                        callRecord.Status = CallRecordStatus.MedicalCommissionAssigned;
                    }
                }

                _context.CommitteeAppointments.Add(newAppointment);
                
                nextWaitingEntry.IsActive = false;
                nextWaitingEntry.AssignedDate = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return true;
    }

    /// <summary>
    /// Отметить комиссию как завершённую
    /// </summary>
    public async Task<bool> MarkAsCompletedAsync(
        Guid appointmentId, 
        bool isPassed, 
        string? resultNotes, 
        Guid? completedByStaffId)
    {
        var appointment = await _context.CommitteeAppointments
            .Include(ca => ca.CallRecord)
            .FirstOrDefaultAsync(ca => ca.Id == appointmentId && !ca.IsDeleted);

        if (appointment == null)
            return false;

        appointment.Status = CommitteeAppointmentStatus.Completed;
        appointment.IsPassed = isPassed;
        appointment.ResultNotes = resultNotes;
        appointment.ResultDate = DateTime.UtcNow;
        appointment.ActualEndDateTime = DateTime.UtcNow;
        appointment.UpdatedAt = DateTime.UtcNow;

        // Обновляем статус звонка
        if (appointment.CallRecord != null)
        {
            if (appointment.CommitteeType == CommitteeType.Screening)
            {
                if (isPassed)
                {
                    appointment.CallRecord.Status = CallRecordStatus.ScreeningPassed;
                }
                else
                {
                    appointment.CallRecord.Status = CallRecordStatus.ScreeningRejected;
                }
            }
            else if (appointment.CommitteeType == CommitteeType.MedicalCommission)
            {
                if (isPassed)
                {
                    appointment.CallRecord.Status = CallRecordStatus.MedicalCommissionPassed;
                    
                    // Если ВК пройдена успешно и ЭМК ещё не создана, создаём пациента из данных CallRecord
                    if (!appointment.CallRecord.PatientId.HasValue)
                    {
                        var callRecord = await _context.CallRecords
                            .Include(cr => cr.Patient)
                            .FirstOrDefaultAsync(cr => cr.Id == appointment.CallRecordId);
                        
                        if (callRecord != null && callRecord.PatientId == null)
                        {
                            // Создаём пациента из данных звонка
                            // Если DateOfBirth не указан, используем дату по умолчанию (можно будет обновить позже)
                            var defaultDateOfBirth = callRecord.DateOfBirth ?? DateTime.UtcNow.AddYears(-50);
                            // Gender по умолчанию используем Male, если не указан (можно обновить позже)
                            var gender = callRecord.Gender ?? Core.Enums.Gender.Male;
                            
                            var patient = new Core.Entities.Patient
                            {
                                FirstName = callRecord.FirstName,
                                LastName = callRecord.LastName,
                                MiddleName = callRecord.MiddleName,
                                Phone = callRecord.Phone,
                                Email = callRecord.Email,
                                Address = callRecord.Address,
                                DateOfBirth = defaultDateOfBirth,
                                Gender = gender,
                                CreatedAt = DateTime.UtcNow
                            };

                            _context.Patients.Add(patient);
                            await _context.SaveChangesAsync();

                            // Связываем CallRecord с созданным пациентом
                            callRecord.PatientId = patient.Id;
                            appointment.PatientId = patient.Id;
                            
                            // Если указан ICD10Code, создаём диагноз
                            if (!string.IsNullOrEmpty(callRecord.ICD10Code))
                            {
                                var diagnosis = new Core.Entities.Diagnosis
                                {
                                    PatientId = patient.Id,
                                    ICD10Code = callRecord.ICD10Code,
                                    ICD10Description = callRecord.DiseaseInfo,
                                    DiagnosisDate = DateTime.UtcNow,
                                    Notes = $"Диагноз установлен по результатам ВК. Запись звонка: {callRecord.CallNumber}"
                                };
                                
                                _context.Diagnoses.Add(diagnosis);
                            }

                            await _context.SaveChangesAsync();
                        }
                    }
                }
                else
                {
                    appointment.CallRecord.Status = CallRecordStatus.MedicalCommissionRejected;
                }
            }
        }

        await _context.SaveChangesAsync();
        return true;
    }
}
